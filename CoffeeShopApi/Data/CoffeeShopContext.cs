using Microsoft.EntityFrameworkCore;
using CoffeeShopApi.Models;

namespace CoffeeShopApi.Data
{
    public class CoffeeShopContext : DbContext
    {
        public CoffeeShopContext(DbContextOptions<CoffeeShopContext> options) : base(options) { }

        public DbSet<Product> Products { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<OrderItem>()
                .HasOne(oi => oi.Order)
                .WithMany(o => o.OrderItems)
                .HasForeignKey(oi => oi.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Product>().HasData(
                new Product { Id = 1, Name = "Еспресо", Price = 45.00m, Description = "Класичний міцний еспресо" },
                new Product { Id = 2, Name = "Капучино", Price = 65.00m, Description = "Еспресо з гарячим молоком та густою пінкою" },
                new Product { Id = 3, Name = "Лате", Price = 75.00m, Description = "Ніжний кавовий напій з великою кількістю молока" }
            );
        }
    }
}