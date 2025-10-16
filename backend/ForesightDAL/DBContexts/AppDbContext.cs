using ForesightDomain.Models;
using Microsoft.EntityFrameworkCore;

namespace ForesightDAL.DBContexts
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Store> Stores { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<Recommendation> RecommendationInteractions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Store Configuration
            modelBuilder.Entity<Store>(entity =>
            {
                entity.HasKey(s => s.Id);
                entity.HasIndex(s => s.ShopifyDomain).IsUnique();

                // Store -> Customers
                entity.HasMany(s => s.Customers)
                      .WithOne(c => c.Store)
                      .HasForeignKey("StoreId")
                      .OnDelete(DeleteBehavior.Cascade);

                // Store -> Products
                entity.HasMany(s => s.Products)
                      .WithOne(p => p.Store)
                      .HasForeignKey("StoreId")
                      .OnDelete(DeleteBehavior.Cascade);

                // Store -> Orders - Changed to NoAction
                entity.HasMany(s => s.Orders)
                      .WithOne(o => o.Store)
                      .HasForeignKey("StoreId")
                      .OnDelete(DeleteBehavior.NoAction);

                // Store -> Recommendations
                entity.HasMany(s => s.RecommendationInteractions)
                      .WithOne(r => r.Store)
                      .HasForeignKey("StoreId")
                      .OnDelete(DeleteBehavior.NoAction);
            });

            // Customer Configuration
            modelBuilder.Entity<Customer>(entity =>
            {
                entity.HasKey(c => c.Id);

                // Customer -> Orders - Changed to NoAction
                entity.HasMany(c => c.Orders)
                      .WithOne(o => o.Customer)
                      .HasForeignKey("CustomerId")
                      .OnDelete(DeleteBehavior.NoAction);
            });

            // Order Configuration
            modelBuilder.Entity<Order>(entity =>
            {
                entity.HasKey(o => o.Id);
                entity.Property(o => o.PurchaseDate).IsRequired();

                // Order -> OrderItems
                entity.HasMany(o => o.Items)
                      .WithOne(i => i.Order)
                      .HasForeignKey("OrderId")
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // OrderItem Configuration
            modelBuilder.Entity<OrderItem>(entity =>
            {
                entity.HasKey(i => i.Id);

                // OrderItem -> Product
                entity.HasOne(i => i.Product)
                      .WithMany()
                      .HasForeignKey("ProductId")
                      .OnDelete(DeleteBehavior.NoAction);

                entity.Property(i => i.Quantity).IsRequired();
            });

            // Product Configuration
            modelBuilder.Entity<Product>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.Property(p => p.Name).IsRequired();
            });

            // Recommendation Configuration
            modelBuilder.Entity<Recommendation>(entity =>
            {
                entity.HasKey(r => r.Id);

                // Recommendation -> Customer
                entity.HasOne(r => r.Customer)
                      .WithMany()
                      .HasForeignKey("CustomerId")
                      .OnDelete(DeleteBehavior.NoAction);

                // Recommendation -> InteractedProduct
                entity.HasOne(r => r.InteractedProduct)
                      .WithMany()
                      .HasForeignKey("InteractedProductId")
                      .OnDelete(DeleteBehavior.NoAction);

                // Many-to-many: Recommendation -> Products
                entity.HasMany(r => r.RecommendedProducts)
                      .WithMany()
                      .UsingEntity(j => j.ToTable("ProductRecommendations"));

                entity.Property(r => r.ImpressionCount).IsRequired();
                entity.Property(r => r.LastImpressionDate).IsRequired();
                entity.Property(r => r.InteractionStatus).IsRequired();
                entity.Property(r => r.RecommendationLocation).IsRequired();
            });

            base.OnModelCreating(modelBuilder);
        }
    }
}