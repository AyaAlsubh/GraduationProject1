using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace GraduationProject.Models;

public partial class User
{
    [Key]
    public int UserId { get; set; }

    [Required(ErrorMessage = "الاسم كاملاً مطلوب")]
    [StringLength(100)]
    public string FullName { get; set; } = null!;

    [Required(ErrorMessage = "البريد الإلكتروني مطلوب")]
    [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة")]
    [StringLength(150)]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "كلمة المرور مطلوبة")]
    public string PasswordHash { get; set; } = null!;

    [StringLength(50)]
    public string? PhoneNumber { get; set; }

    [Required]
    [StringLength(20)]
    public string Role { get; set; } = null!; // 'Customer', 'Photographer', 'Admin'

    public DateTime? CreatedAt { get; set; } = DateTime.Now;

    // العلاقات (Navigation Properties) الخاصة بالـ Entity Framework
    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    public virtual ICollection<Message> MessageReceivers { get; set; } = new List<Message>();

    public virtual ICollection<Message> MessageSenders { get; set; } = new List<Message>();

    public virtual Photographer? Photographer { get; set; }

    public virtual Wallet? Wallet { get; set; }
}