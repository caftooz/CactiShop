using CactiShop.Api.Data;
using CactiShop.Api.Data.Models;
using CactiShop.Contracts;
using CactiShop.Contracts.Catalog;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CactiShop.Api.Controllers;

[ApiController]
public class CatalogController : ControllerBase
{
    private readonly AppDbContext _context;
    public CatalogController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet(ApiRoutes.Catalog.List)]
    public async Task<ActionResult<List<ProductListItemDto>>> GetCatalog([FromQuery] ProductQuery q, CancellationToken ct)
    {
        var showAll = q.IncludeInactive && User.IsInRole("Admin");
        var query = _context.Products.AsNoTracking().Where(p => showAll || p.IsActive);

        if (!string.IsNullOrWhiteSpace(q.Query))
            query = query.Where(p => EF.Functions.ILike(p.Name, $"%{q.Query.Trim()}%"));
        if (q.CategoryId is { } c) query = query.Where(p => p.CategoryId == c);
        if (q.MinPrice is { } min) query = query.Where(p => p.Price >= min);
        if (q.MaxPrice is { } max) query = query.Where(p => p.Price <= max);

        return await query.OrderBy(p => p.Id).Select(p => new ProductListItemDto(
            p.Id, p.Name, p.Price, p.Category.Name, p.ImagePath, p.ProductReviews.Average(r => (double?)r.Rate), p.Quantity, p.UnitsPerPack, p.IsActive))
            .ToListAsync(ct);
    }

    [HttpGet(ApiRoutes.Catalog.ById)]
    public async Task<IActionResult> GetById(int id)
    {
        var admin = User.IsInRole("Admin");
        var product = await _context.Products
            .Include(p => p.Category)
            .Include(p => p.ProductReviews)
            .ThenInclude(pr => pr.User).FirstOrDefaultAsync(p => p.Id == id && (p.IsActive || admin), HttpContext.RequestAborted);
        if (product == null) return NotFound(new { message = "Товар не найден" });

        return Ok(new ProductDetailsDto(
            ToListDto(product),
            product.Description,
            product.ProductReviews.Select(pr => new ProductReviewListDto(pr.Id, pr.Text, pr.User.Name, product.Name, pr.Rate)
        ).ToList()));
    }

    [HttpGet(ApiRoutes.Categories.List)]
    public async Task<ActionResult<List<CategoryDto>>> GetCategories(CancellationToken ct)
    {
        var categories = await _context.Categories.Select(c => new CategoryDto(c.Id, c.Name)).ToListAsync(ct);
        return Ok(categories);
    }

    private static ProductListItemDto ToListDto(Product p) =>
        new ProductListItemDto(
                p.Id,
                p.Name,
                p.Price,
                p.Category.Name,
                p.ImagePath,
                p.ProductReviews.Average(r => (double?)r.Rate),
                p.Quantity, p.UnitsPerPack, p.IsActive);
}
