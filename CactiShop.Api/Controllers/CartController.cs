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
public class CartController(AppDbContext context) : ControllerBase
{
    [HttpGet(ApiRoutes.Cart.ItemById)]
    public async Task<ActionResult<int>> GetCartProductQuantity(int productId, CancellationToken ct)
    {
        if (productId <= 0) return BadRequest(new { message = "Некорректный идентификатор товара" });
        var userId = GetUserId();
        var quantity = await context.CartItems
            .Where(item => item.UserId == userId && item.ProductId == productId)
            .Select(item => (int?)item.Quantity)
            .FirstOrDefaultAsync(ct);
        return Ok(quantity ?? 0);
    }

    [HttpPatch(ApiRoutes.Cart.Items)]
    public async Task<IActionResult> ChangeProductInCart(QuantityCartDto dto, CancellationToken ct)
    {
        if (dto.NewQuantity == 0) return await DeleteCartProduct(dto.ProductId, ct);
        if (dto.NewQuantity < 0)
            return BadRequest(new { message = "Количество товара в корзине не может быть меньше 1" });

        var userId = GetUserId();
        var cartItem = await context.CartItems
            .FirstOrDefaultAsync(item => item.ProductId == dto.ProductId && item.UserId == userId, ct);

        if (cartItem is not null)
        {
            cartItem.Quantity = dto.NewQuantity;
            await context.SaveChangesAsync(ct);
            return Ok();
        }

        if (!await context.Users.AnyAsync(user => user.Id == userId, ct))
            return BadRequest(new { message = "Пользователь не найден" });
        if (!await context.Products.AnyAsync(product => product.Id == dto.ProductId, ct))
            return BadRequest(new { message = "Товар не найден" });

        context.CartItems.Add(new CartItem { UserId = userId, ProductId = dto.ProductId, Quantity = dto.NewQuantity });
        await context.SaveChangesAsync(ct);
        return Ok();
    }

    [HttpDelete(ApiRoutes.Cart.ItemById)]
    public async Task<IActionResult> DeleteCartProduct(int productId, CancellationToken ct = default)
    {
        var userId = GetUserId();
        var item = await context.CartItems
            .FirstOrDefaultAsync(cartItem => cartItem.ProductId == productId && cartItem.UserId == userId, ct);
        if (item is null) return NoContent();
        context.CartItems.Remove(item);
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
}