using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Models.OrderDemo;

public class Order
{
    public int OrderId { get; set; }

    [Required]
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAmount { get; set; }

    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    // 导航属性：通过连接表 (OrderProduct) 关联多个产品
    public ICollection<OrderProduct> OrderProducts { get; set; } = new List<OrderProduct>();
}
