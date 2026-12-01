using CactiShop.Desktop.Services.Interfaces;

namespace CactiShop.Desktop.Services.Fake;

public sealed class FakeCartService(ISessionService session, FakeCatalogService catalog) : ICartService
{
    private readonly Dictionary<(string Login, int Id), int> _items = [];
    private readonly object _sync = new();

    private string Login => session.CurrentUser?.Login ?? throw new InvalidOperationException("Войдите в аккаунт.");

    public Task<IReadOnlyDictionary<int, int>> GetQuantitiesAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var login = Login;
        lock (_sync)
            return Task.FromResult<IReadOnlyDictionary<int, int>>(_items.Where(x => x.Key.Login == login)
                .ToDictionary(x => x.Key.Id, x => x.Value));
    }

    public async Task<int> GetProductQuantity(int productId, CancellationToken ct = default)
    {
        ValidateProductId(productId);
        var key = (Login, productId);
        await Task.Delay(80, ct);
        lock (_sync)
            return _items.GetValueOrDefault(key);
    }

    public async Task SetProductQuantity(int productId, int quantity, CancellationToken ct = default)
    {
        ValidateProductId(productId);
        if (quantity is < 0 or > 99) throw new ArgumentOutOfRangeException(nameof(quantity), "Количество должно быть от 0 до 99.");
        var key = (Login, productId);
        await Task.Delay(80, ct);
        if (quantity > 0) catalog.ValidateStock(productId, quantity);
        lock (_sync)
        {
            if (quantity == 0) _items.Remove(key);
            else _items[key] = quantity;
        }
    }

    internal void RemoveOrdered(string login, IEnumerable<int> ids)
    {
        lock (_sync)
            foreach (var id in ids) _items.Remove((login, id));
    }

    private static void ValidateProductId(int productId)
    {
        if (productId <= 0) throw new ArgumentOutOfRangeException(nameof(productId));
    }
}
