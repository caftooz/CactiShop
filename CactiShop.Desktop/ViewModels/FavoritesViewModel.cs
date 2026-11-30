using System.Collections.ObjectModel;
using CactiShop.Contracts.Catalog;
using CactiShop.Desktop.Factories;
using CactiShop.Desktop.Models;
using CactiShop.Desktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CactiShop.Desktop.ViewModels;

public partial class FavoritesViewModel(ICatalogService catalog, IFavoriteService favorites, ProductSummaryViewModelFactory factory) : PageViewModel
{
    public ObservableCollection<ProductSummaryViewModel> Products { get; } = [];
    [ObservableProperty] private bool _isLoaded;
    public bool IsEmpty => IsLoaded && Products.Count == 0;
    public override Task OnNavigatedToAsync(object? parameter) => RunAsync(async () =>
    {
        foreach (var old in Products) await old.DisposeAsync();
        Products.Clear();
        var ids = favorites.GetIds().ToHashSet();
        var all = await catalog.GetCatalogAsync(new ProductQuery());
        var tasks = all.Where(p => ids.Contains(p.Id)).Select(p => factory.Create(p)).ToArray();
        foreach (var item in tasks) Products.Add(item);
        await Task.WhenAll(tasks.Select(x => x.LoadDataAsync()));
        IsLoaded = true; OnPropertyChanged(nameof(IsEmpty));
    });
    [RelayCommand] private void Remove(ProductSummaryViewModel product) { favorites.Remove(product.ProductId); Products.Remove(product); OnPropertyChanged(nameof(IsEmpty)); }
}
