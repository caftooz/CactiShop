using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace CactiShop.Desktop.Views;

/// <summary>Data grid for a collection with an edit action.</summary>
public partial class CollectionGridView : UserControl
{
    private readonly IEnumerable<object> _collection;
    private readonly Action<object> _onEditButton;
    private readonly Func<Task>? _onAdd;

    public CollectionGridView(IEnumerable<object> collection, Action<object> onEditButton, Func<Task>? onAdd = null)
    {
        InitializeComponent();
        _collection = collection ?? throw new ArgumentNullException(nameof(collection));
        _onEditButton = onEditButton ?? throw new ArgumentNullException(nameof(onEditButton));
        _onAdd = onAdd;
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

    private void BuildDataGrid()
    {
        CollectionDataGrid.ItemsSource = _collection;
        CollectionDataGrid.AutoGenerateColumns = false;
        CollectionDataGrid.Columns.Clear();
        var first = _collection.FirstOrDefault();
        if (first is not null)
        {
            foreach (var property in first.GetType().GetProperties())
            {
                if (!property.CanRead || property.GetIndexParameters().Length != 0) continue;
                CollectionDataGrid.Columns.Add(new DataGridTextColumn
                {
                    Header = property.Name,
                    Binding = new Binding(property.Name),
                    IsReadOnly = true
                });
            }
        }

        var buttonFactory = new FrameworkElementFactory(typeof(Button));
        buttonFactory.SetValue(Button.ContentProperty, "Изменить");
        buttonFactory.SetValue(Button.MarginProperty, new Thickness(2));
        buttonFactory.AddHandler(Button.ClickEvent, new RoutedEventHandler((sender, _) =>
        {
            if (sender is Button button && button.DataContext is { } item) _onEditButton(item);
        }));
        CollectionDataGrid.Columns.Add(new DataGridTemplateColumn
        {
            Header = "Действие",
            CellTemplate = new DataTemplate { VisualTree = buttonFactory }
        });
    }
}
