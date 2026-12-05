using Microsoft.EntityFrameworkCore;
using CarPartShop.Backend.Models;

namespace CarPartShop.Backend.Data;

public class ShopDbContext : DbContext
{
    public ShopDbContext(DbContextOptions<ShopDbContext> options) : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<CarPart> CarParts => Set<CarPart>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<ReturnRequest> ReturnRequests => Set<ReturnRequest>();
    public DbSet<VehicleModel> Vehicles => Set<VehicleModel>();
    public DbSet<ProductReview> ProductReviews => Set<ProductReview>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ShopUser> ShopUsers => Set<ShopUser>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<UserWishlistItem> UserWishlistItems => Set<UserWishlistItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).IsRequired().HasMaxLength(100);
            entity.Property(c => c.Slug).IsRequired().HasMaxLength(100);
            entity.HasIndex(c => c.Slug).IsUnique();
        });

        modelBuilder.Entity<CarPart>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Name).IsRequired().HasMaxLength(200);
            entity.Property(p => p.PartNumber).IsRequired().HasMaxLength(100);
            entity.Property(p => p.Price).HasPrecision(18, 2);
            entity.Property(p => p.Manufacturer).HasMaxLength(100);
            entity.HasOne(p => p.Category)
                  .WithMany(c => c.Parts)
                  .HasForeignKey(p => p.CategoryId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(o => o.Id);
            entity.Property(o => o.TotalPrice).HasPrecision(18, 2);
            entity.Property(o => o.ShippingCost).HasPrecision(18, 2);
            entity.Property(o => o.DiscountAmount).HasPrecision(18, 2);
            entity.Property(o => o.Status).HasMaxLength(50);
            entity.Property(o => o.PaymentMethod).HasMaxLength(50);
            entity.Property(o => o.TransactionId).HasMaxLength(100);
            entity.Property(o => o.BuyerNip).HasMaxLength(30);
            entity.Property(o => o.ReturnStatus).HasMaxLength(50);
            entity.Property(o => o.TrackingNumber).HasMaxLength(100);
            entity.Property(o => o.CourierName).HasMaxLength(100);
            entity.Property(o => o.DiscountCode).HasMaxLength(50);
            entity.Property(o => o.InvoiceNumber).HasMaxLength(100);
            entity.HasMany(o => o.Items)
                  .WithOne(i => i.Order)
                  .HasForeignKey(i => i.OrderId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(o => o.Returns)
                  .WithOne(r => r.Order)
                  .HasForeignKey(r => r.OrderId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(i => i.Id);
            entity.Property(i => i.UnitPrice).HasPrecision(18, 2);
            entity.Property(i => i.TotalPrice).HasPrecision(18, 2);
            entity.HasOne(i => i.CarPart)
                  .WithMany()
                  .HasForeignKey(i => i.CarPartId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ReturnRequest>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Reason).IsRequired().HasMaxLength(250);
            entity.Property(r => r.AdminNotes).HasMaxLength(500);
            entity.Property(r => r.Status).HasMaxLength(50);
        });

        modelBuilder.Entity<VehicleModel>(entity =>
        {
            entity.HasKey(v => v.Id);
            entity.Property(v => v.Make).IsRequired().HasMaxLength(100);
            entity.Property(v => v.Model).IsRequired().HasMaxLength(100);
            entity.HasIndex(v => new { v.Make, v.Model });
        });

        modelBuilder.Entity<ProductReview>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.AuthorName).IsRequired().HasMaxLength(100);
            entity.Property(r => r.Comment).IsRequired().HasMaxLength(1000);
            entity.HasOne(r => r.CarPart)
                  .WithMany(p => p.Reviews)
                  .HasForeignKey(r => r.CarPartId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(n => n.Id);
            entity.Property(n => n.Title).IsRequired().HasMaxLength(200);
            entity.Property(n => n.Message).IsRequired().HasMaxLength(1000);
            entity.Property(n => n.Type).HasMaxLength(50);
            entity.Property(n => n.Link).HasMaxLength(250);
            entity.HasIndex(n => n.CreatedAt);
        });

        modelBuilder.Entity<ShopUser>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Username).IsRequired().HasMaxLength(64);
            entity.Property(u => u.Email).IsRequired().HasMaxLength(150);
            entity.Property(u => u.PasswordHash).IsRequired().HasMaxLength(500);
            entity.Property(u => u.FullName).HasMaxLength(150);
            entity.Property(u => u.Phone).HasMaxLength(50);
            entity.Property(u => u.ShippingAddress).HasMaxLength(300);
            entity.Property(u => u.PreferredCourier).HasMaxLength(100);
            entity.Property(u => u.CompanyNip).HasMaxLength(30);
            entity.Property(u => u.Roles).IsRequired().HasMaxLength(100);
            entity.HasIndex(u => u.Username).IsUnique();
            entity.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Coupon>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Code).IsRequired().HasMaxLength(50);
            entity.Property(c => c.Description).IsRequired().HasMaxLength(250);
            entity.Property(c => c.DiscountPercent).HasPrecision(18, 2);
            entity.Property(c => c.DiscountFixed).HasPrecision(18, 2);
            entity.Property(c => c.MinOrderAmount).HasPrecision(18, 2);
            entity.HasIndex(c => c.Code).IsUnique();
        });

        modelBuilder.Entity<UserWishlistItem>(entity =>
        {
            entity.HasKey(w => w.Id);
            entity.Property(w => w.UserId).IsRequired().HasMaxLength(100);
            entity.HasIndex(w => new { w.UserId, w.CarPartId }).IsUnique();
            entity.HasOne(w => w.CarPart)
                  .WithMany()
                  .HasForeignKey(w => w.CarPartId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
