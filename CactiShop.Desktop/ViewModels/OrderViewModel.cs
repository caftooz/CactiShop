using System.Collections.ObjectModel;
using CactiShop.Desktop.Models;
using CactiShop.Desktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CactiShop.Desktop.ViewModels;

public partial class OrderViewModel(
    IOrderService _orderService
    ) : PageViewModel
{
    public ObservableCollection<Order> Orders { get; } = new();
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool _isLoaded = false;
    [ObservableProperty] private int _sortIndex;
    partial void OnSortIndexChanged(int value)
    {
        var sorted = value == 0 ? Orders.OrderByDescending(o => o.Date).ThenByDescending(o => o.Id).ToArray()
            : Orders.OrderBy(o => o.Date).ThenBy(o => o.Id).ToArray();
        Orders.Clear();
        foreach (var order in sorted) Orders.Add(order);
    }
    public bool IsEmpty => IsLoaded && Orders.Count == 0;
    public override Task OnNavigatedToAsync(object? parameter) => RunAsync(async () =>
    {
        var orders = await _orderService.GetUserOrdersAsync(byDescending: SortIndex == 0);
        Orders.Clear();
        foreach (var order in orders) Orders.Add(order);
        IsLoaded = true;
        OnPropertyChanged(nameof(IsEmpty));
    });
}
