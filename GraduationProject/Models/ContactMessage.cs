using System;
using System.Collections.Generic;

namespace GraduationProject.Models;

public partial class ContactMessage
{
    public int MessageId { get; set; }

    public string Name { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string? Subject { get; set; }

    public string MessageContent { get; set; } = null!;

    public DateTime? CreatedAt { get; set; }
}
