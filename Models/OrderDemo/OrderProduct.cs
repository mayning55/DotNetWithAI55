using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace Models.OrderDemo;

public class OrderProduct
{
    public int OrderId { get; set; }
    public int GoodProductId { get; set; }
    public int Quantity { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    // 导航属性
    public Order Order { get; set; } = null!;
    public GoodProduct GoodProduct { get; set; } = null!;
}
