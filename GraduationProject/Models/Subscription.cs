using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GraduationProject.Models;

public partial class Subscription
{
    [Key]
    public int SubscriptionId { get; set; }

    [Required]
    public int PhotographerId { get; set; }

    [ForeignKey("PhotographerId")]
    public virtual Photographer Photographer { get; set; } = null!;

    [Required]
    [StringLength(50)]
    public string PackageType { get; set; } = null!; // Basic, Pro, Premium

    [Required]
    public decimal AmountPaid { get; set; }

    [Required]
    public int DurationDays { get; set; }

    [StringLength(255)]
    public string? TransactionScreenshot { get; set; } // صورة وصل الزين كاش

    public DateTime StartDate { get; set; } = DateTime.Now;

    public DateTime EndDate { get; set; }

    public bool IsApproved { get; set; } = false; // 0 معلق، 1 نشط ومقبول من الأدمن
}