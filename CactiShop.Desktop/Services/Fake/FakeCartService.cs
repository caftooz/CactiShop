using CactiShop.Desktop.Services.Interfaces;

namespace CactiShop.Desktop.Services.Fake;

public sealed class FakeCartService : ICartService
{
    private readonly Dictionary<int, int> _items = [];
    private readonly object _sync = new();

    public async Task<int> GetProductQuantity(int productId, CancellationToken ct = default)
    {
        ValidateProductId(productId);
        await Task.Delay(80, ct).ConfigureAwait(false);
        lock (_sync)
            return _items.GetValueOrDefault(productId);
    }

    public async Task SetProductQuantity(int productId, int quantity, CancellationToken ct = default)
    {
        ValidateProductId(productId);
        if (quantity is < 0 or > 99) throw new ArgumentOutOfRangeException(nameof(quantity), "Количество должно быть от 0 до 99.");
        await Task.Delay(80, ct).ConfigureAwait(false);
        lock (_sync)
        {
            if (quantity == 0) _items.Remove(productId);
            else _items[productId] = quantity;
        }
    }

    private static void ValidateProductId(int productId)
    {
        if (productId <= 0) throw new ArgumentOutOfRangeException(nameof(productId));
    }
}
