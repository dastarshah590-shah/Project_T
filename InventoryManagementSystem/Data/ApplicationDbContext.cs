using InventoryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<InventoryProduct> InventoryProducts => Set<InventoryProduct>();
    public DbSet<InventoryWarehouse> InventoryWarehouses => Set<InventoryWarehouse>();
    public DbSet<InventoryStockLevel> InventoryStockLevels => Set<InventoryStockLevel>();
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();
    public DbSet<InventoryActivityLog> InventoryActivityLogs => Set<InventoryActivityLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<InventoryProduct>()
            .HasIndex(product => product.ProductNumber)
            .IsUnique();

        modelBuilder.Entity<InventoryWarehouse>()
            .HasIndex(warehouse => warehouse.WarehouseCode)
            .IsUnique();

        modelBuilder.Entity<InventoryStockLevel>()
            .HasIndex(stock => new { stock.InventoryProductId, stock.InventoryWarehouseId })
            .IsUnique();

        modelBuilder.Entity<InventoryStockLevel>()
            .HasOne(stock => stock.Product)
            .WithMany(product => product.StockLevels)
            .HasForeignKey(stock => stock.InventoryProductId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<InventoryStockLevel>()
            .HasOne(stock => stock.Warehouse)
            .WithMany(warehouse => warehouse.StockLevels)
            .HasForeignKey(stock => stock.InventoryWarehouseId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<InventoryTransaction>()
            .HasOne(transaction => transaction.Product)
            .WithMany(product => product.InventoryTransactions)
            .HasForeignKey(transaction => transaction.InventoryProductId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<InventoryTransaction>()
            .HasOne(transaction => transaction.Warehouse)
            .WithMany(warehouse => warehouse.InventoryTransactions)
            .HasForeignKey(transaction => transaction.InventoryWarehouseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
