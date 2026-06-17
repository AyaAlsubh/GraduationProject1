using System;
using System.Collections.Generic;

namespace GraduationProject.Models;

public partial class Package
{
    public int PackageId { get; set; }

    public int PhotographerId { get; set; }

    public string PackageName { get; set; } = null!;

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public int? DurationHours { get; set; }

    public bool? IsFeatured { get; set; }

    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    public virtual Photographer Photographer { get; set; } = null!;
}
