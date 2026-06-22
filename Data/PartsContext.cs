using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PartsMgmt.Models;

namespace PartsMgmt.Data;

/// <summary>
/// 业务 + Identity 共享 DbContext
/// 继承 IdentityDbContext<IdentityUser> 自动获得 AspNetUsers / Roles / UserRoles 等表
/// </summary>
public class PartsContext : IdentityDbContext<IdentityUser>
{
    public PartsContext(DbContextOptions<PartsContext> options) : base(options) { }

    public DbSet<Part> Parts => Set<Part>();
    public DbSet<VinAdapter> VinAdapters => Set<VinAdapter>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<SalesOrderItem> SalesOrderItem => Set<SalesOrderItem>();
    public DbSet<Quotation> Quotations => Set<Quotation>();
    public DbSet<QuotationItem> QuotationItems => Set<QuotationItem>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);  // ⭐ 必须先调 base,让 Identity 配置表

        // PurchaseOrder 1-* Items 级联删除
        modelBuilder.Entity<PurchaseOrder>()
            .HasMany(o => o.Items)
            .WithOne(i => i.PurchaseOrder!)
            .HasForeignKey(i => i.PurchaseOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // SalesOrder 1-* Items 级联删除
        modelBuilder.Entity<SalesOrder>()
            .HasMany(o => o.Items)
            .WithOne(i => i.SalesOrder!)
            .HasForeignKey(i => i.SalesOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // Quotation 1-* Items 级联删除
        modelBuilder.Entity<Quotation>()
            .HasMany(o => o.Items)
            .WithOne(i => i.Quotation!)
            .HasForeignKey(i => i.QuotationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}