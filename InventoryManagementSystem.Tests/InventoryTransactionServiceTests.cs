using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;
using InventoryManagementSystem.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace InventoryManagementSystem.Tests;

public class InventoryTransactionServiceTests
{
    [Fact]
    public async Task Receipt_Creates_Stock_Level_And_Transaction()
    {
        await using var context = CreateContext();
        var (product, warehouse) = await SeedProductAndWarehouseAsync(context);
        var service = new InventoryTransactionService(context);

        await service.RecordTransactionAsync(new InventoryTransaction
        {
            InventoryProductId = product.InventoryProductId,
            InventoryWarehouseId = warehouse.InventoryWarehouseId,
            TransactionType = InventoryTransactionTypes.Receipt,
            Quantity = 15,
            TransactionDate = DateTime.Today
        }, "admin");

        var stock = await context.InventoryStockLevels.SingleAsync();

        Assert.Equal(15, stock.QuantityOnHand);
        Assert.Single(context.InventoryTransactions);
        Assert.Single(context.InventoryActivityLogs);
    }

    [Fact]
    public async Task Issue_Reduces_Existing_Stock()
    {
        await using var context = CreateContext();
        var (product, warehouse) = await SeedProductAndWarehouseAsync(context);
        context.InventoryStockLevels.Add(new InventoryStockLevel
        {
            InventoryProductId = product.InventoryProductId,
            InventoryWarehouseId = warehouse.InventoryWarehouseId,
            QuantityOnHand = 20
        });
        await context.SaveChangesAsync();
        var service = new InventoryTransactionService(context);

        await service.RecordTransactionAsync(new InventoryTransaction
        {
            InventoryProductId = product.InventoryProductId,
            InventoryWarehouseId = warehouse.InventoryWarehouseId,
            TransactionType = InventoryTransactionTypes.Issue,
            Quantity = 7.5m,
            TransactionDate = DateTime.Today
        }, "admin");

        var stock = await context.InventoryStockLevels.SingleAsync();

        Assert.Equal(12.5m, stock.QuantityOnHand);
    }

    [Fact]
    public async Task Outbound_Transaction_Cannot_Make_Stock_Negative()
    {
        await using var context = CreateContext();
        var (product, warehouse) = await SeedProductAndWarehouseAsync(context);
        context.InventoryStockLevels.Add(new InventoryStockLevel
        {
            InventoryProductId = product.InventoryProductId,
            InventoryWarehouseId = warehouse.InventoryWarehouseId,
            QuantityOnHand = 5
        });
        await context.SaveChangesAsync();
        var service = new InventoryTransactionService(context);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RecordTransactionAsync(new InventoryTransaction
            {
                InventoryProductId = product.InventoryProductId,
                InventoryWarehouseId = warehouse.InventoryWarehouseId,
                TransactionType = InventoryTransactionTypes.TransferOut,
                Quantity = 8,
                TransactionDate = DateTime.Today
            }, "admin"));

        var stock = await context.InventoryStockLevels.SingleAsync();

        Assert.Equal(5, stock.QuantityOnHand);
        Assert.Empty(context.InventoryTransactions);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    private static async Task<(InventoryProduct Product, InventoryWarehouse Warehouse)> SeedProductAndWarehouseAsync(
        ApplicationDbContext context)
    {
        var product = new InventoryProduct
        {
            ProductNumber = "FG-900",
            ProductName = "Test Assembly",
            Unit = "pcs",
            ReorderPoint = 2,
            StandardCost = 100
        };
        var warehouse = new InventoryWarehouse
        {
            WarehouseCode = "QA",
            WarehouseName = "Quality Warehouse"
        };

        context.InventoryProducts.Add(product);
        context.InventoryWarehouses.Add(warehouse);
        await context.SaveChangesAsync();

        return (product, warehouse);
    }
}
