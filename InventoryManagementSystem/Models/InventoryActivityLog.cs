using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models;

public class InventoryActivityLog
{
    public int InventoryActivityLogId { get; set; }

    [Required]
    [StringLength(60)]
    [Display(Name = "Activity Type")]
    public string ActivityType { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "User")]
    public string? UserName { get; set; }

    [StringLength(60)]
    [Display(Name = "Entity")]
    public string? EntityName { get; set; }

    [Display(Name = "Entity ID")]
    public int? EntityId { get; set; }

    [Display(Name = "Created At")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
