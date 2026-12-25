
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RestaurantHub.Domain.Entities;
using RestaurantHub.Infrastructure.Identity;

namespace RestaurantHub.Infrastructure.Persistence;

public class RestaurantDbContext
    : IdentityDbContext<ApplicationUser>
{
    public RestaurantDbContext(
        DbContextOptions<RestaurantDbContext> options)
        : base(options)
    {
    }

    public DbSet<Restaurant> Restaurants => Set<Restaurant>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<RestaurantChef> RestaurantChefs => Set<RestaurantChef>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Restaurant -> Manager
        builder.Entity<Restaurant>()
            .HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(restaurant => restaurant.ManagerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<RestaurantChef>(entity =>
        {
            // Composite primary key
            entity.HasKey(rc => new { rc.RestaurantId, rc.ChefId });

            // Restaurant relationship
            entity.HasOne(rc => rc.Restaurant)
                .WithMany(r => r.Chefs)
                .HasForeignKey(rc => rc.RestaurantId)
                .OnDelete(DeleteBehavior.Cascade);

            // Chef relationship with ASP.NET Identity
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(rc => rc.ChefId)
                .OnDelete(DeleteBehavior.Restrict);

            // Helps retrieve all restaurants assigned to a chef
            entity.HasIndex(rc => rc.ChefId);
        });

        // Restaurant GST configuration
        builder.Entity<Restaurant>()
            .Property(r => r.GstRate)
            .HasPrecision(5, 2);

        // Order -> Invoice (one invoice per order)
        builder.Entity<Invoice>(entity =>
        {
            entity.HasKey(i => i.Id);

            entity.HasIndex(i => i.OrderId)
                .IsUnique();

            entity.Property(i => i.InvoiceNumber)
                .HasMaxLength(50)
                .IsRequired();

            entity.HasIndex(i => i.InvoiceNumber)
                .IsUnique();

            entity.Property(i => i.CustomerName)
                .HasMaxLength(200);

            entity.Property(i => i.RestaurantName)
                .HasMaxLength(200);

            entity.Property(i => i.RestaurantAddress)
                .HasMaxLength(500);

            entity.Property(i => i.Gstin)
                .HasMaxLength(15);

            entity.Property(i => i.Subtotal)
                .HasPrecision(18, 2);

            entity.Property(i => i.GstRate)
                .HasPrecision(5, 2);

            entity.Property(i => i.TaxAmount)
                .HasPrecision(18, 2);

            entity.Property(i => i.TotalAmount)
                .HasPrecision(18, 2);

            entity.HasOne(i => i.Order)
                .WithOne()
                .HasForeignKey<Invoice>(i => i.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Invoice -> InvoiceItems
        builder.Entity<InvoiceItem>(entity =>
        {
            entity.Property(i => i.ItemName)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(i => i.UnitPrice)
                .HasPrecision(18, 2);

            entity.Property(i => i.LineTotal)
                .HasPrecision(18, 2);

            entity.HasOne(i => i.Invoice)
                .WithMany(i => i.Items)
                .HasForeignKey(i => i.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Restaurant -> MenuItems
        builder.Entity<MenuItem>()
            .HasOne(menuItem => menuItem.Restaurant)
            .WithMany(restaurant => restaurant.MenuItems)
            .HasForeignKey(menuItem => menuItem.RestaurantId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<MenuItem>()
            .Property(menuItem => menuItem.Price)
            .HasPrecision(18, 2);

        // Restaurant -> Orders
        builder.Entity<Order>()
            .HasOne(order => order.Restaurant)
            .WithMany(restaurant => restaurant.Orders)
            .HasForeignKey(order => order.RestaurantId)
            .OnDelete(DeleteBehavior.Restrict);

        // Order -> Customer
        builder.Entity<Order>()
            .HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(order => order.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Order -> OrderItems
        builder.Entity<OrderItem>()
            .HasOne(item => item.Order)
            .WithMany(order => order.Items)
            .HasForeignKey(item => item.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // OrderItem -> MenuItem
        builder.Entity<OrderItem>()
            .HasOne(item => item.MenuItem)
            .WithMany()
            .HasForeignKey(item => item.MenuItemId)
            .OnDelete(DeleteBehavior.SetNull);

        // Decimal precision
        builder.Entity<Order>()
            .Property(order => order.TotalAmount)
            .HasPrecision(18, 2);

        builder.Entity<OrderItem>()
            .Property(item => item.UnitPrice)
            .HasPrecision(18, 2);

        builder.Entity<OrderItem>()
            .Property(item => item.LineTotal)
            .HasPrecision(18, 2);

        // Indexes
        builder.Entity<Order>()
            .HasIndex(order => new
            {
                order.CustomerId,
                order.CreatedAtUtc
            });

        builder.Entity<Order>()
            .HasIndex(order => new
            {
                order.RestaurantId,
                order.Status
            });
    }
}
