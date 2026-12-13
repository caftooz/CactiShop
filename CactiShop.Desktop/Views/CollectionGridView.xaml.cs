using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using CactiShop.Desktop.Models;
using CactiShop.Desktop.Services.Interfaces;

namespace CactiShop.Desktop.Views;

/// <summary>Data grid for a collection with an edit action.</summary>
public partial class CollectionGridView : UserControl
{
    private readonly IEnumerable<object> _collection;
    private readonly Func<object, Task> _onEditButton;
    private readonly Func<Task>? _onAdd;

    private readonly IImageService _images;

    public CollectionGridView(IEnumerable<object> collection, Func<object, Task> onEditButton, Func<Task>? onAdd, IImageService images)
    {
        InitializeComponent();
        _collection = collection ?? throw new ArgumentNullException(nameof(collection));
        _onEditButton = onEditButton ?? throw new ArgumentNullException(nameof(onEditButton));
        _onAdd = onAdd;
        _images = images;
        if (_onAdd is not null) AddButton.Visibility = Visibility.Visible;
        AddButton.Click += async (_, _) =>
        {
            if (_onAdd is null) return;
            AddButton.IsEnabled = false;
            try { await _onAdd(); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
            finally { AddButton.IsEnabled = true; }
        };
        BuildDataGrid();
    }

    private async void LoadThumbnail(object sender, RoutedEventArgs args)
    {
        var image = (Image)sender;
        if (image.DataContext is not ProductSummary product) return;

        image.Source = null;
        var source = await _images.GetImageAsync(product.ImageUrl);
        if (ReferenceEquals(image.DataContext, product))
            image.Source = source;
    }

    private void BuildDataGrid()
    {
        CollectionDataGrid.ItemsSource = _collection;
        CollectionDataGrid.AutoGenerateColumns = false;
        CollectionDataGrid.Columns.Clear();
        var first = _collection.FirstOrDefault();
        if (first is ProductSummary)
        {
            CollectionDataGrid.RowHeight = 112;
            CollectionDataGrid.MinRowHeight = 112;
            CollectionDataGrid.RowStyle = new Style(typeof(DataGridRow))
            {
                Setters = { new Setter(FrameworkElement.MinHeightProperty, 112d) }
            };
        }
        if (first is not null)
        {
            foreach (var property in first.GetType().GetProperties())
            {
                if (!property.CanRead || property.GetIndexParameters().Length != 0) continue;
                if (first is ProductSummary && property.Name == nameof(ProductSummary.ImageUrl))
                {
                    var image = new FrameworkElementFactory(typeof(Image));
                    image.SetValue(FrameworkElement.WidthProperty, 112.0);
                    image.SetValue(FrameworkElement.HeightProperty, 92.0);
                    image.SetValue(FrameworkElement.MarginProperty, new Thickness(4));
                    image.SetValue(Image.StretchProperty, Stretch.Uniform);
                    image.AddHandler(LoadedEvent, new RoutedEventHandler(LoadThumbnail));
                    CollectionDataGrid.Columns.Add(new DataGridTemplateColumn
                    {
                        Header = "Фото",
                        CellTemplate = new DataTemplate { VisualTree = image }
                    });
                    continue;
                }

                if (first is Order && property.Name == nameof(Order.OrderProducts)) continue;
                if (property.Name == nameof(ProductSummary.IsActive))
                {
                    CollectionDataGrid.Columns.Add(new DataGridCheckBoxColumn
                    {
                        Header = "В продаже",
                        Binding = new Binding(property.Name) { Mode = BindingMode.OneWay }
                    });
                    continue;
                }
                CollectionDataGrid.Columns.Add(new DataGridTextColumn
                {
                    Header = property.Name switch
                    {
                        "Name" => "Название",
                        "CategoryName" => "Категория",
                        "Price" => "Цена, ₽",
                        "AvgRating" => "Рейтинг",
                        "StockQuantity" => "Остаток",
                        "UnitsPerPack" => "В упак.",
                        "Address" => "Адрес",
                        "Status" => "Статус",
                        "OrderPoint" => "ПВЗ",
                        "DeliveryAddress" => "Адрес",
                        "Date" => "Дата",
                        "TotalPrice" => "Сумма, ₽",
                        "Username" => "Автор",
                        "ProductName" => "Товар",
                        "Body" => "Отзыв",
                        "Rate" => "Оценка",
                        _ => "№"
                    },
                    MaxWidth = 240,
                    Binding = new Binding(property.Name)
                    {
                        ConverterCulture = System.Globalization.CultureInfo.GetCultureInfo("ru-RU"),
                        StringFormat = property.Name switch
                        {
                            "AvgRating" => "{0:F1}",
                            "Price" or "TotalPrice" => "{0:N2}",
                            "Date" => "{0:dd.MM.yyyy}",
                            _ => null
                        }
                    },
                    IsReadOnly = true
                });
            }
        }

        var buttonFactory = new FrameworkElementFactory(typeof(Button));
        buttonFactory.SetValue(Button.ContentProperty, "Изменить");
        buttonFactory.SetValue(Button.MarginProperty, new Thickness(2));
        buttonFactory.AddHandler(Button.ClickEvent, new RoutedEventHandler(async (sender, _) =>
        {
            if (sender is not Button button || button.DataContext is not { } item) return;
            button.IsEnabled = false;
            try { await _onEditButton(item); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
            finally { button.IsEnabled = true; }
        }));
        CollectionDataGrid.Columns.Add(new DataGridTemplateColumn
        {
            Header = "Действие",
            CellTemplate = new DataTemplate { VisualTree = buttonFactory }
        });
    }
}
