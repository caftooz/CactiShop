using CactiShop.Contracts.Catalog;
using CactiShop.Desktop.Models;
using CactiShop.Desktop.Services.Interfaces;

namespace CactiShop.Desktop.Services.Fake;

public class FakeCatalogService : ICatalogService
{
    private readonly ISessionService? _session;
    public FakeCatalogService(ISessionService? session = null)
    {
        _session = session;
        _categories =
        [
            new(1, "Продукты"),
            new(2, "Канцелярия"),
            new(3, "Бытовая химия"),
        ];
        _products =
        [
            NewProduct(1, "Молоко 1 л"              , 89.90m , GetCategoryName(1) , "Images/TestProducts/milk.png"   , 4.6 , "Пастеризованное, 3,2%."),
            NewProduct(2, "Хлеб бородинский"        , 64m    , GetCategoryName(1) , "Images/TestProducts/bread.png"  , 4.1 , "Ржаной хлеб с кориандром."),
            NewProduct(3, "Ручка гелевая, синяя"    , 35m    , GetCategoryName(2) , null    , 3.8 , "Продаётся упаковкой."),
            NewProduct(4, "Тетрадь 96 листов"       , 120m   , GetCategoryName(2) ,  null                            , null, "Клетка, твёрдая обложка."),
            NewProduct(5, "Средство для посуды"     , 249m   , GetCategoryName(3) , "Images/TestProducts/dish.png"   , 4.9 , "Лимон, 900 мл."),
            NewProduct(6, "Стиральный порошок 6 кг" , 899m   , GetCategoryName(3) , "Images/TestProducts/powder.png" , 4.4 , "Снят с продажи админом.")
        ];
    }

    private readonly Dictionary<int, int> _stock = Enumerable.Range(1, 6).ToDictionary(id => id, _ => 100);
    private int _nextProductId = 7;

    internal void ValidateStock(int id, int quantity)
    {
        if (!_products.Any(p => p.Id == id && p.IsActive) || !_stock.TryGetValue(id, out var stock) || quantity > stock)
            throw new InvalidOperationException("Недостаточно товара на складе.");
    }

    internal void Reserve((int ProductId, int Quantity)[] items)
    {
        foreach (var item in items) ValidateStock(item.ProductId, item.Quantity);
        foreach (var item in items) _stock[item.ProductId] -= item.Quantity;
    }

    private readonly List<Category> _categories;
    private readonly List<ProductDetails> _products;

