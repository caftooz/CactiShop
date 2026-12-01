namespace CactiShop.Desktop.Services.Interfaces;

public interface ICartService
{
    Task<IReadOnlyDictionary<int, int>> GetQuantitiesAsync(CancellationToken ct = default);
    Task SetProductQuantity(int productId, int quantity, CancellationToken ct = default);
    Task<int> GetProductQuantity(int productId, CancellationToken ct = default);
}
