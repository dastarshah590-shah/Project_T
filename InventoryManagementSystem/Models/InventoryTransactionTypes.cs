namespace InventoryManagementSystem.Models;

public static class InventoryTransactionTypes
{
    public const string Receipt = "Receipt";
    public const string Issue = "Issue";
    public const string AdjustmentIn = "Adjustment In";
    public const string AdjustmentOut = "Adjustment Out";
    public const string TransferIn = "Transfer In";
    public const string TransferOut = "Transfer Out";

    public static readonly IReadOnlyList<string> All =
    [
        Receipt,
        Issue,
        AdjustmentIn,
        AdjustmentOut,
        TransferIn,
        TransferOut
    ];

    public static bool IsSupported(string transactionType)
    {
        return All.Contains(transactionType, StringComparer.OrdinalIgnoreCase);
    }

    public static decimal GetSignedQuantity(string transactionType, decimal quantity)
    {
        if (string.Equals(transactionType, Receipt, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(transactionType, AdjustmentIn, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(transactionType, TransferIn, StringComparison.OrdinalIgnoreCase))
        {
            return quantity;
        }

        if (string.Equals(transactionType, Issue, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(transactionType, AdjustmentOut, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(transactionType, TransferOut, StringComparison.OrdinalIgnoreCase))
        {
            return -quantity;
        }

        throw new InvalidOperationException("Unsupported inventory transaction type.");
    }
}
