using System;
using System.Collections.Generic;

namespace GraduationProject.Models;

public partial class Portfolio
{
    public int PhotoId { get; set; }

    public int PhotographerId { get; set; }

    public string ImageUrl { get; set; } = null!;

    public string? Title { get; set; }

    public string? Category { get; set; }

    public virtual Photographer Photographer { get; set; } = null!;

    
}
