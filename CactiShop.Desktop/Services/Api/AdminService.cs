using System.Net.Http;
using CactiShop.Contracts;
using CactiShop.Contracts.Catalog;
using CactiShop.Contracts.OrderPoints;
using CactiShop.Contracts.Orders;
using CactiShop.Desktop.Models;
using CactiShop.Desktop.Services.Interfaces;

namespace CactiShop.Desktop.Services.Api;

public sealed class AdminService(ApiClient apiClient) : IAdminService
{
    public async Task<IReadOnlyList<Order>> GetAllOrdersAsync(CancellationToken ct = default)
    {
        var dtos = await apiClient.GetAsync<List<OrderDto>>(ApiRoutes.Admin.AllOrders, ct);
        return dtos.Select(d => new Order(d.Id, d.Status, d.OrderPoint, d.DeliveryAddress, d.Date, d.TotalPrice,
            d.OrderProducts.Select(p => new OrderProduct(p.ProductName, p.ProductPrice, p.ProductQuantity)))).ToList();
    }

    public async Task<IReadOnlyList<ProductReviewListDto>> GetAllReviewsAsync(CancellationToken ct = default) =>
        await apiClient.GetAsync<List<ProductReviewListDto>>(ApiRoutes.Admin.AllReviews, ct);

    public async Task<IReadOnlyList<OrderStatusDto>> GetOrderStatusesAsync(CancellationToken ct = default) =>
        await apiClient.GetAsync<List<OrderStatusDto>>(ApiRoutes.Admin.AllOrderStatuses, ct);

    public async Task CreateProductAsync(CreateProductDto dto, CancellationToken ct = default)
    {
        await apiClient.SendAsync(HttpMethod.Post, ApiRoutes.Admin.AddProduct, dto, ct);
    }

    public async Task UpdateProductAsync(UpdateProductDto dto, CancellationToken ct = default)
    {
        await apiClient.SendAsync(HttpMethod.Post, ApiRoutes.Admin.UpdateProduct, dto, ct);
    }

    public async Task DeleteProductAsync(int id, CancellationToken ct = default)
    {
        await apiClient.SendAsync(HttpMethod.Delete, ApiRoutes.Admin.DeleteProduct + $"?id={id}", ct: ct);
    }

    public Task CreateCategoryAsync(CreateCategoryDto dto, CancellationToken ct = default) =>
        apiClient.SendAsync(HttpMethod.Post, ApiRoutes.Admin.CreateCategory, dto, ct);

    public async Task UpdateCategoryAsync(Category category, CancellationToken ct = default)
    {
        await apiClient.SendAsync(HttpMethod.Put, ApiRoutes.Admin.UpdateCategory, category, ct);
    }

    public async Task DeleteCategoryAsync(int categoryId, CancellationToken ct = default)
    {
        await apiClient.SendAsync(HttpMethod.Delete, ApiRoutes.Admin.DeleteCategory + $"?categoryId={categoryId}", ct: ct);
    }

    public async Task UpdateOrderAsync(Order order, CancellationToken ct = default)
    {
        var dto = new OrderDto(order.Id, order.Status, order.OrderPoint, order.DeliveryAddress,
            order.Date, order.TotalPrice, order.OrderProducts.Select(p => new OrderProductsDto(p.ProductName, p.ProductPrice, p.ProductQuantity)));
        await apiClient.SendAsync(HttpMethod.Put, ApiRoutes.Admin.UpdateOrder, dto, ct);
    }

    public async Task DeleteOrderAsync(int orderId, CancellationToken ct = default)
    {
        await apiClient.SendAsync(HttpMethod.Delete, ApiRoutes.Admin.DeleteOrder + $"?orderId={orderId}", ct: ct);
    }

    public async Task UpdateOrderPointAsync(OrderPointDto orderPoint, CancellationToken ct = default)
    {
        await apiClient.SendAsync(HttpMethod.Put, ApiRoutes.Admin.UpdateOrderPoint, orderPoint, ct);
    }

    public async Task DeleteOrderPointAsync(int orderPointId, CancellationToken ct = default)
    {
        await apiClient.SendAsync(HttpMethod.Delete, ApiRoutes.Admin.DeleteOrderPoint + $"?orderPointId={orderPointId}", ct: ct);
    }

    public async Task DeleteReviewAsync(int reviewId, CancellationToken ct = default)
    {
        await apiClient.SendAsync(HttpMethod.Delete, ApiRoutes.Admin.DeleteReview + $"?reviewId={reviewId}", ct: ct);
    }

}
