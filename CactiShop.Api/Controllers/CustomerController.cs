using System.Security.Claims;
using CactiShop.Api.Data;
using CactiShop.Contracts;
using CactiShop.Contracts.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CactiShop.Api.Controllers;

[ApiController, Authorize]
public sealed class CustomerController(AppDbContext db) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet(ApiRoutes.Favorites)]
    public Task<List<int>> Favorites(CancellationToken ct) =>
        db.Favorites.Where(f => f.UserId == UserId).Select(f => f.ProductId).ToListAsync(ct);

    [HttpPut(ApiRoutes.Favorites + "/{id:int}")]
    public async Task<IActionResult> SaveFavorite(int id, CancellationToken ct)
    {
        if (!await db.Products.AnyAsync(p => p.Id == id && p.IsActive, ct)) return NotFound();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""INSERT INTO "Favorites" ("UserId", "ProductId") VALUES ({UserId}, {id}) ON CONFLICT DO NOTHING""", ct);
        return NoContent();
    }

    [HttpDelete(ApiRoutes.Favorites + "/{id:int}")]
    public async Task<IActionResult> RemoveFavorite(int id, CancellationToken ct)
    {
        await db.Favorites.Where(f => f.UserId == UserId && f.ProductId == id).ExecuteDeleteAsync(ct);
        return NoContent();
    }

    [HttpPut(ApiRoutes.Catalog.ById + "/reviews")]
    public async Task<IActionResult> Review(int id, ReviewRequest dto, CancellationToken ct)
    {
        if (!await db.Products.AnyAsync(p => p.Id == id && p.IsActive, ct)) return NotFound();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "ProductReviews" ("UserId", "ProductId", "Rate", "Text", "Title")
            VALUES ({UserId}, {id}, {dto.Rate}, {dto.Body.Trim()}, '')
            ON CONFLICT ("ProductId", "UserId") DO UPDATE SET "Rate" = EXCLUDED."Rate", "Text" = EXCLUDED."Text"
            """, ct);
        return NoContent();
    }
}
