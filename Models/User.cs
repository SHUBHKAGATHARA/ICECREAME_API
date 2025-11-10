using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ICECREAMEAPI_API1.Models;

public partial class User
{
    public int UserId { get; set; }

    public string? UserName { get; set; }

    public string? Email { get; set; }

    public string? Password { get; set; }

    public string? Role { get; set; }

    public DateTime? CreatedAt { get; set; }
    [JsonIgnore]

    public virtual ICollection<Cart> Carts { get; set; } = new List<Cart>();
    [JsonIgnore]

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
    [JsonIgnore]

    public virtual ICollection<WishList> WishLists { get; set; } = new List<WishList>();
}
