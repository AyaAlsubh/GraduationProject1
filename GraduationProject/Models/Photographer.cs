using System;
using System.Collections.Generic;

namespace GraduationProject.Models;

public partial class Photographer
{
    public int PhotographerId { get; set; }

    public int UserId { get; set; }

    public string? Specialty { get; set; }

    public string? Bio { get; set; }

    public string? Location { get; set; }

    public int? YearsOfExperience { get; set; }

    public string? ProfileImageUrl { get; set; }

    public string? Status { get; set; }

    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    public virtual ICollection<Package> Packages { get; set; } = new List<Package>();

    public virtual ICollection<Portfolio> Portfolios { get; set; } = new List<Portfolio>();

    public virtual ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();

    public virtual User User { get; set; } = null!;
}
