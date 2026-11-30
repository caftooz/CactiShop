using System.Collections.ObjectModel;
using CactiShop.Contracts.Catalog;
using CactiShop.Contracts.Orders;
using CactiShop.Contracts.OrderPoints;
using CactiShop.Desktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CactiShop.Desktop.ViewModels;

public partial class CartViewModel(ICatalogService catalog, ICartService cart, IOrderService orders) : PageViewModel
{
    public ObservableCollection<CartLine> Items { get; } = [];
    public ObservableCollection<OrderPointDto> OrderPoints { get; } = [];
    [ObservableProperty] private OrderPointDto? _selectedOrderPoint;
    [ObservableProperty] private string _deliveryAddress = string.Empty;
    [ObservableProperty] private bool _isLoaded;
    [ObservableProperty] private string? _statusMessage;
    public decimal Total => Items.Sum(x => x.Total);
    public bool IsEmpty => IsLoaded && Items.Count == 0;

    public override Task OnNavigatedToAsync(object? parameter) => RunAsync(LoadAsync);
    private async Task LoadAsync()
    {
        Items.Clear(); OrderPoints.Clear();
        var points = await orders.GetOrderPointsAsync();
        foreach (var point in points) OrderPoints.Add(point);
        SelectedOrderPoint = OrderPoints.FirstOrDefault();
        var products = await catalog.GetCatalogAsync(new ProductQuery());
        var quantities = await Task.WhenAll(products.Select(p => cart.GetProductQuantity(p.Id)));
        for (var i = 0; i < products.Count; i++) if (quantities[i] > 0) Items.Add(new CartLine(products[i].Id, products[i].Name, products[i].Price, quantities[i]));
        IsLoaded = true; OnPropertyChanged(nameof(Total)); OnPropertyChanged(nameof(IsEmpty));
    }

    [RelayCommand] private Task CheckoutAsync() => RunAsync(CheckoutCoreAsync);
    private async Task CheckoutCoreAsync()
    {
        if (Items.Count == 0) throw new InvalidOperationException("Корзина пуста.");
        if (SelectedOrderPoint is null && string.IsNullOrWhiteSpace(DeliveryAddress)) throw new InvalidOperationException("Выберите пункт выдачи или укажите адрес доставки.");
        var orderId = await orders.CreateOrderAsync(new CreateOrderDto(string.IsNullOrWhiteSpace(DeliveryAddress) ? SelectedOrderPoint?.Id : null, string.IsNullOrWhiteSpace(DeliveryAddress) ? null : DeliveryAddress.Trim(), Items.Select(x => new CreateOrderProductsDto(x.ProductId, x.Quantity))));
        await Task.WhenAll(Items.Select(x => cart.SetProductQuantity(x.ProductId, 0)));
        Items.Clear(); OnPropertyChanged(nameof(Total)); OnPropertyChanged(nameof(IsEmpty));
        StatusMessage = $"Заказ №{orderId} успешно оформлен.";
    }

    [RelayCommand] private Task ClearAsync() => RunAsync(ClearCoreAsync);
    private async Task ClearCoreAsync()
    {
        await Task.WhenAll(Items.Select(x => cart.SetProductQuantity(x.ProductId, 0)));
        Items.Clear(); OnPropertyChanged(nameof(Total)); OnPropertyChanged(nameof(IsEmpty));
    }

    public sealed record CartLine(int ProductId, string Name, decimal Price, int Quantity)
    { public decimal Total => Price * Quantity; }
}
