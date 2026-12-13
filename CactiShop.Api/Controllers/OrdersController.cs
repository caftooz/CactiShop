using System.Security.Claims;
using CactiShop.Api.Data;
using CactiShop.Api.Data.Models;
using CactiShop.Contracts.OrderPoints;
using CactiShop.Contracts.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CactiShop.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _context;
    public OrdersController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderDto>>> GetUserOrders(
        [FromQuery] bool? descending,
        CancellationToken ct)
    {
        var userId = GetUserId();
        var query = _context.Orders
            .AsNoTracking()
            .Where(order => order.UserId == userId)
            .Include(order => order.Status)
            .Include(order => order.OrderPoint)
            .Include(order => order.OrderProducts)
                .ThenInclude(product => product.Product);

        var orders = await query.ToListAsync(ct);
        orders = descending == true
            ? orders.OrderByDescending(order => order.Date).ThenByDescending(order => order.Id).ToList()
            : orders.OrderBy(order => order.Date).ThenBy(order => order.Id).ToList();
        return Ok(orders.Select(ToDto).ToList());
    }

    [HttpGet("order-points")]
    public async Task<ActionResult<IReadOnlyList<OrderPointDto>>> GetOrderPoints(CancellationToken ct)
    {
        var points = await _context.OrderPoints.AsNoTracking().OrderBy(point => point.Id)
            .Select(point => new OrderPointDto(point.Id, point.Address)).ToListAsync(ct);
        return Ok(points);
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder(CreateOrderDto dto, CancellationToken ct)
    {
        if (dto.OrderProducts is null || !dto.OrderProducts.Any())
            return BadRequest("Заказ не может быть пустым");

        if (dto.OrderProducts.Any(p => p.ProductQuantity is < 1 or > 99))
            return BadRequest("Количество каждого товара должно быть от 1 до 99.");

        var items = dto.OrderProducts
            .GroupBy(p => p.ProductId)
            .Select(g => new { ProductId = g.Key, Quantity = g.Sum(x => x.ProductQuantity) })
            .ToList();

        if (items.Any(item => item.Quantity > 99))
            return BadRequest("Количество каждого товара должно быть от 1 до 99.");
        if (dto.OrderPointId.HasValue == !string.IsNullOrWhiteSpace(dto.DeliveryAddress))
            return BadRequest("Выберите пункт выдачи или укажите адрес доставки.");

        var productIds = items.Select(item => item.ProductId).ToList();
        var userId = GetUserId();
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);

        var prices = await _context.Products
            .Where(p => productIds.Contains(p.Id) && p.IsActive)
            .ToDictionaryAsync(p => p.Id, p => new { p.Price, p.Quantity }, ct);

        if (prices.Count != items.Count)
            return BadRequest("Один или несколько товаров не найдены или сняты с продажи.");
        if (items.Any(item => item.Quantity > prices[item.ProductId].Quantity))
            return BadRequest("Количество товара превышает остаток на складе.");

        if (dto.OrderPointId is int pointId &&
            !await _context.OrderPoints.AnyAsync(point => point.Id == pointId, ct))
            return BadRequest("Пункт выдачи не найден.");

        if (dto.BuyNow && items.Count != 1)
            return BadRequest("Для быстрой покупки выберите один товар.");
        var total = items.Sum(item => prices[item.ProductId].Price * item.Quantity);
        if (!dto.OrderPointId.HasValue && !DeliveryPolicy.AllowsDelivery(total))
            return BadRequest($"Доставка доступна при сумме больше {DeliveryPolicy.Threshold} ₽.");

        foreach (var item in items.OrderBy(item => item.ProductId))
        {
            var changed = await _context.Products
                .Where(product => product.Id == item.ProductId && product.IsActive && product.Quantity >= item.Quantity)
                .ExecuteUpdateAsync(setters => setters.SetProperty(product => product.Quantity,
                    product => product.Quantity - item.Quantity), ct);
            if (changed == 0) return Conflict("Остаток изменился. Обновите корзину.");
        }

        if (!dto.BuyNow)
            await _context.CartItems.Where(item => item.UserId == userId && productIds.Contains(item.ProductId))
            .ExecuteDeleteAsync(ct);
        var order = new Order
        {
            OrderPointId = dto.OrderPointId,
            DeliveryAddress = dto.OrderPointId.HasValue ? null : dto.DeliveryAddress!.Trim(),
            UserId = userId,
            StatusId = 1,
            Date = DateOnly.FromDateTime(DateTime.UtcNow),
            OrderProducts = items.Select(op => new OrderProduct
            {
                ProductId = op.ProductId,
                ProductQuantity = op.Quantity,
                ProductPrice = prices[op.ProductId].Price
            }).ToList()
        };
        _context.Orders.Add(order);
        await _context.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);
        return Ok(order.Id);
    }
    private int GetUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(claim, out var userId))
            throw new UnauthorizedAccessException("В токене отсутствует идентификатор пользователя.");
        return userId;
    }

    private OrderDto ToDto(Order o) =>
        new OrderDto(
            o.Id,
            o.Status.Name,
            o.OrderPoint?.Address,
            o.DeliveryAddress,
            o.Date,
            o.TotalPrice,
            o.OrderProducts.Select(op =>
            new OrderProductsDto(op.Product.Name, op.ProductPrice, op.ProductQuantity))
            );
}
