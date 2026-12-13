

using System.Windows;
using System.Windows.Controls;
using CactiShop.Contracts.Catalog;
using CactiShop.Contracts.OrderPoints;
using CactiShop.Contracts.Orders;
using CactiShop.Desktop.Enums;
using CactiShop.Desktop.Models;
using CactiShop.Desktop.Services;
using CactiShop.Desktop.Services.Interfaces;
using CactiShop.Desktop.Views;

namespace CactiShop.Desktop.ViewModels;

/// <summary>
/// ViewModel для админ-панели, заполняет свой TabControl табами
/// </summary>
public class AdminViewModel : PageViewModel
{
    private readonly TabControl _tabControl;
    private readonly IImageService _imageService;
    private readonly ICatalogService _catalogService;
    private readonly IOrderService _orderService;
    private readonly IAdminService _adminService;

    public TabControl TabControl => _tabControl;

    public AdminViewModel(
        IImageService imageService,
        ICatalogService catalogService,
        IOrderService orderService,
        IAdminService adminService)
    {
        _tabControl = new TabControl();
        _imageService = imageService;
        _catalogService = catalogService;
        _orderService = orderService;
        _adminService = adminService;
    }

    public override Task OnNavigatedToAsync(object? parameter) => RunAsync(InitializeAsync);

