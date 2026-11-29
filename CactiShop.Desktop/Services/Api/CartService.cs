using CactiShop.Contracts;
using CactiShop.Contracts.Cart;
using CactiShop.Desktop.Services.Interfaces;

namespace CactiShop.Desktop.Services.Api;

public sealed class CartService(ApiClient apiClient) : ICartService
{
    public Task<int> GetProductQuantity(int productId, CancellationToken ct = default)
    {
        ValidateProductId(productId);
        return apiClient.GetAsync<int>(ApiRoutes.Cart.ItemByIdUrl(productId), ct);
    }

    public Task SetProductQuantity(int productId, int quantity, CancellationToken ct = default)
    {
        ValidateProductId(productId);
        if (quantity < 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        return quantity == 0
            ? apiClient.SendAsync(HttpMethod.Delete, ApiRoutes.Cart.ItemByIdUrl(productId), ct: ct)
            : apiClient.SendAsync(HttpMethod.Patch, ApiRoutes.Cart.Items,
                new QuantityCartDto(productId, quantity), ct);
    }

    private static void ValidateProductId(int productId)
    {
        if (productId <= 0) throw new ArgumentOutOfRangeException(nameof(productId));
    }
}