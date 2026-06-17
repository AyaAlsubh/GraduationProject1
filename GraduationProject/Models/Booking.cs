using System;
using System.Collections.Generic;

namespace GraduationProject.Models;

public partial class Booking
{
    public int BookingId { get; set; }

    public int CustomerId { get; set; }

    public int PhotographerId { get; set; }

    public int PackageId { get; set; }

    public DateOnly BookingDate { get; set; }

    public TimeOnly? BookingTime { get; set; }

    public decimal? TotalPrice { get; set; }

    public string? Notes { get; set; }

    public string? Status { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual User Customer { get; set; } = null!;

    public virtual Package Package { get; set; } = null!;

    public virtual Photographer Photographer { get; set; } = null!;

    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();
}
