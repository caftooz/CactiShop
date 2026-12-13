using System.Collections.ObjectModel;
using CactiShop.Contracts.Catalog;
using CactiShop.Contracts.OrderPoints;
using CactiShop.Contracts.Orders;
using CactiShop.Desktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CactiShop.Desktop.ViewModels;

public partial class CartViewModel(ICatalogService catalog, ICartService cart, IOrderService orders,
    INavigationService navigation, ISessionService session) : PageViewModel
{
    public ObservableCollection<CartLine> Items { get; } = [];
    public ObservableCollection<OrderPointDto> OrderPoints { get; } = [];

    [ObservableProperty] private OrderPointDto? _selectedOrderPoint;
    [ObservableProperty] private string _deliveryAddress = string.Empty;
    [ObservableProperty] private bool _useDelivery;
    [ObservableProperty] private string? _statusMessage;
    private bool _isLoaded;

    public decimal Total => Items.Sum(line => line.Total);
    public bool IsDirect { get; private set; }
    public string Heading => IsDirect ? "Быстрая покупка" : "Корзина";
    public bool CanDeliver => DeliveryPolicy.AllowsDelivery(Total);
    public string DeliveryHint => CanDeliver ? "Можно выбрать доставку или самовывоз" :
        $"Доставка доступна при сумме больше {DeliveryPolicy.Threshold} ₽";
    public bool HasItems => Items.Count > 0;
    public bool IsEmpty => _isLoaded && !HasItems && StatusMessage is null;
    public bool HasOrderPoints => OrderPoints.Count > 0;

    public override Task OnNavigatedToAsync(object? parameter) => RunAsync(async () =>
    {
        if (!session.IsLoggedIn) return;

        var points = orders.GetOrderPointsAsync();
        var products = catalog.GetCatalogAsync(new ProductQuery());
        IsDirect = parameter is int;
        OnPropertyChanged(nameof(IsDirect));
        OnPropertyChanged(nameof(Heading));
        var savedQuantities = parameter is int id
            ? new Dictionary<int, int> { [id] = 1 }
            : await cart.GetQuantitiesAsync();
        await Task.WhenAll(points, products);

        var availablePoints = await points;
        var previousPoint = SelectedOrderPoint?.Id;
        OrderPoints.Clear();
        foreach (var point in availablePoints) OrderPoints.Add(point);
        SelectedOrderPoint = OrderPoints.FirstOrDefault(point => point.Id == previousPoint) ?? OrderPoints.FirstOrDefault();
        StatusMessage = null;
        OnPropertyChanged(nameof(HasOrderPoints));

        Items.Clear();

        foreach (var product in await products)
            if (savedQuantities.TryGetValue(product.Id, out var quantity) && quantity > 0)
                Items.Add(new CartLine(product.Id, product.Name, product.Price, quantity, product.StockQuantity));

        _isLoaded = true;
        RefreshCart();
    });

    private bool CanEdit() => session.IsLoggedIn && !IsBusy && HasItems;
    private bool CanOpenProduct(CartLine? line) => CanEdit() && line is not null && Items.Contains(line);
    private bool CanIncrease(CartLine? line) => CanOpenProduct(line) && line!.Quantity < Math.Min(99, line.StockQuantity);
    private bool CanCheckout() => CanEdit() && Items.All(i => i.Quantity <= i.StockQuantity) && (UseDelivery
        ? CanDeliver && !string.IsNullOrWhiteSpace(DeliveryAddress)
        : SelectedOrderPoint is not null);

    [RelayCommand(CanExecute = nameof(CanOpenProduct))]
    private Task OpenProductAsync(CartLine? line) => CanOpenProduct(line)
        ? navigation.NavigateToAsync<ProductDetailsViewModel>(line!.ProductId)
        : Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(CanIncrease))]
    private Task IncreaseAsync(CartLine? line) => CanIncrease(line)
        ? SetQuantityAsync(line!, line!.Quantity + 1)
        : Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(CanOpenProduct))]
    private Task DecreaseAsync(CartLine? line) => CanOpenProduct(line)
        ? SetQuantityAsync(line!, line!.Quantity - 1)
        : Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(CanOpenProduct))]
    private Task RemoveAsync(CartLine? line) => CanOpenProduct(line)
        ? SetQuantityAsync(line!, 0)
        : Task.CompletedTask;

    private Task SetQuantityAsync(CartLine line, int quantity) => RunAsync(async () =>
    {
        if (!IsDirect) await cart.SetProductQuantity(line.ProductId, quantity);
        if (quantity == 0) Items.Remove(line);
        else Items[Items.IndexOf(line)] = line with { Quantity = quantity };
        StatusMessage = null;
        RefreshCart();
    });

    [RelayCommand(CanExecute = nameof(CanCheckout))]
    private Task CheckoutAsync() => CanCheckout() ? RunAsync(async () =>
    {
        var request = new CreateOrderDto(UseDelivery ? null : SelectedOrderPoint?.Id,
            UseDelivery ? DeliveryAddress.Trim() : null,
            Items.Select(line => new CreateOrderProductsDto(line.ProductId, line.Quantity)).ToArray(), IsDirect);
        var orderId = await orders.CreateOrderAsync(request);
        Items.Clear();
        DeliveryAddress = string.Empty;
        StatusMessage = $"Заказ №{orderId} оформлен.";
        RefreshCart();
    }) : Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private Task ClearAsync() => CanEdit() ? RunAsync(async () =>
    {
        foreach (var line in Items.ToArray())
        {
            if (!IsDirect) await cart.SetProductQuantity(line.ProductId, 0);
            Items.Remove(line);
            RefreshCart();
        }
    }) : Task.CompletedTask;

    partial void OnUseDeliveryChanged(bool value) => CheckoutCommand.NotifyCanExecuteChanged();
    partial void OnDeliveryAddressChanged(string value) => CheckoutCommand.NotifyCanExecuteChanged();
    partial void OnSelectedOrderPointChanged(OrderPointDto? value) => CheckoutCommand.NotifyCanExecuteChanged();

    protected override void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName == nameof(IsBusy))
        {
            NotifyCommands();
        }
    }

    private void RefreshCart()
    {
        if (!CanDeliver) UseDelivery = false;
        else if (!HasOrderPoints) UseDelivery = true;
        OnPropertyChanged(nameof(CanDeliver));
        OnPropertyChanged(nameof(DeliveryHint));
        OnPropertyChanged(nameof(Total));
        OnPropertyChanged(nameof(HasItems));
        OnPropertyChanged(nameof(IsEmpty));
        NotifyCommands();
    }

    private void NotifyCommands()
    {
        OpenProductCommand.NotifyCanExecuteChanged();
        IncreaseCommand.NotifyCanExecuteChanged();
        RemoveCommand.NotifyCanExecuteChanged();
        DecreaseCommand.NotifyCanExecuteChanged();
        ClearCommand.NotifyCanExecuteChanged();
        CheckoutCommand.NotifyCanExecuteChanged();
    }

    public sealed record CartLine(int ProductId, string Name, decimal Price, int Quantity, int StockQuantity)
    {
        public decimal Total => Price * Quantity;
    }
}
