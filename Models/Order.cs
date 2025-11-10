using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http; // for IFormFile

namespace ICECREAMEAPI_API1.Models
{
    public partial class Order
    {
        public int OrderId { get; set; }

        public string? OrderName { get; set; }

        public int? UserId { get; set; }

        public DateTime? OrderDate { get; set; }

        public decimal? TotalAmount { get; set; }

        // Order status (e.g., Pending, Completed, Cancelled)
        public string? Status { get; set; }

        // 📂 New: File path for storing invoice/receipt, etc.
        public string? InvoicePath { get; set; }

        // 📂 New: IFormFile for file upload (ignored in JSON output)
        [NotMapped]
        [JsonIgnore]
        public IFormFile? InvoiceFile { get; set; }

        [JsonIgnore]
        public virtual User? User { get; set; }
        
        [NotMapped]
        public string? UserName { get; set; }
        
        // Collection of order items
        public virtual ICollection<OrderItem>? OrderItems { get; set; } = new List<OrderItem>();
    }
}
