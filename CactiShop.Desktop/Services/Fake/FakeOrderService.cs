using CactiShop.Contracts.OrderPoints;
using CactiShop.Contracts.Orders;
using CactiShop.Desktop.Models;
using CactiShop.Desktop.Services.Interfaces;

namespace CactiShop.Desktop.Services.Fake;

public sealed class FakeOrderService(FakeCatalogService catalog, FakeCartService cart, ISessionService session) : IOrderService
{
    private readonly object _sync = new();
    private readonly List<Order> _orders = [];
    private readonly List<OrderPointDto> _points = [new(1, "Главный пункт выдачи, ул. Центральная, 1"), new(2, "Пункт выдачи, ул. Парковая, 5")];
    private readonly Dictionary<int, string> _owners = [];
    private string Login => session.CurrentUser?.Login ?? throw new InvalidOperationException("Войдите в аккаунт.");
    private int _nextId = 1;

    public Task<IReadOnlyList<Order>> GetUserOrdersAsync(bool? byDescending = null, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        lock (_sync)
        {
            IEnumerable<Order> result = _orders.Where(order => _owners[order.Id] == Login);
            if (byDescending.HasValue) result = byDescending.Value ? result.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id) : result.OrderBy(x => x.Date).ThenBy(x => x.Id);
            return Task.FromResult<IReadOnlyList<Order>>(result.ToList());
        }
    }

    public Task<IReadOnlyList<OrderPointDto>> GetOrderPointsAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        lock (_sync) return Task.FromResult<IReadOnlyList<OrderPointDto>>(_points.ToList());
    }

    public async Task<int> CreateOrderAsync(CreateOrderDto dto, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (dto.OrderProducts is null || !dto.OrderProducts.Any() || dto.OrderProducts.Any(p => p.ProductQuantity is < 1 or > 99))
            throw new ArgumentException("Заказ должен содержать товары с положительным количеством.", nameof(dto));
        var login = Login;
        var grouped = dto.OrderProducts.GroupBy(p => p.ProductId)
            .Select(g => (ProductId: g.Key, Quantity: g.Sum(x => x.ProductQuantity))).ToArray();
        if (grouped.Any(item => item.Quantity > 99) ||
            dto.OrderPointId.HasValue == !string.IsNullOrWhiteSpace(dto.DeliveryAddress))
            throw new ArgumentException("Проверьте количество и способ получения.");
        var fetched = await Task.WhenAll(grouped.Select(g => catalog.GetProductAsync(g.ProductId, ct)));
        var products = grouped.Select((g, index) => (Product: fetched[index], g.Quantity)).ToList();
        var total = products.Sum(p => p.Product.Price * p.Quantity);
        if (!dto.OrderPointId.HasValue && !DeliveryPolicy.AllowsDelivery(total))
            throw new InvalidOperationException("Выберите пункт выдачи.");
        lock (_sync)
        {
            var point = dto.OrderPointId is int pointId ? _points.FirstOrDefault(x => x.Id == pointId) : null;
            if (dto.OrderPointId.HasValue && point is null) throw new ArgumentException("Пункт выдачи не найден.", nameof(dto));
            catalog.Reserve(grouped);
            if (!dto.BuyNow) cart.RemoveOrdered(login, grouped.Select(item => item.ProductId));
            var order = new Order(_nextId++, "Создан", point?.Address, dto.DeliveryAddress, DateOnly.FromDateTime(DateTime.Today), total,
                products.Select(p => new OrderProduct(p.Product.Name, p.Product.Price, p.Quantity)).ToList());
            _owners.Add(order.Id, login);
            _orders.Add(order);
            return order.Id;
        }
    }

    internal IReadOnlyList<Order> GetAllOrders() { lock (_sync) return _orders.ToList(); }
    internal void UpdateOrder(Order updated)
    {
        lock (_sync)
        {
            var index = _orders.FindIndex(x => x.Id == updated.Id);
            if (index < 0) throw new KeyNotFoundException("Заказ не найден.");
            _orders[index] = updated;
        }
    }
    internal void UpdatePoint(OrderPointDto point)
    {
        lock (_sync)
        {
            if (point.Id == 0)
            {
                _points.Add(point with { Id = _points.Select(p => p.Id).DefaultIfEmpty().Max() + 1 });
                return;
            }
            var index = _points.FindIndex(x => x.Id == point.Id);
            if (index < 0) throw new KeyNotFoundException("Пункт выдачи не найден.");
            _points[index] = point with { Address = point.Address.Trim() };
        }
    }
    internal void DeletePoint(int id)
    {
        lock (_sync)
        {
            if (_orders.Any(o => o.OrderPoint == _points.FirstOrDefault(p => p.Id == id)?.Address)) throw new InvalidOperationException("Пункт привязан к заказу.");
            if (_points.RemoveAll(p => p.Id == id) == 0) throw new KeyNotFoundException("Пункт выдачи не найден.");
        }
    }
}
