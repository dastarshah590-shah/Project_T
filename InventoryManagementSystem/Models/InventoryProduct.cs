using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryManagementSystem.Models;

public class InventoryProduct
{
    public int InventoryProductId { get; set; }

    [Required]
    [StringLength(40)]
    [Display(Name = "Product Number")]
    public string ProductNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    [Display(Name = "Product Name")]
    public string ProductName { get; set; } = string.Empty;

    [StringLength(80)]
    public string? Category { get; set; }

    [Required]
    [StringLength(20)]
    public string Unit { get; set; } = "pcs";

    [Range(0, 999999999)]
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Reorder Point")]
    public decimal ReorderPoint { get; set; }

    [Range(0, 999999999)]
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Standard Cost")]
    public decimal StandardCost { get; set; }

    [StringLength(60)]
    [Display(Name = "D365 Item Number")]
    public string? D365ItemNumber { get; set; }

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
    public string DisplayName => $"{ProductNumber} - {ProductName}";
}
