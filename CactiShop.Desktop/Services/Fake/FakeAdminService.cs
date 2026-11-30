using CactiShop.Contracts.Catalog;
using CactiShop.Contracts.OrderPoints;
using CactiShop.Contracts.Orders;
using CactiShop.Desktop.Models;
using CactiShop.Desktop.Services.Interfaces;

namespace CactiShop.Desktop.Services.Fake;

/// <summary>Mutable in-memory administrator backend used by the Fake configuration.</summary>
public sealed class FakeAdminService(FakeCatalogService catalog, FakeOrderService orders) : IAdminService
{
    private readonly List<ProductReviewListDto> _reviews = [
        new(1, "Хорошее качество, рекомендую.", "demo-user", "Молоко 1 л"),
        new(2, "Доставили быстро.", "demo-user", "Хлеб бородинский")];
    private readonly List<OrderStatusDto> _statuses = [new(1, "Новый"), new(2, "Выполнен")];

    public Task<IReadOnlyList<Order>> GetAllOrdersAsync(CancellationToken ct = default)
    { ct.ThrowIfCancellationRequested(); return Task.FromResult(orders.GetAllOrders()); }
    public Task<IReadOnlyList<ProductReviewListDto>> GetAllReviewsAsync(CancellationToken ct = default)
    { ct.ThrowIfCancellationRequested(); return Task.FromResult<IReadOnlyList<ProductReviewListDto>>(_reviews.ToList()); }
    public Task<IReadOnlyList<OrderStatusDto>> GetOrderStatusesAsync(CancellationToken ct = default)
    { ct.ThrowIfCancellationRequested(); return Task.FromResult<IReadOnlyList<OrderStatusDto>>(_statuses.ToList()); }

    public Task<object> CreateProductAsync(CreateProductDto dto, CancellationToken ct = default)
    { ct.ThrowIfCancellationRequested(); catalog.AddProduct(dto); return Success(); }
    public Task<object> UpdateProductAsync(UpdateProductDto dto, CancellationToken ct = default)
    { ct.ThrowIfCancellationRequested(); Validate(dto.Name, dto.Price); catalog.UpdateProduct(dto); return Success(); }
    public Task<object> DeleteProductAsync(int id, CancellationToken ct = default)
    { ct.ThrowIfCancellationRequested(); catalog.DeleteProduct(id); return Success(); }
    public Task<object> UpdateCategoryAsync(Category category, CancellationToken ct = default)
    { ct.ThrowIfCancellationRequested(); if (string.IsNullOrWhiteSpace(category.Name)) throw new ArgumentException("Название категории обязательно."); catalog.UpdateCategory(category); return Success(); }
    public Task<object> DeleteCategoryAsync(int categoryId, CancellationToken ct = default)
    { ct.ThrowIfCancellationRequested(); catalog.DeleteCategory(categoryId); return Success(); }
    public Task<object> UpdateOrderAsync(Order order, CancellationToken ct = default)
    { ct.ThrowIfCancellationRequested(); if (!_statuses.Any(s => s.Name == order.Status)) throw new ArgumentException("Неизвестный статус заказа."); orders.UpdateOrder(order); return Success(); }
    public Task<object> DeleteOrderAsync(int orderId, CancellationToken ct = default)
    { ct.ThrowIfCancellationRequested(); orders.DeleteOrder(orderId); return Success(); }
    public Task<object> UpdateOrderPointAsync(OrderPointDto point, CancellationToken ct = default)
    { ct.ThrowIfCancellationRequested(); if (string.IsNullOrWhiteSpace(point.Address)) throw new ArgumentException("Адрес пункта обязателен."); orders.UpdatePoint(point); return Success(); }
    public Task<object> DeleteOrderPointAsync(int orderPointId, CancellationToken ct = default)
    { ct.ThrowIfCancellationRequested(); orders.DeletePoint(orderPointId); return Success(); }
    public Task<object> DeleteReviewAsync(int reviewId, CancellationToken ct = default)
    { ct.ThrowIfCancellationRequested(); if (_reviews.RemoveAll(x => x.Id == reviewId) == 0) throw new KeyNotFoundException("Отзыв не найден."); return Success(); }

    private static void Validate(string name, decimal price)
    { if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Название товара обязательно."); if (price < 0) throw new ArgumentOutOfRangeException(nameof(price)); }
    private static async Task<object> Success()
    {
        return new { success = true };
    }
}
