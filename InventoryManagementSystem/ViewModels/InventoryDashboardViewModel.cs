using InventoryManagementSystem.Models;

namespace InventoryManagementSystem.ViewModels;

public class InventoryDashboardViewModel
{
    public int TotalProducts { get; set; }
    public int TotalWarehouses { get; set; }
    public decimal TotalOnHand { get; set; }
    public decimal TotalStockValue { get; set; }
    public int LowStockItems { get; set; }
    public IReadOnlyList<InventoryStockLevel> LowStockLevels { get; set; } = Array.Empty<InventoryStockLevel>();
    public IReadOnlyList<InventoryTransaction> RecentTransactions { get; set; } = Array.Empty<InventoryTransaction>();
    public IReadOnlyList<InventoryActivityLog> RecentActivities { get; set; } = Array.Empty<InventoryActivityLog>();
}
