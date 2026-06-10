using InventoryManagementSystem.Models;

namespace InventoryManagementSystem.Services;

public interface IInventoryTransactionService
{
    Task RecordTransactionAsync(
        InventoryTransaction transaction,
        string userName,
        CancellationToken cancellationToken = default);
}
