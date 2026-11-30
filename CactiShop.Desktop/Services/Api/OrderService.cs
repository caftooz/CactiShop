using System.Net.Http;
using CactiShop.Contracts;
using CactiShop.Contracts.OrderPoints;
using CactiShop.Contracts.Orders;
using CactiShop.Desktop.Models;
using CactiShop.Desktop.Services.Interfaces;

namespace CactiShop.Desktop.Services.Api;

public sealed class OrderService(ApiClient apiClient) : IOrderService
{
    public async Task<IReadOnlyList<Order>> GetUserOrdersAsync(bool? byDescending = null, CancellationToken ct = default)
    {
        var suffix = byDescending.HasValue ? $"?descending={byDescending.Value.ToString().ToLowerInvariant()}" : string.Empty;
        var dtos = await apiClient.GetAsync<List<OrderDto>>(ApiRoutes.Orders.OrdersUser + suffix, ct);
        return dtos.Select(Map).ToList();
    }

    public async Task<IReadOnlyList<OrderPointDto>> GetOrderPointsAsync(CancellationToken ct = default) =>
        await apiClient.GetAsync<List<OrderPointDto>>(ApiRoutes.Orders.GetOrderPoints, ct);

    public Task ChangeOrderStatusAsync(int orderId, CancellationToken ct = default) =>
        apiClient.SendAsync(HttpMethod.Patch, ApiRoutes.Orders.OrderById(orderId), ct: ct);

    public Task<int> CreateOrderAsync(CreateOrderDto dto, CancellationToken ct = default) =>
        apiClient.PostAsync<int>(ApiRoutes.Orders.CreateOrder, dto, ct);

    private static Order Map(OrderDto dto) => new(dto.Id, dto.Status, dto.OrderPoint, dto.DeliveryAddress,
        dto.Date, dto.TotalPrice, dto.OrderProducts.Select(p => new OrderProduct(p.ProductName, p.ProductPrice, p.ProductQuantity)));
}