    public async Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken ct = default)
    {
        await Task.Delay(200, ct); // Имитация задержки
        return _categories.ToList();
    }

    public async Task<IReadOnlyList<ProductSummary>> GetCatalogAsync(ProductQuery query, CancellationToken ct = default)
    {
        await Task.Delay(400, ct); // Имитация задержки

        IEnumerable<ProductSummary> q = _products.Where(p => query.IncludeInactive || p.IsActive).Select(p => new ProductSummary(p.Id, p.Name, p.CategoryName, p.Price, p.ImageUrl, p.AvgRating, _stock[p.Id], p.UnitsPerPack, p.IsActive));

        if (!string.IsNullOrWhiteSpace(query.Query))
            q = q.Where(p => p.Name.Contains(query.Query.Trim(), StringComparison.OrdinalIgnoreCase));
        if (query.CategoryId is { } c)
            q = q.Where(p => _categories.First(x => x.Name == p.CategoryName).Id == c);
        if (query.MinPrice is { } min)
            q = q.Where(p => p.Price >= min);
        if (query.MaxPrice is { } max)
            q = q.Where(p => p.Price <= max);

        return q.ToList();
    }



    public async Task<ProductDetails> GetProductAsync(int id, CancellationToken ct = default)
    {
        await Task.Delay(200, ct); // Имитация задержки
        return _products.Select(p => p with { StockQuantity = _stock[p.Id] }).FirstOrDefault(p => p.Id == id)
            ?? throw new KeyNotFoundException($"Товар с идентификатором {id} не найден.");
    }

    internal IEnumerable<ProductReviewListDto> Reviews => _products.SelectMany(p => p.Reviews ?? []);
    private int _nextReviewId = 1;

    public Task SaveReviewAsync(int id, ReviewRequest review, CancellationToken ct = default)
    {
        var user = _session?.CurrentUser?.Login ?? throw new InvalidOperationException("Войдите в аккаунт.");
        var product = _products.Single(p => p.Id == id);
        var reviews = product.Reviews?.Where(r => r.Username != user).ToList() ?? [];
        reviews.Add(new(_nextReviewId++, review.Body, user, product.Name, review.Rate));
        ReplaceReviews(product, reviews);
        return Task.CompletedTask;
    }

    internal void RemoveReview(int id)
    {
        var product = _products.Single(p => p.Reviews?.Any(r => r.Id == id) == true);
        ReplaceReviews(product, product.Reviews!.Where(r => r.Id != id).ToList());
    }

    private void ReplaceReviews(ProductDetails product, List<ProductReviewListDto> reviews) =>
        _products[_products.IndexOf(product)] = product with { Reviews = reviews, AvgRating = reviews.Average(r => (double?)r.Rate) };

    public int AddProduct(CreateProductDto dto)
    {
        var category = _categories.FirstOrDefault(c => c.Id == dto.CategoryId) ?? throw new KeyNotFoundException("Категория не найдена.");
        if (string.IsNullOrWhiteSpace(dto.Name) || dto.Price < 0 || dto.Quantity < 0) throw new ArgumentException("Проверьте название, цену и остаток товара.");
        var id = _nextProductId++;
        _stock[id] = dto.Quantity;
        _products.Add(new ProductDetails(id, dto.Name.Trim(), category.Name, dto.Price, dto.ImagePath, null, dto.Description, dto.Quantity, dto.UnitsPerPack, dto.IsActive));
        return id;
    }

    public void UpdateProduct(UpdateProductDto dto)
    {
        var index = _products.FindIndex(p => p.Id == dto.Id);
        if (index < 0) throw new KeyNotFoundException("Товар не найден.");
        if (!_categories.Any(c => c.Name == dto.CategoryName)) throw new InvalidOperationException("Категория не найдена.");
        _stock[dto.Id] = dto.Quantity;
        var old = _products[index];
        _products[index] = old with { Name = dto.Name.Trim(), CategoryName = dto.CategoryName, Price = dto.Price, ImageUrl = dto.ImageUrl, Description = dto.Description, UnitsPerPack = dto.UnitsPerPack, IsActive = dto.IsActive };
    }

    public void DeleteProduct(int id)
    {
        var index = _products.FindIndex(p => p.Id == id);
        _products[index] = _products[index] with { IsActive = false };
    }

    private int _nextCategoryId = 4;

    internal void AddCategory(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Введите название категории.");
        name = name.Trim();
        if (_categories.Any(category => string.Equals(category.Name, name, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Категория с таким названием уже существует.");

        _categories.Add(new Category(_nextCategoryId++, name));
    }

    public void UpdateCategory(Category category)
    {
        var index = _categories.FindIndex(c => c.Id == category.Id);
        if (index < 0) throw new KeyNotFoundException("Категория не найдена.");
        if (_categories.Any(c => c.Id != category.Id && string.Equals(c.Name, category.Name, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Категория с таким названием уже существует.");
        var oldName = _categories[index].Name;
        var newName = category.Name.Trim();
        _categories[index] = category with { Name = newName };
        for (var i = 0; i < _products.Count; i++)
            if (_products[i].CategoryName == oldName) _products[i] = _products[i] with { CategoryName = newName };
    }

    public void DeleteCategory(int id)
    {
        var category = _categories.FirstOrDefault(c => c.Id == id) ?? throw new KeyNotFoundException("Категория не найдена.");
        if (_products.Any(p => p.CategoryName == category.Name)) throw new InvalidOperationException("Нельзя удалить категорию, в которой есть товары.");
        _categories.Remove(category);
    }

    private string GetCategoryName(int categoryId) => _categories.First(c => c.Id == categoryId).Name;
    private static ProductDetails NewProduct
    (
        int id,
        string name,
        decimal price,
        string categoryName,
        string? imageUrl,
        double? rating,
        string description
    ) => new ProductDetails
         (
            id,
            name,
            categoryName,
            price,
            imageUrl,
            rating,
            description
         );
}
