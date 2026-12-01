using System.Collections.ObjectModel;
using System.Globalization;
using CactiShop.Contracts.Catalog;
using CactiShop.Desktop.Factories;
using CactiShop.Desktop.Models;
using CactiShop.Desktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CactiShop.Desktop.ViewModels;

public partial class CatalogViewModel(
    ICatalogService _catalogService,
    ICartService cart, ISessionService session, ProductSummaryViewModelFactory _factory
    ) : PageViewModel
{
    private static readonly Category AllCategories = new(0, "Все категории");
    public ObservableCollection<ProductSummaryViewModel> Products { get; } = new();
    public ObservableCollection<Category> Categories { get; } = [];

    [ObservableProperty]
    private string _searchText = "";


    [ObservableProperty]
    private Category? _selectedCategory;

    [ObservableProperty]
    private string _minPriceText = "";

    [ObservableProperty]
    private string _maxPriceText = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool _isLoaded;
    public bool IsEmpty => IsLoaded && Products.Count == 0;

    public override Task OnNavigatedToAsync(object? parameter) => RunAsync(async () =>
    {
        var categories = await _catalogService.GetCategoriesAsync();
        Categories.Clear();
        Categories.Add(AllCategories);
        if (categories is not null)
            foreach (var c in categories) Categories.Add(c);
        SelectedCategory = AllCategories;

        await LoadProductsAsync();
    });

    public override async Task<bool> OnNavigatingFromAsync()
    {
        await Task.WhenAll(Products.Select(product => product.OnNavigatingFromAsync()));
        return true;
    }

    [RelayCommand]
    private Task SearchAsync() => RunAsync(LoadProductsAsync);

    [RelayCommand]
    private Task ResetFiltersAsync()
    {
        SearchText = "";
        MinPriceText = "";
        MaxPriceText = "";
        SelectedCategory = AllCategories;
        return RunAsync(LoadProductsAsync);
    }

    private async Task LoadProductsAsync()
    {
        if (!TryReadPrice(MinPriceText, out var min) || !TryReadPrice(MaxPriceText, out var max))
        {
            ErrorMessage = "Цена должна быть числом, например 150 или 99,90.";
            return;
        }

        var query = new ProductQuery(
            Query: SearchText,
            CategoryId: SelectedCategory is { Id: > 0 } c ? c.Id : null,
            MinPrice: min,
            MaxPrice: max);

        await OnNavigatingFromAsync();
        var catalogTask = _catalogService.GetCatalogAsync(query);
        var cartTask = session.IsLoggedIn ? cart.GetQuantitiesAsync()
            : Task.FromResult<IReadOnlyDictionary<int, int>>(new Dictionary<int, int>());
        await Task.WhenAll(catalogTask, cartTask);
        var items = await catalogTask;

        var quantities = await cartTask;
        Products.Clear();

        List<Task> tasks = new();
        foreach (var p in items)
        {
            var pvm = _factory.Create(p, quantities.GetValueOrDefault(p.Id));
            Products.Add(pvm);
            tasks.Add(pvm.LoadImageAsync());
        }

        await Task.WhenAll(tasks);

        IsLoaded = true;
        OnPropertyChanged(nameof(IsEmpty));
    }

    private static bool TryReadPrice(string text, out decimal? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text)) return true;

        var normalized = text.Trim().Replace('.', ',');
        if (decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.GetCultureInfo("ru-RU"), out var d) && d >= 0)
        {
            value = d;
            return true;
        }
        return false;
    }
}
