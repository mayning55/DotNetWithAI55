using Microsoft.EntityFrameworkCore;
using Models.DTOs;
using Models.OrderDemo;

namespace ImplementaionServices.ToolsCallingService;

public class OrderDbService
{
    private readonly OrderDbContext orderDbContext;
    public OrderDbService(OrderDbContext orderDbContext)
    {
        this.orderDbContext = orderDbContext;
    }
    public async Task<Customer> CreateCustomerAsync(CreateCustomerDto dto)
    {
        // 检查客户名是否已存在
        var exists = await orderDbContext.Customers
            .AnyAsync(c => c.Name == dto.Name);

        if (exists)
        {
            throw new InvalidOperationException($"客户名称 '{dto.Name}' 已经存在，请勿重复创建。");
        }

        var customer = new Customer
        {
            Name = dto.Name,
            Email = dto.Email
        };

        orderDbContext.Customers.Add(customer);
        await orderDbContext.SaveChangesAsync();

        return customer;
    }
    public async Task<GoodProduct> CreateGoodProductAsync(CreateGoodProductDto dto)
    {
        var exists = await orderDbContext.GoodProducts
            .AnyAsync(c => c.ProductName == dto.ProductName);

        if (exists)
        {
            throw new InvalidOperationException($"货品名称 '{dto.ProductName}' 已经存在，请勿重复创建。");
        }

        var goodProduct = new GoodProduct
        {
            ProductName = dto.ProductName,
            Price = dto.Price
        };

        orderDbContext.GoodProducts.Add(goodProduct);
        await orderDbContext.SaveChangesAsync();

        return goodProduct;
    }
    public async Task<OrderDetailDto> CreateOrderAsync(CreateOrderDto dto)
    {
        // 检查客户是否存在
        var customer = await orderDbContext.Customers
            .FirstOrDefaultAsync(c => c.Name == dto.CustomerName);

        if (customer == null)
        {
            throw new Exception($"客户{dto.CustomerName} 不存在。");
        }
        // 检查货品名称,存在的货品存入字典
        var productNames = dto.Items.Select(i => i.ProductName).Distinct().ToList();
        var existingProducts = await orderDbContext.GoodProducts
                .Where(p => productNames.Contains(p.ProductName))
                .Select(p => new { p.GoodProductId, p.ProductName, p.Price })
                .ToListAsync();
        var productDict = existingProducts.ToDictionary(p => p.ProductName, p => new { p.GoodProductId, p.Price });

        // 创建订单主体
        var createdItems = new List<OrderItemDetailDto>();
        var order = new Order
        {
            CustomerId = customer.CustomerId,
            OrderDate = DateTime.Now,
            TotalAmount = 0
        };

        foreach (var item in dto.Items)
        {
            if (productDict.TryGetValue(item.ProductName, out var productInfo))
            {

                var lineTotal = productInfo.Price * item.Quantity;
                order.TotalAmount += lineTotal;
                order.OrderProducts.Add(new OrderProduct
                {
                    GoodProductId = productInfo.GoodProductId,
                    Quantity = item.Quantity,
                    Amount = lineTotal
                });
                // 返回的Dto
                createdItems.Add(new OrderItemDetailDto
                {
                    ProductName = item.ProductName,
                    Price = productInfo.Price,
                    Quantity = item.Quantity,
                    Amount = lineTotal
                });

            }
            else
            {
                throw new ArgumentException($"生成失败：系统中不存在名为 '{item.ProductName}' 的产品。");
            }

        }
        orderDbContext.Orders.Add(order);
        await orderDbContext.SaveChangesAsync();
        var result = new OrderDetailDto
        {
            OrderId = order.OrderId,
            CustomerName = customer.Name, // 使用之前查出来的 customer 对象
            OrderDate = order.OrderDate,
            TotalAmount = order.TotalAmount,
            Items = createdItems
        };
        return result;
    }


}
