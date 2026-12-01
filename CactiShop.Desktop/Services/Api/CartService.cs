using System.Net.Http;
using CactiShop.Contracts;
using CactiShop.Contracts.Cart;
using CactiShop.Desktop.Services.Interfaces;

namespace CactiShop.Desktop.Services.Api;

public sealed class CartService(ApiClient apiClient) : ICartService
{
    public async Task<IReadOnlyDictionary<int, int>> GetQuantitiesAsync(CancellationToken ct = default) =>
        await apiClient.GetAsync<Dictionary<int, int>>(ApiRoutes.Cart.Items, ct);

    public async Task<int> GetProductQuantity(int productId, CancellationToken ct = default)
    {
        if (productId <= 0) throw new ArgumentOutOfRangeException(nameof(productId));
        return await apiClient.GetAsync<int>(ApiRoutes.Cart.ItemByIdUrl(productId), ct);
    }

    public Task SetProductQuantity(int productId, int quantity, CancellationToken ct = default)
    {
        if (productId <= 0) throw new ArgumentOutOfRangeException(nameof(productId));
        if (quantity is < 0 or > 99) throw new ArgumentOutOfRangeException(nameof(quantity), "Количество должно быть от 0 до 99.");
        return quantity == 0
            ? apiClient.SendAsync(HttpMethod.Delete, ApiRoutes.Cart.ItemByIdUrl(productId), ct: ct)
            : apiClient.SendAsync(HttpMethod.Patch, ApiRoutes.Cart.Items,
                new QuantityCartDto(productId, quantity), ct);
    }
}
