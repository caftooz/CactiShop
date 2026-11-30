using System.Security.Claims;
using CactiShop.Api.Data;
using CactiShop.Api.Data.Models;
using CactiShop.Contracts;
using CactiShop.Contracts.Cart;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CactiShop.Api.Controllers;

[ApiController]
[Authorize]
public class CartController : ControllerBase
{
    private readonly AppDbContext _context;
    public CartController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet(ApiRoutes.Cart.ItemById)]
    public async Task<ActionResult<int>> GetCartProductQuantity(int productId)
    {
        if (productId <= 0)
            return BadRequest(new { message = "Некорректный идентификатор товара" });

        var userId = GetUserId();
        var quantity = await _context.CartItems
            .Where(item => item.UserId == userId && item.ProductId == productId)
            .Select(item => (int?)item.Quantity)
            .FirstOrDefaultAsync(HttpContext.RequestAborted);

        return Ok(quantity ?? 0);
    }

    [HttpPatch(ApiRoutes.Cart.Items)]
    public async Task<IActionResult> ChangeProductInCart(QuantityCartDto dto, CancellationToken ct)
    {
        if (dto.NewQuantity == 0)
            return await DeleteCartProduct(dto.ProductId, ct);

        if (dto.ProductId <= 0 || dto.NewQuantity is < 0 or > 99)
            return BadRequest(new { message = "Укажите корректный товар и количество от 1 до 99." });

        int userId = GetUserId();
        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == dto.ProductId && p.IsActive, ct);
        if (product is null) return BadRequest(new { message = "Товар не найден или снят с продажи." });
        if (dto.NewQuantity > product.Quantity)
            return BadRequest(new { message = $"Доступно только {product.Quantity} шт." });
        CartItem? cartItem = await _context.CartItems.FirstOrDefaultAsync(ci => ci.ProductId == dto.ProductId && ci.UserId == userId, ct);
        if (cartItem != null)
        {
            cartItem.Quantity = dto.NewQuantity;
            await _context.SaveChangesAsync(ct);
            return Ok();
        }

        if (!await _context.Users.AnyAsync(u => u.Id == userId, ct))
            return BadRequest(new { message = "Пользователь не найден" });
        _context.CartItems.Add(new CartItem
        {
            UserId = userId,
            ProductId = dto.ProductId,
            Quantity = dto.NewQuantity
        });

        await _context.SaveChangesAsync(ct);
        return Ok();
    }

    [HttpDelete(ApiRoutes.Cart.ItemById)]
    public async Task<IActionResult> DeleteCartProduct(int productId, CancellationToken ct = default)
    {
        var userId = GetUserId();

        var cartItem = await _context.CartItems.FirstOrDefaultAsync(ci => ci.ProductId == productId && ci.UserId == userId, ct);

        if (cartItem == null)
            return BadRequest(new { message = "Товара нет в корзине" });

        _context.CartItems.Remove(cartItem);
        await _context.SaveChangesAsync(ct);

        return NoContent();
    }

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
