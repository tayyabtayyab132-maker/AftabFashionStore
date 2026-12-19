using AftabFashionStore.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AftabFashionStore.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<CustomerProfile> CustomerProfiles => Set<CustomerProfile>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<CustomerProfile>()
            .HasIndex(p => p.UserId).IsUnique();
        builder.Entity<CustomerProfile>()
            .HasOne(p => p.User).WithOne(u => u.Profile)
            .HasForeignKey<CustomerProfile>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Address>()
            .HasOne(a => a.User).WithMany(u => u.Addresses)
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Category>()
            .HasIndex(c => c.Name).IsUnique();

        builder.Entity<Product>()
            .Property(p => p.Price).HasPrecision(18, 2);
        builder.Entity<Product>()
            .Property(p => p.CompareAtPrice).HasPrecision(18, 2);
        builder.Entity<Product>()
            .HasOne(p => p.Category).WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ProductVariant>()
            .HasOne(v => v.Product).WithMany(p => p.Variants)
            .HasForeignKey(v => v.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ProductVariant>()
            .HasIndex(v => new { v.ProductId, v.Size, v.Colour }).IsUnique();

        builder.Entity<Cart>()
            .HasIndex(c => c.UserId).IsUnique();
        builder.Entity<Cart>()
            .HasOne(c => c.User).WithOne(u => u.Cart)
            .HasForeignKey<Cart>(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<CartItem>()
            .HasOne(i => i.Cart).WithMany(c => c.Items)
            .HasForeignKey(i => i.CartId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<CartItem>()
            .HasOne(i => i.ProductVariant).WithMany()
            .HasForeignKey(i => i.ProductVariantId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<CartItem>()
            .HasIndex(i => new { i.CartId, i.ProductVariantId }).IsUnique();

        builder.Entity<Order>()
            .HasIndex(o => o.OrderNumber).IsUnique();
        builder.Entity<Order>().Property(o => o.Subtotal).HasPrecision(18, 2);
        builder.Entity<Order>().Property(o => o.DeliveryFee).HasPrecision(18, 2);
        builder.Entity<Order>().Property(o => o.Total).HasPrecision(18, 2);
        builder.Entity<Order>()
            .HasOne(o => o.User).WithMany(u => u.Orders)
            .HasForeignKey(o => o.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Order>()
            .HasOne(o => o.Address).WithMany()
            .HasForeignKey(o => o.AddressId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<OrderItem>()
            .Property(i => i.UnitPrice).HasPrecision(18, 2);
        builder.Entity<OrderItem>()
            .HasOne(i => i.Order).WithMany(o => o.Items)
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<OrderItem>()
            .HasOne(i => i.ProductVariant).WithMany()
            .HasForeignKey(i => i.ProductVariantId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Payment>()
            .Property(p => p.Amount).HasPrecision(18, 2);
        builder.Entity<Payment>()
            .HasIndex(p => p.OrderId).IsUnique();
        builder.Entity<Payment>()
            .HasOne(p => p.Order).WithOne(o => o.Payment)
            .HasForeignKey<Payment>(p => p.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Review>()
            .HasIndex(r => new { r.ProductId, r.UserId }).IsUnique();
        builder.Entity<Review>()
            .HasOne(r => r.Product).WithMany(p => p.Reviews)
            .HasForeignKey(r => r.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<Review>()
            .HasOne(r => r.User).WithMany(u => u.Reviews)
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
