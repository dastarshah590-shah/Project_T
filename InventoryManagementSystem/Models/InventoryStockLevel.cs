using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryManagementSystem.Models;

public class InventoryStockLevel
{
    public int InventoryStockLevelId { get; set; }

    [Required]
    [Display(Name = "Product")]
    public int InventoryProductId { get; set; }

    [Required]
    [Display(Name = "Warehouse")]
    public int InventoryWarehouseId { get; set; }

    [Range(0, 999999999)]
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Quantity On Hand")]
    public decimal QuantityOnHand { get; set; }

    [Range(0, 999999999)]
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Quantity Reserved")]
    public decimal QuantityReserved { get; set; }

    [Display(Name = "Last Counted")]
    public DateTime? LastCountedAt { get; set; }

    public InventoryProduct? Product { get; set; }
    public InventoryWarehouse? Warehouse { get; set; }

    [NotMapped]
    public decimal AvailableQuantity => QuantityOnHand - QuantityReserved;

    [NotMapped]
    public bool IsBelowReorderPoint => Product is not null && QuantityOnHand <= Product.ReorderPoint;
}
