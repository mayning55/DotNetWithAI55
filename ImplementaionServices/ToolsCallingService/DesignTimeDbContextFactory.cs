using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ImplementaionServices.ToolsCallingService;
/// <summary>
/// 设计时工厂
/// https://learn.microsoft.com/zh-cn/ef/core/cli/dbcontext-creation?tabs=dotnet-core-cli#from-a-design-time-factory
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<OrderDbContext>
{
    public OrderDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<OrderDbContext>();
        var connectionString = "Server=localhost;Database=OrderDemo;User Id=sa;Password=@#@#@#@#;TrustServerCertificate=True";
        optionsBuilder.UseSqlServer(connectionString);
        return new OrderDbContext(optionsBuilder.Options);
    }
}
