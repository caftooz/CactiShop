using CactiShop.Api.Data;
using CactiShop.Api.Data.Models;
using CactiShop.Contracts;
using CactiShop.Contracts.Catalog;
using CactiShop.Contracts.OrderPoints;
using CactiShop.Contracts.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CactiShop.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;
    public AdminController(AppDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    [HttpGet(ApiRoutes.Admin.AllOrders)]
    public async Task<IActionResult> GetAllOrders()
    {
        var orders = await _context.Orders
            .AsNoTracking()
            .Include(o => o.Status)
            .Include(o => o.OrderPoint)
            .Include(o => o.OrderProducts).ThenInclude(p => p.Product)
            .ToListAsync();
        return Ok(orders.Select(o => new OrderDto(
            o.Id, o.Status.Name, o.OrderPoint?.Address, o.DeliveryAddress, o.Date, o.TotalPrice,
            o.OrderProducts.Select(p => new OrderProductsDto(p.Product.Name, p.ProductPrice, p.ProductQuantity)))).ToList());
    }

    [HttpGet(ApiRoutes.Admin.AllReviews)]
    public async Task<IActionResult> GetReviews()
    {
        var reviews = await _context.ProductReviews
            .Include(pr => pr.User)
            .Include(pr => pr.Product)
            .Select(pr => new ProductReviewListDto(pr.Id, pr.Text, pr.User.Name, pr.Product.Name, pr.Rate))
            .ToListAsync();

        return Ok(reviews);
    }

    [HttpGet(ApiRoutes.Admin.AllOrderStatuses)]
    public async Task<IActionResult> GetStatuses()
    {
        var statuses = await _context.OrderStatuses.ToListAsync();
        return Ok(statuses);
    }

    [HttpPost(ApiRoutes.Admin.AddProduct)]
    public async Task<IActionResult> AddProduct(CreateProductDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) || dto.Price < 0 || dto.UnitsPerPack < 1 || dto.Quantity < 0)
            return BadRequest(new { message = "Укажите название, неотрицательные цену и остаток, минимум одну штуку в упаковке." });
        if (!await _context.Categories.AnyAsync(c => c.Id == dto.CategoryId, ct))
            return BadRequest(new { message = "Категория не найдена." });

        var product = new Product
        {
            Name = dto.Name,
            CategoryId = dto.CategoryId,
            Description = dto.Description,
            Price = dto.Price,
            Quantity = dto.Quantity,
            ImagePath = dto.ImagePath,
            UnitsPerPack = dto.UnitsPerPack,
            IsActive = dto.IsActive
        };
        _context.Products.Add(product);
        await _context.SaveChangesAsync(ct);
        return Created();
    }

    [HttpPost(ApiRoutes.Admin.UploadImage)]
    public async Task<IActionResult> UploadImage(IFormFile image)
    {
        if (image == null || image.Length == 0) return BadRequest(new { message = "Файл не выбран" });

        var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            return BadRequest(new { message = "Поддерживаются только JPG, PNG и WebP." });
        if (image.Length > 10 * 1024 * 1024)
            return BadRequest(new { message = "Размер изображения не должен превышать 10 МБ." });

        var uploadsFolder = Path.Combine(_environment.WebRootPath, "image");
        Directory.CreateDirectory(uploadsFolder);
        var uniqueFilename = Guid.NewGuid().ToString("N") + extension;
        var filepath = Path.Combine(uploadsFolder, uniqueFilename);
        await using (var stream = new FileStream(filepath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            await image.CopyToAsync(stream, HttpContext.RequestAborted);

        return Ok(new { fileName = uniqueFilename });
    }

    [HttpPost(ApiRoutes.Admin.UpdateProduct)]
    public async Task<IActionResult> UpdateProduct(UpdateProductDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) || dto.Price < 0 || dto.UnitsPerPack < 1 || dto.Quantity < 0)
            return BadRequest(new { message = "Укажите название, неотрицательные цену и остаток, минимум одну штуку в упаковке." });
        var product = await _context.Products.FindAsync(new object[] { dto.Id }, HttpContext.RequestAborted);
        if (product == null) return BadRequest(new { message = "Продукт не найден" });
        var category = await _context.Categories.FirstOrDefaultAsync(c => c.Name == dto.CategoryName, HttpContext.RequestAborted);
        if (category == null) return BadRequest(new { message = $"Категория {dto.CategoryName} не найдена" });
        product.Name = dto.Name;
        product.Category = category;
        product.Price = dto.Price;
        product.ImagePath = dto.ImageUrl ?? "";
        product.Description = dto.Description;
        product.Quantity = dto.Quantity;
        product.UnitsPerPack = dto.UnitsPerPack;
        product.IsActive = dto.IsActive;
        if (!product.IsActive)
            _context.CartItems.RemoveRange(_context.CartItems.Where(i => i.ProductId == product.Id));
        await _context.SaveChangesAsync();
        return Ok();
    }

    [HttpDelete(ApiRoutes.Admin.DeleteProduct)]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var product = await _context.Products.FindAsync(new object[] { id }, HttpContext.RequestAborted);
        if (product == null) return NotFound(new { message = "Продукт не найден" });
        product.IsActive = false;
        var cartItems = await _context.CartItems.Where(item => item.ProductId == id).ToListAsync(HttpContext.RequestAborted);
        _context.CartItems.RemoveRange(cartItems);
        await _context.SaveChangesAsync(HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpPost(ApiRoutes.Admin.CreateCategory)]
    public async Task<ActionResult<CategoryDto>> CreateCategory(CreateCategoryDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest(new { message = "Введите название категории." });

        var name = dto.Name.Trim();
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        await LockCategoriesAsync(ct);
        if (await CategoryNameExistsAsync(name, null, ct))
            return Conflict(new { message = "Категория с таким названием уже существует." });

        var category = new Category { Name = name };
        _context.Categories.Add(category);
        await _context.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Created(ApiRoutes.Categories.List, new CategoryDto(category.Id, category.Name));
    }

    private Task LockCategoriesAsync(CancellationToken ct) =>
        _context.Database.ExecuteSqlRawAsync("""LOCK TABLE "Categories" IN SHARE ROW EXCLUSIVE MODE""", ct);

    private Task<bool> CategoryNameExistsAsync(string name, int? exceptId, CancellationToken ct) =>
        _context.Categories.AnyAsync(category => (exceptId == null || category.Id != exceptId) &&
            category.Name.ToLower() == name.ToLower(), ct);

    [HttpPut(ApiRoutes.Admin.UpdateCategory)]
    public async Task<IActionResult> UpdateCategory(Category category, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(category.Name)) return BadRequest(new { message = "Название категории обязательно." });
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        await LockCategoriesAsync(ct);
        if (await CategoryNameExistsAsync(category.Name.Trim(), category.Id, ct))
            return BadRequest(new { message = "Категория с таким названием уже существует." });
        var existingCategory = await _context.Categories.FindAsync(new object[] { category.Id }, ct);
        if (existingCategory == null) return BadRequest(new { message = "Категория не найдена" });

        existingCategory.Name = category.Name.Trim();
        await _context.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Ok();
    }

    [HttpDelete(ApiRoutes.Admin.DeleteCategory)]
    public async Task<IActionResult> DeleteCategory(int categoryId, CancellationToken ct = default)
    {
        var category = await _context.Categories.FindAsync(new object[] { categoryId }, ct);
        if (category == null) return NotFound(new { message = "Категория не найдена" });
        if (await _context.Products.AnyAsync(product => product.CategoryId == categoryId, ct))
            return BadRequest(new { message = "Нельзя удалить категорию, пока в ней есть товары." });

        _context.Remove(category);
        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPut(ApiRoutes.Admin.UpdateOrder)]
    public async Task<IActionResult> UpdateOrder(OrderDto order, CancellationToken ct = default)
    {
        var existingOrder = await _context.Orders
            .Include(o => o.OrderProducts)
            .FirstOrDefaultAsync(o => o.Id == order.Id, ct);

        if (existingOrder == null) return BadRequest(new { message = "Заказ не найден" });

        var status = await _context.OrderStatuses.FirstOrDefaultAsync(os => os.Name == order.Status, ct);
        if (status == null) return BadRequest(new { message = "Неизвестный передаваемый статус" });
        existingOrder.Status = status;

        await _context.SaveChangesAsync(ct);
        return Ok();
    }

    [HttpPost(ApiRoutes.Admin.UpdateOrderPoint)]
    public async Task<IActionResult> CreateOrderPoint(CreateOrderPointDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Address)) return BadRequest("Укажите адрес.");
        var address = dto.Address.Trim();
        if (await _context.OrderPoints.AnyAsync(p => p.Address == address, ct))
            return Conflict("Такой ПВЗ уже есть.");
        var point = new OrderPoint { Address = address };
        _context.OrderPoints.Add(point);
        await _context.SaveChangesAsync(ct);
        return Ok(new OrderPointDto(point.Id, point.Address));
    }

    [HttpPut(ApiRoutes.Admin.UpdateOrderPoint)]
    public async Task<IActionResult> UpdateOrderPoint(OrderPointDto orderPoint, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(orderPoint.Address)) return BadRequest(new { message = "Адрес пункта обязателен." });
        if (await _context.OrderPoints.AnyAsync(p => p.Id != orderPoint.Id && p.Address == orderPoint.Address.Trim(), ct))
            return BadRequest(new { message = "Пункт выдачи с таким адресом уже существует." });
        var existingOrderPoint = await _context.OrderPoints.FindAsync(new object[] { orderPoint.Id }, ct);
        if (existingOrderPoint == null) return BadRequest(new { message = "Пункт выдачи не найден" });

        existingOrderPoint.Address = orderPoint.Address.Trim();
        await _context.SaveChangesAsync(ct);
        return Ok();
    }

    [HttpDelete(ApiRoutes.Admin.DeleteOrderPoint)]
    public async Task<IActionResult> DeleteOrderPoint(int orderPointId, CancellationToken ct = default)
    {
        var orderPoint = await _context.OrderPoints.FindAsync(new object[] { orderPointId }, ct);
        if (orderPoint == null) return NotFound(new { message = "Пункт выдачи не найден" });
        if (await _context.Orders.AnyAsync(order => order.OrderPointId == orderPointId, ct))
            return BadRequest(new { message = "Нельзя удалить пункт, который используется в заказах." });

        _context.Remove(orderPoint);
        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete(ApiRoutes.Admin.DeleteReview)]
    public async Task<IActionResult> DeleteReview(int reviewId, CancellationToken ct = default)
    {
        var review = await _context.ProductReviews.FindAsync(new object[] { reviewId }, ct);
        if (review == null) return BadRequest(new { message = "Отзыв не найден" });

        _context.Remove(review);
        await _context.SaveChangesAsync(ct);
        return NoContent();
    }
}
