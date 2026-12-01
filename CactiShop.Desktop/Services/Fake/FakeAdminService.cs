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
    private readonly List<OrderStatusDto> _statuses = [new(1, "Создан"), new(2, "Собирается"), new(3, "В пути"),
        new(4, "Готов к выдаче"), new(5, "Получен"), new(6, "Отменён")];

    public Task<IReadOnlyList<Order>> GetAllOrdersAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(orders.GetAllOrders());
    }
    public Task<IReadOnlyList<ProductReviewListDto>> GetAllReviewsAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<ProductReviewListDto>>(_reviews.ToList());
    }
    public Task<IReadOnlyList<OrderStatusDto>> GetOrderStatusesAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<OrderStatusDto>>(_statuses.ToList());
    }

    public Task CreateProductAsync(CreateProductDto dto, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        catalog.AddProduct(dto);
        return Task.CompletedTask;
    }
    public Task UpdateProductAsync(UpdateProductDto dto, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        Validate(dto.Name, dto.Price);
        catalog.UpdateProduct(dto);
        return Task.CompletedTask;
    }
    public Task DeleteProductAsync(int id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        catalog.DeleteProduct(id);
        return Task.CompletedTask;
    }
    public Task CreateCategoryAsync(CreateCategoryDto dto, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        catalog.AddCategory(dto.Name);
        return Task.CompletedTask;
    }

    public Task UpdateCategoryAsync(Category category, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(category.Name)) throw new ArgumentException("Название категории обязательно.");
        catalog.UpdateCategory(category);
        return Task.CompletedTask;
    }
    public Task DeleteCategoryAsync(int categoryId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        catalog.DeleteCategory(categoryId);
        return Task.CompletedTask;
    }
    public Task UpdateOrderAsync(Order order, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (!_statuses.Any(s => s.Name == order.Status)) throw new ArgumentException("Неизвестный статус заказа.");
        orders.UpdateOrder(order);
        return Task.CompletedTask;
    }
    public Task DeleteOrderAsync(int orderId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        orders.DeleteOrder(orderId);
        return Task.CompletedTask;
    }
    public Task UpdateOrderPointAsync(OrderPointDto point, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(point.Address)) throw new ArgumentException("Адрес пункта обязателен.");
        orders.UpdatePoint(point);
        return Task.CompletedTask;
    }
    public Task DeleteOrderPointAsync(int orderPointId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        orders.DeletePoint(orderPointId);
        return Task.CompletedTask;
    }
    public Task DeleteReviewAsync(int reviewId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (_reviews.RemoveAll(x => x.Id == reviewId) == 0) throw new KeyNotFoundException("Отзыв не найден.");
        return Task.CompletedTask;
    }

    private static void Validate(string name, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Название товара обязательно.");
        if (price < 0) throw new ArgumentOutOfRangeException(nameof(price));
    }
}
