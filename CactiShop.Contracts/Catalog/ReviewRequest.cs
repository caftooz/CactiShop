using System.ComponentModel.DataAnnotations;

namespace CactiShop.Contracts.Catalog;

public record ReviewRequest([Range(1, 5)] int Rate,
    [Required, StringLength(2000)] string Body);