    private async Task InitializeAsync()
    {
        var categoriesTask = _catalogService.GetCategoriesAsync();
        var orderStatusesTask = _adminService.GetOrderStatusesAsync();
        var orderPointsTask = _orderService.GetOrderPointsAsync();

        await Task.WhenAll(categoriesTask, orderStatusesTask, orderPointsTask);

        var categories = await categoriesTask;
        var orderStatuses = await orderStatusesTask;
        var orderPoints = await orderPointsTask;

        var productsDataTask = _catalogService.GetCatalogAsync(new ProductQuery(IncludeInactive: true));
        var ordersDataTask = _adminService.GetAllOrdersAsync();
        var reviewsDataTask = _adminService.GetAllReviewsAsync();

        await Task.WhenAll(productsDataTask, ordersDataTask, reviewsDataTask);

        var productsData = await productsDataTask;
        var ordersData = await ordersDataTask;
        var reviewsData = await reviewsDataTask;

        List<FieldConfig> productConfigs = new()
        {
            new FieldConfig("Id", nameof(ProductEditModel.Id), EditType.ReadOnly),
            new FieldConfig("Название", nameof(ProductEditModel.Name), EditType.Text),
            new FieldConfig("Категория", nameof(ProductEditModel.CategoryName), EditType.Array, categories, nameof(Category.Name)),
            new FieldConfig("Цена", nameof(ProductEditModel.Price), EditType.Number),
            new FieldConfig("Остаток", nameof(ProductEditModel.Quantity), EditType.Number),
            new FieldConfig("Штук в упаковке", nameof(ProductEditModel.UnitsPerPack), EditType.Number),
            new FieldConfig("В продаже", nameof(ProductEditModel.IsActive), EditType.CheckBox),
            new FieldConfig("Изображение", nameof(ProductEditModel.ImageUrl), EditType.Image),
            new FieldConfig("Описание", nameof(ProductEditModel.Description), EditType.Text)
        };

        List<FieldConfig> categoryConfigs = new()
        {
            new FieldConfig("Id", nameof(CategoryEditModel.Id), EditType.ReadOnly),
            new FieldConfig("Название", nameof(CategoryEditModel.Name), EditType.Text)
        };

        List<FieldConfig> ordersConfigs = new()
        {
            new FieldConfig("Id", nameof(OrderEditModel.Id), EditType.ReadOnly),
            new FieldConfig("Состав", nameof(OrderEditModel.Contents), EditType.ReadOnly),
            new FieldConfig("Статус", nameof(OrderEditModel.Status), EditType.Array, orderStatuses, nameof(OrderStatusDto.Name)),
            new FieldConfig("Пункт", nameof(OrderEditModel.OrderPoint), EditType.ReadOnly),
            new FieldConfig("Доставка", nameof(OrderEditModel.DeliveryAddress), EditType.ReadOnly)
        };

        List<FieldConfig> orderPointsConfigs = new()
        {
            new FieldConfig("Id", nameof(OrderPointEditModel.Id), EditType.ReadOnly),
            new FieldConfig("Адрес", nameof(OrderPointEditModel.Address), EditType.Text)
        };

        List<FieldConfig> productReviewsConfigs = new()
        {
            new FieldConfig("Id", nameof(ProductReviewListDto.Id), EditType.ReadOnly),
            new FieldConfig("Текст", nameof(ProductReviewListDto.Body), EditType.ReadOnly),
            new FieldConfig("Пользователь", nameof(ProductReviewListDto.Username), EditType.ReadOnly),
            new FieldConfig("Товар", nameof(ProductReviewListDto.ProductName), EditType.ReadOnly)
        };

        var productEditConfig = new EditConfig<object>(productConfigs,
            ps => ps is ProductEditModel edit ? _adminService.UpdateProductAsync(ToUpdateProductDto(edit)) : Task.FromException(new ArgumentException("Некорректная модель товара.")),
            ps => ps is ProductEditModel edit ? _adminService.DeleteProductAsync(edit.Id) : Task.FromException(new ArgumentException("Некорректная модель товара.")));

        var categoryConfig = new EditConfig<CategoryEditModel>(categoryConfigs,
            c => _adminService.UpdateCategoryAsync(new Category(c.Id, c.Name)),
            c => _adminService.DeleteCategoryAsync(c.Id));

        var orderConfig = new EditConfig<OrderEditModel>(ordersConfigs,
            edit => _adminService.UpdateOrderAsync(edit.ToOrder()),
            _ => Task.CompletedTask);

        var orderPointsConfig = new EditConfig<OrderPointEditModel>(orderPointsConfigs,
            point => _adminService.UpdateOrderPointAsync(new OrderPointDto(point.Id, point.Address)),
            point => _adminService.DeleteOrderPointAsync(point.Id));

        var productReviewsConfig = new EditConfig<ProductReviewListDto>(productReviewsConfigs,
            _ => Task.CompletedTask, pr => _adminService.DeleteReviewAsync(pr.Id));

        var selectedTab = _tabControl.SelectedIndex;
        _tabControl.Items.Clear();
        _tabControl.Items.Add(CreateTab("Товары", productsData, productEditConfig, item => OpenProductEditorAsync((ProductSummary)item, productEditConfig), async () =>
        {
            var model = new ProductEditModel { CategoryName = categories.FirstOrDefault()?.Name ?? string.Empty, Price = 0, Description = string.Empty };
            var createConfig = new EditConfig<object>(productConfigs,
                item => item is ProductEditModel edit ? _adminService.CreateProductAsync(ToCreateProductDto(edit, categories)) : Task.FromException(new ArgumentException("Некорректная модель товара.")),
                _ => Task.CompletedTask);
            if (new UniversalEditWindow(model, createConfig, _imageService, isNew: true).ShowDialog() == true)
                await InitializeAsync();
        }));
        _tabControl.Items.Add(CreateTab("Категории", categories, categoryConfig,
            item => Task.FromResult(new UniversalEditWindow(new CategoryEditModel((Category)item), categoryConfig, _imageService).ShowDialog() == true),
            async () =>
            {
                var createConfig = new EditConfig<CategoryEditModel>(
                    categoryConfigs.Where(field => field.EditType != EditType.ReadOnly).ToList(),
                    category => _adminService.CreateCategoryAsync(new CreateCategoryDto(category.Name)),
                    _ => Task.CompletedTask);
                if (new UniversalEditWindow(new CategoryEditModel(), createConfig, _imageService, isNew: true).ShowDialog() == true)
                    await InitializeAsync();
            }));
        _tabControl.Items.Add(CreateTab("Заказы", ordersData, orderConfig, item =>
        {
            return Task.FromResult(new UniversalEditWindow(new OrderEditModel((Order)item), orderConfig, _imageService, allowDelete: false).ShowDialog() == true);
        }));
        _tabControl.Items.Add(CreateTab("Пункты выдачи", orderPoints, orderPointsConfig, item =>
        {
            return Task.FromResult(new UniversalEditWindow(new OrderPointEditModel((OrderPointDto)item), orderPointsConfig, _imageService).ShowDialog() == true);
        }, async () =>
        {
            var model = new OrderPointEditModel(new OrderPointDto(0, ""));
            if (new UniversalEditWindow(model, orderPointsConfig, _imageService, isNew: true).ShowDialog() == true)
                await InitializeAsync();
        }));
        _tabControl.Items.Add(CreateTab("Отзывы", reviewsData, productReviewsConfig));
        _tabControl.SelectedIndex = Math.Max(0, selectedTab);
    }

