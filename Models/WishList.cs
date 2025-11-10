using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ICECREAMEAPI_API1.Models;

public partial class WishList
{
    public int WishListId { get; set; }

    public string? WishListItemName { get; set; }

    public int? UserId { get; set; }

    public int? ProductId { get; set; }

    public DateTime? CreatedAt { get; set; }
    [JsonIgnore]

    public virtual Product? Product { get; set; }
    [JsonIgnore]

    public virtual User? User { get; set; }
}
