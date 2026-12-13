namespace CactiShop.Contracts.Catalog;

public record ProductReviewListDto(int Id, string Body, string Username, string ProductName, int Rate = 0);
