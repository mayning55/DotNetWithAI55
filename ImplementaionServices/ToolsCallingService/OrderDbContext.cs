using System;
using Microsoft.EntityFrameworkCore;
using Models.OrderDemo;

namespace ImplementaionServices.ToolsCallingService;

public class OrderDbContext : DbContext
{
    public DbSet<Customer> Customers { get; set; }
    public DbSet<GoodProduct> GoodProducts { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderProduct> OrderProducts { get; set; }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 配置 Order 和 Customer 的多对一关系
        modelBuilder.Entity<Order>()
            .HasOne(o => o.Customer)
            .WithMany(c => c.Orders)
            .HasForeignKey(o => o.CustomerId)
            .OnDelete(DeleteBehavior.Restrict); // 如果删除客户，阻止删除订单

        // 配置 OrderProduct (连接表) 的复合主键
        modelBuilder.Entity<OrderProduct>()
            .HasKey(op => new { op.OrderId, op.GoodProductId });

        // 配置 OrderProduct 与 Order 的关系
        modelBuilder.Entity<OrderProduct>()
            .HasOne(op => op.Order)
            .WithMany(o => o.OrderProducts)
            .HasForeignKey(op => op.OrderId);

        // 配置 OrderProduct 与 GoodProduct 的关系
        modelBuilder.Entity<OrderProduct>()
            .HasOne(op => op.GoodProduct)
            .WithMany(p => p.OrderProducts)
            .HasForeignKey(op => op.GoodProductId);
    }
    public OrderDbContext(DbContextOptions<OrderDbContext> options)
            : base(options)
    {
    }
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
    }

}
