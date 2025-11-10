using System;
using System.Collections.Generic;

namespace ICECREAMEAPI_API1.Models;

public partial class ContactMessage
{
    public int MessageId { get; set; }

    public string? Name { get; set; }

    public string? Email { get; set; }

    public string? Subject { get; set; }

    public string? Message { get; set; }

    public DateTime? CreatedAt { get; set; }
}
