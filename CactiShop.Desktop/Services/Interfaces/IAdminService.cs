using CactiShop.Contracts.Catalog;
using CactiShop.Contracts.OrderPoints;
using CactiShop.Contracts.Orders;
using CactiShop.Desktop.Models;

namespace CactiShop.Desktop.Services.Interfaces;

public interface IAdminService
{
    Task<IReadOnlyList<Order>> GetAllOrdersAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ProductReviewListDto>> GetAllReviewsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<OrderStatusDto>> GetOrderStatusesAsync(CancellationToken ct = default);

    Task CreateProductAsync(CreateProductDto dto, CancellationToken ct = default);
    Task UpdateProductAsync(UpdateProductDto dto, CancellationToken ct = default);
    Task DeleteProductAsync(int id, CancellationToken ct = default);

    Task CreateCategoryAsync(CreateCategoryDto dto, CancellationToken ct = default);
    Task UpdateCategoryAsync(Category category, CancellationToken ct = default);
    Task DeleteCategoryAsync(int categoryId, CancellationToken ct = default);

    Task UpdateOrderAsync(Order order, CancellationToken ct = default);
    Task DeleteOrderAsync(int orderId, CancellationToken ct = default);

    Task UpdateOrderPointAsync(OrderPointDto orderPoint, CancellationToken ct = default);
    Task DeleteOrderPointAsync(int orderPointId, CancellationToken ct = default);

    Task DeleteReviewAsync(int reviewId, CancellationToken ct = default);
}
