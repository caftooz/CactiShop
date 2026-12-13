using CactiShop.Api.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace CactiShop.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<OrderStatus> OrderStatuses => Set<OrderStatus>();
    public DbSet<OrderPoint> OrderPoints => Set<OrderPoint>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderProduct> OrderProducts => Set<OrderProduct>();
    public DbSet<ProductReview> ProductReviews => Set<ProductReview>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<CartItem> CartItems => Set<CartItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Favorite>().HasKey(f => new { f.UserId, f.ProductId });
        modelBuilder.Entity<Product>().Property(p => p.UnitsPerPack).HasDefaultValue(1);
        modelBuilder.Entity<ProductReview>().HasIndex(r => new { r.ProductId, r.UserId }).IsUnique();
        modelBuilder.Entity<User>().HasIndex(u => u.Name).IsUnique();
        modelBuilder.Entity<CartItem>().HasKey(c => new { c.UserId, c.ProductId });
    }
}
