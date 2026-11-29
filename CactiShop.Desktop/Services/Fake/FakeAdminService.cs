using CactiShop.Contracts.Catalog;
using CactiShop.Contracts.OrderPoints;
using CactiShop.Contracts.Orders;
using CactiShop.Desktop.Models;
using CactiShop.Desktop.Services.Interfaces;

namespace CactiShop.Desktop.Services.Fake;

public sealed class FakeAdminService : IAdminService
{
    public Task<IReadOnlyList<Order>> GetAllOrdersAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Order>>(Array.Empty<Order>());

    public Task<IReadOnlyList<ProductReviewListDto>> GetAllReviewsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ProductReviewListDto>>(Array.Empty<ProductReviewListDto>());

    public Task<IReadOnlyList<OrderStatusDto>> GetOrderStatusesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<OrderStatusDto>>([new(1, "Новый"), new(2, "Выполнен")]);

    public Task<object> UpdateProductAsync(UpdateProductDto dto, CancellationToken ct = default) => Completed();
    public Task<object> DeleteProductAsync(int id, CancellationToken ct = default) => Completed();
    public Task<object> UpdateCategoryAsync(Category category, CancellationToken ct = default) => Completed();
    public Task<object> DeleteCategoryAsync(int categoryId, CancellationToken ct = default) => Completed();
    public Task<object> UpdateOrderAsync(Order order, CancellationToken ct = default) => Completed();
    public Task<object> DeleteOrderAsync(int orderId, CancellationToken ct = default) => Completed();
    public Task<object> UpdateOrderPointAsync(OrderPointDto orderPoint, CancellationToken ct = default) => Completed();
    public Task<object> DeleteOrderPointAsync(int orderPointId, CancellationToken ct = default) => Completed();
    public Task<object> DeleteReviewAsync(int reviewId, CancellationToken ct = default) => Completed();

    private static Task<object> Completed() => Task.FromResult<object>(new { success = true });
}