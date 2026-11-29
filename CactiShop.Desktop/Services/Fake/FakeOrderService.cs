using CactiShop.Contracts.OrderPoints;
using CactiShop.Contracts.Orders;
using CactiShop.Desktop.Models;
using CactiShop.Desktop.Services.Interfaces;

namespace CactiShop.Desktop.Services.Fake;

public sealed class FakeOrderService : IOrderService
{
    private readonly List<Order> _orders = [];
    private readonly List<OrderPointDto> _points = [new(1, "Главный пункт выдачи")];
    private int _nextId = 1;

    public Task<IReadOnlyList<Order>> GetUserOrdersAsync(bool? byDescending = null, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        IEnumerable<Order> result = _orders;
        if (byDescending.HasValue)
            result = byDescending.Value ? result.OrderByDescending(order => order.Date) : result.OrderBy(order => order.Date);
        return Task.FromResult<IReadOnlyList<Order>>(result.ToList());
    }

    public Task<IReadOnlyList<OrderPointDto>> GetOrderPointsAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<OrderPointDto>>(_points.ToList());
    }

    public Task ChangeOrderStatusAsync(int orderId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var index = _orders.FindIndex(order => order.Id == orderId);
        if (index < 0) throw new InvalidOperationException("Заказ не найден.");
        var order = _orders[index];
        _orders[index] = order with { Status = order.Status == "Новый" ? "Выполнен" : "Новый" };
        return Task.CompletedTask;
    }

    public Task<int> CreateOrderAsync(CreateOrderDto dto, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (dto.OrderProducts is null || !dto.OrderProducts.Any())
            throw new ArgumentException("Заказ не может быть пустым.", nameof(dto));
        var order = new Order(_nextId++, "Новый", _points.FirstOrDefault(point => point.Id == dto.OrderPointId)?.Address,
            dto.DeliveryAddress, DateOnly.FromDateTime(DateTime.Today), 0m,
            dto.OrderProducts.Select(product => new OrderProduct($"Товар #{product.ProductId}", 0m, product.ProductQuantity)).ToList());
        _orders.Add(order);
        return Task.FromResult(order.Id);
    }
}