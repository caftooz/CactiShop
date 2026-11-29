using System.Security.Claims;
using CactiShop.Api.Data;
using CactiShop.Api.Data.Models;
using CactiShop.Contracts.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CactiShop.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class OrdersController(AppDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderDto>>> GetUserOrders(
        [FromQuery] bool? descending, CancellationToken ct)
    {
        var userId = GetUserId();
        var orders = await context.Orders
            .AsNoTracking()
            .Where(order => order.UserId == userId)
            .Include(order => order.Status)
            .Include(order => order.OrderPoint)
            .Include(order => order.OrderProducts).ThenInclude(product => product.Product)
            .ToListAsync(ct);

        orders = descending == true
            ? orders.OrderByDescending(order => order.Date).ToList()
            : orders.OrderBy(order => order.Date).ToList();
        return Ok(orders.Select(ToDto).ToList());
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder(CreateOrderDto dto, CancellationToken ct)
    {
        var products = dto.OrderProducts?.ToList();
        if (products is null || products.Count == 0)
            return BadRequest(new { message = "Заказ не может быть пустым" });
        if (products.Any(product => product.ProductId <= 0 || product.ProductQuantity <= 0))
            return BadRequest(new { message = "Товар и количество должны быть положительными" });

        var items = products.GroupBy(product => product.ProductId)
            .Select(group => new { ProductId = group.Key, Quantity = group.Sum(item => item.ProductQuantity) })
            .ToList();
        var prices = await context.Products
            .Where(product => items.Select(item => item.ProductId).Contains(product.Id))
            .ToDictionaryAsync(product => product.Id, product => product.Price, ct);
        if (prices.Count != items.Count)
            return BadRequest(new { message = "Один или несколько товаров не найдены" });

        if (dto.OrderPointId is int pointId &&
            !await context.OrderPoints.AnyAsync(point => point.Id == pointId, ct))
            return BadRequest(new { message = "Пункт выдачи не найден" });

        var order = new Order
        {
            OrderPointId = dto.OrderPointId,
            DeliveryAddress = dto.DeliveryAddress,
            UserId = GetUserId(),
            StatusId = 1,
            Date = DateOnly.FromDateTime(DateTime.UtcNow),
            OrderProducts = items.Select(item => new OrderProduct
            {
                ProductId = item.ProductId,
                ProductQuantity = item.Quantity,
                ProductPrice = prices[item.ProductId]
            }).ToList()
        };

        context.Orders.Add(order);
        await context.SaveChangesAsync(ct);
        return Ok(order.Id);
    }

    [HttpPatch("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ChangeOrderStatus(int id, CancellationToken ct)
    {
        var order = await context.Orders.FindAsync([id], ct);
        if (order is null) return NotFound();

        order.StatusId = order.StatusId == 1 ? 2 : 1;
        await context.SaveChangesAsync(ct);
        return NoContent();
    }

    private int GetUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(claim, out var userId))
            throw new UnauthorizedAccessException("В токене отсутствует идентификатор пользователя.");
        return userId;
    }

    private static OrderDto ToDto(Order order) => new(
        order.Id, order.Status.Name, order.OrderPoint?.Address, order.DeliveryAddress, order.Date,
        order.TotalPrice,
        order.OrderProducts.Select(product =>
            new OrderProductsDto(product.Product.Name, product.ProductPrice, product.ProductQuantity)));
}