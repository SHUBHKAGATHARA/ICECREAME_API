using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ICECREAMEAPI_API1.Models;

public partial class Brand
{
    public int BrandId { get; set; }

    public string? BrandName { get; set; }

    public string? Description { get; set; }
    [JsonIgnore]
    public virtual ICollection<Product> Products { get; set; } = new List<Product>();
}
