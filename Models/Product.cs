using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;

namespace ICECREAMEAPI_API1.Models
{
    public partial class Product
    {
        public int ProductId { get; set; }

        public string? ProductName { get; set; }

        public string? Description { get; set; }

        public decimal? Price { get; set; }


        public int? BrandId { get; set; }

        public int? CategoryId { get; set; }

        public string? ProductImage { get; set; }

        [NotMapped]
        [JsonIgnore]
        // This will be validated in the ProductValidator
        public IFormFile? ProductFile { get; set; }

        [JsonIgnore]
        public virtual Brand? Brand { get; set; }

        [JsonIgnore]
        public virtual Category? Category { get; set; }

        [JsonIgnore]
        public virtual ICollection<Cart> Carts { get; set; } = new List<Cart>();

        [JsonIgnore]
        public virtual ICollection<WishList> WishLists { get; set; } = new List<WishList>();

        [JsonIgnore]
        public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }
}
