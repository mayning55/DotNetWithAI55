using System.ComponentModel;
using System.Net.Mail;
using System.Text.Json;
using Models.DTOs;


namespace ImplementaionServices.ToolsCallingService;

public class OrderInitService
{
    private readonly OrderDbService orderDbService;
    public OrderInitService(OrderDbService orderDbService)
    {
        this.orderDbService = orderDbService;
    }

    [Description("根据客户的名称和邮件地址创建一个新的客户。")]
    public async Task<string> CreateCustInitAsync([Description("客户的名称，必须提供")] string name, [Description("客户的邮件地址,如果没提供，可以为空")] string? email)
    {
        var custDto = new CreateCustomerDto
        {
            Name = name,
            Email = email
        };
        try
        {
            var result = await orderDbService.CreateCustomerAsync(custDto);
            Console.WriteLine($"\t[Backend] 客户创建成功: 客户ID={result}, 客户名称={name}");
            return JsonSerializer.Serialize(new { Success = true, CustomerId = result.CustomerId, Name = result.Name, Email = result.Email, Message = "客户创建成功。" });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\t[Backend] 客户创建失败: {ex.Message}");
            return JsonSerializer.Serialize(new { Success = false, Message = ex.Message });
        }

    }
    [Description("根据货品的名称和价格创建一个新的货品。")]
    public async Task<string> CreateProductInitAsync([Description("货品的名称")] string name, [Description("货品的价格")] decimal price)
    {
        var goodProductDto = new CreateGoodProductDto
        {
            ProductName = name,
            Price = price
        };
        try
        {
            var result = await orderDbService.CreateGoodProductAsync(goodProductDto);
            Console.WriteLine($"\t[Backend] 货品创建成功: 货品ID={result}, 货品名称={name}");
            return JsonSerializer.Serialize(new { Success = true, ProductId = result, Message = "货品创建成功。" });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\t[Backend] 货品创建失败: {ex.Message}");
            return JsonSerializer.Serialize(new { Success = false, Message = ex.Message });
        }

    }
    [Description("根据客户名称和货品列表JSON创建订单。JSON格式示例: [{\"ProductName\":\"苹果\",\"Quantity\":2},{\"ProductName\":\"香蕉\",\"Quantity\":5}]")]
    public async Task<string> CreateOrderInitAsync(
    [Description("客户的名称,如果客户不存在,调用CreateCustInitAsync提示输入邮箱地址后,创建新的客户。")] string custName,
    [Description("货品列表的JSON字符串,如果货品存在就不需要创建。如果货品不存在,调用CreateProductInitAsync提示输入价格后创建新的货品")] string itemsJson)
    {
        // 反序列化 JSON 字符串为 List
        List<OrderItemDto>? items;
        try
        {
            items = JsonSerializer.Deserialize<List<OrderItemDto>>(itemsJson);
        }
        catch
        {
            return JsonSerializer.Serialize(new { OrderId = 0, Message = "货品列表 JSON 格式错误。" });
        }
        if (items == null || !items.Any())
        {
            return JsonSerializer.Serialize(new { OrderId = 0, Message = "货品列表不能为空。" });
        }
        var createOrderDto = new CreateOrderDto
        {
            CustomerName = custName,
            Items = items
        };
        try
        {
            OrderDetailDto result = await orderDbService.CreateOrderAsync(createOrderDto);
            Console.WriteLine($"\t[Backend] 订单创建成功: 订单ID={result}, 客户={custName}");
            return JsonSerializer.Serialize(result);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\t[Backend] 订单创建失败：{ex.Message}");
            return JsonSerializer.Serialize(new { Message = ex.Message });
        }

    }

    // [Description("根据客户名称、货品名称和数量创建一个新订单。")]
    // public async Task<string> CreateOrderInitAsync([Description("客户的名称")] string custName, [Description("货品的名称")] string productName, [Description("货品的数量")] int quantity)
    // {
    //     var createOrderDto = new CreateOrderDto
    //     {
    //         CustomerName = custName,
    //         Items = new List<OrderItemDto>
    //     {
    //         new OrderItemDto
    //         {
    //             ProductName = productName,
    //             Quantity = quantity
    //         }
    //     }
    //     };
    //     try
    //     {
    //         var result = await orderDbService.CreateOrderAsync(createOrderDto);
    //         Console.WriteLine($"\t[Backend] 订单创建成功: 订单ID={result}, 客户={custName}");
    //         return JsonSerializer.Serialize(new { OrderId = result, Message = "订单创建成功" });
    //     }
    //     catch (Exception ex)
    //     {
    //         Console.WriteLine($"\t[Backend] 订单创建失败：{ex.Message}");
    //         return JsonSerializer.Serialize(new { Success = false, Message = ex.Message });
    //     }

    // }
}