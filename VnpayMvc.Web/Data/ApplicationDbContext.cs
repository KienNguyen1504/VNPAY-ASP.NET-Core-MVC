using Microsoft.EntityFrameworkCore;
using VnPayMvc.Web.Models;

namespace VnPayMvc.Web.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Product> Products => Set<Product>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<Payment> Payments => Set<Payment>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Product>(e =>
            {
                e.ToTable("Products");
                e.Property(p => p.Name).IsRequired().HasMaxLength(200);
                e.Property(p => p.Description).HasMaxLength(500);
                e.Property(p => p.Price).HasColumnType("decimal(18,2)");
                e.Property(p => p.ImageUrl).HasMaxLength(255);
            });

            modelBuilder.Entity<Order>(e =>
            {
                e.ToTable("Orders");
                e.Property(o => o.OrderCode).IsRequired().HasMaxLength(32);
                e.HasIndex(o => o.OrderCode).IsUnique();
                e.Property(o => o.TotalAmount).HasColumnType("decimal(18,2)");
                e.HasOne(o => o.Product)
                    .WithMany()
                    .HasForeignKey(o => o.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Payment>(e =>
            {
                e.ToTable("Payments");
                e.Property(p => p.TxnRef).IsRequired().HasMaxLength(64);
                e.HasIndex(p => p.TxnRef).IsUnique();
                e.Property(p => p.Amount).HasColumnType("decimal(18,2)");
                e.Property(p => p.BankCode).HasMaxLength(20);
                e.Property(p => p.TransactionNo).HasMaxLength(30);
                e.Property(p => p.ResponseCode).HasMaxLength(5);
                e.Property(p => p.TransactionStatus).HasMaxLength(5);
                e.HasOne(p => p.Order)
                    .WithMany(o => o.Payments)
                    .HasForeignKey(p => p.OrderId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
