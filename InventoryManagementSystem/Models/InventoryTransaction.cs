using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryManagementSystem.Models;

public class InventoryTransaction
{
    public int InventoryTransactionId { get; set; }

    [Required]
    [Display(Name = "Product")]
    public int InventoryProductId { get; set; }

    [Required]
    [Display(Name = "Warehouse")]
    public int InventoryWarehouseId { get; set; }

    [Required]
    [StringLength(30)]
    [Display(Name = "Transaction Type")]
    public string TransactionType { get; set; } = InventoryTransactionTypes.Receipt;

    [DataType(DataType.Date)]
    [Display(Name = "Transaction Date")]
    public DateTime TransactionDate { get; set; } = DateTime.Today;

    [Range(0.01, 999999999)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Quantity { get; set; }

    [StringLength(80)]
    [Display(Name = "Reference Number")]
    public string? ReferenceNumber { get; set; }

    [StringLength(30)]
    public string Source { get; set; } = "Manual";

    [StringLength(30)]
    [Display(Name = "Sync Status")]
    public string SyncStatus { get; set; } = "Pending";

    [StringLength(80)]
    [Display(Name = "D365 Voucher")]
    public string? D365Voucher { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    [StringLength(100)]
    [Display(Name = "Created By")]
    public string? CreatedBy { get; set; }

    [Display(Name = "Created At")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public InventoryProduct? Product { get; set; }
    public InventoryWarehouse? Warehouse { get; set; }
}
