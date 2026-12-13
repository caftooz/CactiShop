using System.Collections.ObjectModel;
using CactiShop.Contracts.Catalog;
using CactiShop.Desktop.Factories;
using CactiShop.Desktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CactiShop.Desktop.ViewModels;

public partial class FavoritesViewModel(ICartService cart, ICatalogService catalog, IFavoriteService favorites, ProductSummaryViewModelFactory factory, ISessionService session) : PageViewModel
{
    public ObservableCollection<ProductSummaryViewModel> Products { get; } = [];
    [ObservableProperty] private bool _isLoaded;
    public bool IsEmpty => IsLoaded && Products.Count == 0;
    public override Task OnNavigatedToAsync(object? parameter) => RunAsync(async () =>
    {
        Products.Clear();
        await favorites.RefreshAsync();
        var quantities = await cart.GetQuantitiesAsync();
        var ids = favorites.GetIds().ToHashSet();
        var all = ids.Count == 0 ? [] : await catalog.GetCatalogAsync(new ProductQuery());
        var tasks = all.Where(p => ids.Contains(p.Id)).Select(p => factory.Create(p, quantities.GetValueOrDefault(p.Id))).ToArray();
        foreach (var item in tasks) Products.Add(item);
        IsLoaded = true; OnPropertyChanged(nameof(IsEmpty));
    });
    private bool CanRemove(ProductSummaryViewModel? product) =>
        session.IsLoggedIn && product is not null && Products.Contains(product);

    [RelayCommand(CanExecute = nameof(CanRemove))]
    private Task RemoveAsync(ProductSummaryViewModel? product) => RunAsync(async () =>
    {
        if (!CanRemove(product)) return;
        await favorites.RemoveAsync(product!.ProductId);
        Products.Remove(product);
        OnPropertyChanged(nameof(IsEmpty));
    });
}
