using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ICECREAMEAPI_API1.Models
{
    public class OrderItem
    {
        public int OrderItemId { get; set; }
        
        public string? OrderItemName { get; set; }
        
        [Required]
        public int OrderId { get; set; }
        
        [Required]
        public int ProductId { get; set; }
        
        [Required]
        [Range(1, 100)]
        public int Quantity { get; set; }
        
        [Required]
        public decimal UnitPrice { get; set; }
        
        [JsonIgnore]
        public virtual Order? Order { get; set; }
        
        [JsonIgnore]
        public virtual Product? Product { get; set; }
    }
}