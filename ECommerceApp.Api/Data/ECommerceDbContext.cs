using ECommerceApp.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceApp.Api.Data;

public class ECommerceDbContext : DbContext
{
    public ECommerceDbContext(DbContextOptions<ECommerceDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Inventory> Inventories => Set<Inventory>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users", table =>
            {
                table.HasCheckConstraint(
                    "CK_Users_Role",
                    "[Role] IN ('Customer', 'Admin')");
            });

            entity.HasKey(u => u.UserId);

            entity.Property(u => u.Email)
                .IsRequired()
                .HasMaxLength(255);

            entity.Property(u => u.NormalizedEmail)
                .IsRequired()
                .HasMaxLength(255);

            entity.HasIndex(u => u.NormalizedEmail)
                .IsUnique();

            entity.Property(u => u.PasswordHash)
                .IsRequired()
                .HasMaxLength(500);

            entity.Property(u => u.Role)
                .IsRequired()
                .HasMaxLength(20)
                .HasDefaultValue("Customer");

            entity.Property(u => u.IsActive)
                .IsRequired()
                .HasDefaultValue(true);

            entity.Property(u => u.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasIndex(u => u.CustomerId)
                .IsUnique();

            entity.HasOne(u => u.Customer)
                .WithOne()
                .HasForeignKey<User>(u => u.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("Customers");
            entity.HasKey(c => c.CustomerId);
            entity.Property(c => c.Name).IsRequired().HasMaxLength(100);
            entity.Property(c => c.Email).IsRequired().HasMaxLength(255);
            entity.HasIndex(c => c.Email).IsUnique();
            entity.Property(c => c.Phone).HasMaxLength(20);
            entity.Property(c => c.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("SYSUTCDATETIME()");
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories");
            entity.HasKey(c => c.CategoryId);
            entity.Property(c => c.CategoryName).IsRequired().HasMaxLength(100);
            entity.HasIndex(c => c.CategoryName).IsUnique();
            entity.Property(c => c.Description).HasMaxLength(500);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products", t =>
            {
                t.HasCheckConstraint("CK_Products_Price", "[Price] > 0");
                t.HasCheckConstraint("CK_Products_StockQuantity", "[StockQuantity] >= 0");
            });

            entity.HasKey(p => p.ProductId);
            entity.Property(p => p.ProductName).IsRequired().HasMaxLength(150);
            entity.Property(p => p.Description)
                .IsRequired()
                .HasMaxLength(1000)
                .HasDefaultValue(string.Empty);
            entity.Property(p => p.Price).IsRequired().HasPrecision(18, 2);
            entity.Property(p => p.StockQuantity).IsRequired();
            entity.Property(p => p.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<Inventory>(entity =>
        {
            entity.ToTable("Inventories", table =>
            {
                table.HasCheckConstraint(
                    "CK_Inventories_AvailableStock",
                    "[AvailableStock] >= 0");

                table.HasCheckConstraint(
                    "CK_Inventories_ReorderLevel",
                    "[ReorderLevel] >= 0");
            });

            entity.HasKey(i => i.ProductId);

            entity.Property(i => i.AvailableStock)
                .IsRequired();

            entity.Property(i => i.ReorderLevel)
                .IsRequired()
                .HasDefaultValue(5);

            entity.Property(i => i.LastUpdatedAt)
                .IsRequired()
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasOne(i => i.Product)
                .WithOne(p => p.Inventory)
                .HasForeignKey<Inventory>(i => i.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<Cart>(entity =>
        {
            entity.ToTable("Carts");
            entity.HasKey(c => c.CartId);

            entity.Property(c => c.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.Property(c => c.UpdatedAt)
                .IsRequired()
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasIndex(c => c.UserId).IsUnique();

            entity.HasOne(c => c.User)
                .WithOne(u => u.Cart)
                .HasForeignKey<Cart>(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CartItem>(entity =>
        {
            entity.ToTable("CartItems", t =>
            {
                t.HasCheckConstraint(
                    "CK_CartItems_Quantity",
                    "[Quantity] > 0");
            });

            entity.HasKey(ci => ci.CartItemId);

            entity.Property(ci => ci.Quantity).IsRequired();

            entity.Property(ci => ci.AddedAt)
                .IsRequired()
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasIndex(ci => new { ci.CartId, ci.ProductId })
                .IsUnique();

            entity.HasIndex(ci => ci.ProductId);

            entity.HasOne(ci => ci.Cart)
                .WithMany(c => c.Items)
                .HasForeignKey(ci => ci.CartId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(ci => ci.Product)
                .WithMany(p => p.CartItems)
                .HasForeignKey(ci => ci.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("Orders", t =>
            {
                t.HasCheckConstraint(
                    "CK_Orders_OrderStatus",
                    "[OrderStatus] IN ('Pending', 'Paid', 'Shipped', 'Delivered', 'Cancelled')");
                t.HasCheckConstraint("CK_Orders_TotalAmount", "[TotalAmount] >= 0");
            });

            entity.HasKey(o => o.OrderId);
            entity.Property(o => o.OrderDate)
                .IsRequired()
                .HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(o => o.OrderStatus)
                .IsRequired()
                .HasMaxLength(30)
                .HasDefaultValue("Pending");
            entity.Property(o => o.TotalAmount).IsRequired().HasPrecision(18, 2);

            entity.HasOne(o => o.Customer)
                .WithMany(c => c.Orders)
                .HasForeignKey(o => o.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("OrderItems", t =>
            {
                t.HasCheckConstraint("CK_OrderItems_Quantity", "[Quantity] > 0");
                t.HasCheckConstraint("CK_OrderItems_UnitPrice", "[UnitPrice] > 0");
            });

            entity.HasKey(oi => oi.OrderItemId);
            entity.Property(oi => oi.Quantity).IsRequired();
            entity.Property(oi => oi.UnitPrice).IsRequired().HasPrecision(18, 2);
            entity.HasIndex(oi => new { oi.OrderId, oi.ProductId }).IsUnique();

            entity.HasOne(oi => oi.Order)
                .WithMany(o => o.OrderItems)
                .HasForeignKey(oi => oi.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(oi => oi.Product)
                .WithMany(p => p.OrderItems)
                .HasForeignKey(oi => oi.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("Payments", t =>
            {
                t.HasCheckConstraint("CK_Payments_Amount", "[Amount] > 0");
                t.HasCheckConstraint("CK_Payments_PaymentMethod", "[PaymentMethod] IN ('CashOnDelivery', 'SimulatedOnline')");
                t.HasCheckConstraint("CK_Payments_PaymentStatus", "[PaymentStatus] IN ('Pending', 'Successful', 'Failed', 'Refunded')");
            });
            entity.HasKey(p => p.PaymentId);
            entity.Property(p => p.PaymentMethod).IsRequired().HasMaxLength(30);
            entity.Property(p => p.Amount).IsRequired().HasPrecision(18, 2);
            entity.Property(p => p.PaymentStatus).IsRequired().HasMaxLength(20).HasDefaultValue("Pending");
            entity.Property(p => p.TransactionReference).HasMaxLength(100);
            entity.Property(p => p.CreatedAt).IsRequired().HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(p => p.OrderId).IsUnique();
            entity.HasOne(p => p.Order).WithOne(o => o.Payment).HasForeignKey<Payment>(p => p.OrderId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
