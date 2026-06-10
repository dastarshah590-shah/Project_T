using InventoryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace InventoryManagementSystem.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

        await context.Database.EnsureCreatedAsync();

        if (!await context.InventoryProducts.AnyAsync())
        {
            await context.InventoryProducts.AddRangeAsync(
                new InventoryProduct
                {
                    ProductNumber = "FG-100",
                    ProductName = "Precision Valve Assembly",
                    Category = "Finished Goods",
                    Unit = "pcs",
                    ReorderPoint = 25,
                    StandardCost = 1850,
                    D365ItemNumber = "D365-FG-100",
                    SyncStatus = "Synced",
                    LastSyncedAt = DateTime.UtcNow.AddDays(-1)
                },
                new InventoryProduct
                {
                    ProductNumber = "RM-220",
                    ProductName = "Stainless Steel Housing",
                    Category = "Raw Material",
                    Unit = "pcs",
                    ReorderPoint = 60,
                    StandardCost = 725,
                    D365ItemNumber = "D365-RM-220",
                    SyncStatus = "Pending"
                },
                new InventoryProduct
                {
                    ProductNumber = "SP-310",
                    ProductName = "Seal Kit",
                    Category = "Spare Parts",
                    Unit = "set",
                    ReorderPoint = 40,
                    StandardCost = 320,
                    D365ItemNumber = "D365-SP-310",
                    SyncStatus = "Pending"
                });

            await context.SaveChangesAsync();
        }

        if (!await context.InventoryWarehouses.AnyAsync())
        {
            await context.InventoryWarehouses.AddRangeAsync(
                new InventoryWarehouse
                {
                    WarehouseCode = "KHI-MAIN",
                    WarehouseName = "Karachi Main Warehouse",
                    Location = "Karachi",
                    D365WarehouseId = "D365-WH-KHI",
                    SyncStatus = "Synced",
                    LastSyncedAt = DateTime.UtcNow.AddDays(-1)
                },
                new InventoryWarehouse
                {
                    WarehouseCode = "LHR-DC",
                    WarehouseName = "Lahore Distribution Center",
                    Location = "Lahore",
                    D365WarehouseId = "D365-WH-LHR",
                    SyncStatus = "Pending"
                });

            await context.SaveChangesAsync();
        }

        if (!await context.InventoryStockLevels.AnyAsync())
        {
            var fg100Id = await GetProductIdAsync(context, "FG-100");
            var rm220Id = await GetProductIdAsync(context, "RM-220");
            var sp310Id = await GetProductIdAsync(context, "SP-310");
            var khiMainId = await GetWarehouseIdAsync(context, "KHI-MAIN");
            var lhrDcId = await GetWarehouseIdAsync(context, "LHR-DC");

            await context.InventoryStockLevels.AddRangeAsync(
                new InventoryStockLevel
                {
                    InventoryProductId = fg100Id,
                    InventoryWarehouseId = khiMainId,
                    QuantityOnHand = 44,
                    QuantityReserved = 6,
                    LastCountedAt = DateTime.UtcNow.AddDays(-2)
                },
                new InventoryStockLevel
                {
                    InventoryProductId = rm220Id,
                    InventoryWarehouseId = khiMainId,
                    QuantityOnHand = 38,
                    QuantityReserved = 4,
                    LastCountedAt = DateTime.UtcNow.AddDays(-3)
                },
                new InventoryStockLevel
                {
                    InventoryProductId = sp310Id,
                    InventoryWarehouseId = lhrDcId,
                    QuantityOnHand = 72,
                    QuantityReserved = 10,
                    LastCountedAt = DateTime.UtcNow.AddDays(-1)
                });

            await context.InventoryTransactions.AddRangeAsync(
                new InventoryTransaction
                {
                    InventoryProductId = fg100Id,
                    InventoryWarehouseId = khiMainId,
                    TransactionType = InventoryTransactionTypes.Receipt,
                    TransactionDate = DateTime.Today.AddDays(-5),
                    Quantity = 50,
                    ReferenceNumber = "PO-10045",
                    Source = "D365 F&O",
                    SyncStatus = "Synced",
                    D365Voucher = "INV-000714",
                    CreatedBy = "System",
                    CreatedAt = DateTime.UtcNow.AddDays(-5)
                },
                new InventoryTransaction
                {
                    InventoryProductId = rm220Id,
                    InventoryWarehouseId = khiMainId,
                    TransactionType = InventoryTransactionTypes.Issue,
                    TransactionDate = DateTime.Today.AddDays(-2),
                    Quantity = 12,
                    ReferenceNumber = "MO-20418",
                    Source = "Manual",
                    SyncStatus = "Pending",
                    CreatedBy = "System",
                    CreatedAt = DateTime.UtcNow.AddDays(-2)
                });

            await context.InventoryActivityLogs.AddAsync(new InventoryActivityLog
            {
                ActivityType = "Seed Data",
                Description = "Standalone inventory project sample data was initialized.",
                EntityName = "Inventory",
                UserName = "System",
                CreatedAt = DateTime.UtcNow
            });

            await context.SaveChangesAsync();
        }
    }

    private static async Task<int> GetProductIdAsync(ApplicationDbContext context, string productNumber)
    {
        return await context.InventoryProducts
            .Where(product => product.ProductNumber == productNumber)
            .Select(product => product.InventoryProductId)
            .SingleAsync();
    }

    private static async Task<int> GetWarehouseIdAsync(ApplicationDbContext context, string warehouseCode)
    {
        return await context.InventoryWarehouses
            .Where(warehouse => warehouse.WarehouseCode == warehouseCode)
            .Select(warehouse => warehouse.InventoryWarehouseId)
            .SingleAsync();
    }
}
