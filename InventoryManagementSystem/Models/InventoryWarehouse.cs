using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryManagementSystem.Models;

public class InventoryWarehouse
{
    public int InventoryWarehouseId { get; set; }

    [Required]
    [StringLength(20)]
    [Display(Name = "Warehouse Code")]
    public string WarehouseCode { get; set; } = string.Empty;

    [Required]
    [StringLength(120)]
    [Display(Name = "Warehouse Name")]
    public string WarehouseName { get; set; } = string.Empty;

    [StringLength(150)]
    public string? Location { get; set; }

    [StringLength(60)]
    [Display(Name = "D365 Warehouse ID")]
    public string? D365WarehouseId { get; set; }

    [StringLength(30)]
    [Display(Name = "Sync Status")]
    public string SyncStatus { get; set; } = "Pending";

    [Display(Name = "Last Synced")]
    public DateTime? LastSyncedAt { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public ICollection<InventoryStockLevel> StockLevels { get; set; } = new List<InventoryStockLevel>();
    public ICollection<InventoryTransaction> InventoryTransactions { get; set; } = new List<InventoryTransaction>();

    [NotMapped]
    public string DisplayName => $"{WarehouseCode} - {WarehouseName}";
}