    private async Task<bool> OpenProductEditorAsync(ProductSummary summary, IEditConfig config)
    {
        try
        {
            var details = await _catalogService.GetProductAsync(summary.Id);
            var editModel = new ProductEditModel
            {
                Id = details.Id,
                Name = details.Name,
                CategoryName = details.CategoryName,
                Price = details.Price,
                ImageUrl = details.ImageUrl,
                Quantity = details.StockQuantity,
                UnitsPerPack = details.UnitsPerPack,
                IsActive = details.IsActive,
                Description = details.Description
            };
            return new UniversalEditWindow(editModel, config, _imageService).ShowDialog() == true;
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); return false; }
    }

    private TabItem CreateTab(string name, IEnumerable<object> collection, IEditConfig config, Func<object, Task<bool>>? onEdit = null, Func<Task>? onAdd = null)
    {
        onEdit ??= o => Task.FromResult(new UniversalEditWindow(o, config, _imageService).ShowDialog() == true);

        var collectionGrid = new CollectionGridView(collection, async item =>
        {
            if (await onEdit(item)) await InitializeAsync();
        }, onAdd, _imageService);

        return new TabItem
        {
            Header = name,
            Content = collectionGrid
        };
    }

    private static UpdateProductDto ToUpdateProductDto(ProductEditModel model) =>
        new(model.Id, model.Name, model.CategoryName, model.Price, model.ImageUrl, model.Description, model.Quantity, model.UnitsPerPack, model.IsActive);

    private static CreateProductDto ToCreateProductDto(ProductEditModel model, IReadOnlyList<Category> categories)
    {
        var category = categories.FirstOrDefault(c => c.Name == model.CategoryName)
            ?? throw new InvalidOperationException("Выберите существующую категорию.");
        if (string.IsNullOrWhiteSpace(model.Name) || model.Price < 0)
            throw new InvalidOperationException("Название обязательно, цена не может быть отрицательной.");
        return new CreateProductDto(model.Name.Trim(), category.Id, model.Description, model.Price, model.Quantity, model.ImageUrl ?? string.Empty, model.IsActive, model.UnitsPerPack);
    }

    private sealed class CategoryEditModel
    {
        public CategoryEditModel() { }
        public CategoryEditModel(Category category) { Id = category.Id; Name = category.Name; }
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    private sealed class OrderPointEditModel
    {
        public OrderPointEditModel(OrderPointDto point) { Id = point.Id; Address = point.Address; }
        public int Id { get; set; }
        public string Address { get; set; } = string.Empty;
    }

    private sealed class OrderEditModel
    {
        private readonly Order _original;
        public OrderEditModel(Order order) { _original = order; Id = order.Id; Status = order.Status; OrderPoint = order.OrderPoint; DeliveryAddress = order.DeliveryAddress; }
        public int Id { get; set; }
        public string Contents => string.Join(Environment.NewLine, _original.OrderProducts.Select(p => $"{p.ProductName} × {p.ProductQuantity} по {p.ProductPrice:N2} ₽"));
        public string Status { get; set; } = string.Empty;
        public string? OrderPoint { get; set; }
        public string? DeliveryAddress { get; set; }
        public Order ToOrder() => _original with { Status = Status, OrderPoint = OrderPoint, DeliveryAddress = DeliveryAddress };
    }

    private sealed class ProductEditModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public int UnitsPerPack { get; set; } = 1;
        public bool IsActive { get; set; } = true;
        public decimal Price { get; set; }
        public string? ImageUrl { get; set; }
        public string Description { get; set; } = string.Empty;
    }
}
