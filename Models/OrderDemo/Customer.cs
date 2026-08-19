using System;
using System.ComponentModel.DataAnnotations;

namespace Models.OrderDemo;

public class Customer
{
    public int CustomerId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Email { get; set; }

    // 1:m关系
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
