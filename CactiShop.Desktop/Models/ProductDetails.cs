using CactiShop.Contracts.Catalog;

namespace CactiShop.Desktop.Models;

public record ProductDetails(
    int Id,
    string Name,
    string CategoryName,
    decimal Price,
    string? ImageUrl,
    double? AvgRating,
    string Description, int StockQuantity = 0, int UnitsPerPack = 1, bool IsActive = true, IReadOnlyList<ProductReviewListDto>? Reviews = null
    );
