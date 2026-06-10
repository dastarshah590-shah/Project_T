using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Services;

public class InventoryTransactionService : IInventoryTransactionService
{
    private readonly ApplicationDbContext _context;

    public InventoryTransactionService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task RecordTransactionAsync(
        InventoryTransaction transaction,
        string userName,
        CancellationToken cancellationToken = default)
    {
        if (transaction.Quantity <= 0)
        {
            throw new InvalidOperationException("Quantity must be greater than zero.");
        }

        if (!InventoryTransactionTypes.IsSupported(transaction.TransactionType))
        {
            throw new InvalidOperationException("Choose a supported transaction type.");
        }

        var product = await _context.InventoryProducts
            .FirstOrDefaultAsync(item =>
                item.InventoryProductId == transaction.InventoryProductId &&
                item.IsActive,
                cancellationToken);

        if (product is null)
        {
            throw new InvalidOperationException("Choose an active product.");
        }

        var warehouse = await _context.InventoryWarehouses
            .FirstOrDefaultAsync(item =>
                item.InventoryWarehouseId == transaction.InventoryWarehouseId &&
                item.IsActive,
                cancellationToken);

        if (warehouse is null)
        {
            throw new InvalidOperationException("Choose an active warehouse.");
        }

        var stockLevel = await _context.InventoryStockLevels
            .FirstOrDefaultAsync(item =>
                item.InventoryProductId == transaction.InventoryProductId &&
                item.InventoryWarehouseId == transaction.InventoryWarehouseId,
                cancellationToken);

        if (stockLevel is null)
        {
            stockLevel = new InventoryStockLevel
            {
                InventoryProductId = transaction.InventoryProductId,
                InventoryWarehouseId = transaction.InventoryWarehouseId
            };
            _context.InventoryStockLevels.Add(stockLevel);
        }

        var signedQuantity = InventoryTransactionTypes.GetSignedQuantity(
            transaction.TransactionType,
            transaction.Quantity);

        if (stockLevel.QuantityOnHand + signedQuantity < 0)
        {
            throw new InvalidOperationException("This transaction would make stock negative.");
        }

        stockLevel.QuantityOnHand += signedQuantity;
        stockLevel.LastCountedAt = DateTime.UtcNow;

        transaction.Source = string.IsNullOrWhiteSpace(transaction.Source) ? "Manual" : transaction.Source.Trim();
        transaction.SyncStatus = string.IsNullOrWhiteSpace(transaction.SyncStatus) ? "Pending" : transaction.SyncStatus.Trim();
        transaction.CreatedBy = string.IsNullOrWhiteSpace(userName) ? "System" : userName.Trim();
        transaction.CreatedAt = DateTime.UtcNow;

        _context.InventoryTransactions.Add(transaction);
        _context.InventoryActivityLogs.Add(new InventoryActivityLog
        {
            ActivityType = "Transaction Recorded",
            Description = $"{transaction.TransactionType} of {transaction.Quantity:N2} {product.Unit} for {product.ProductNumber} at {warehouse.WarehouseCode}.",
            EntityName = nameof(InventoryTransaction),
            UserName = transaction.CreatedBy,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);
    }
}
