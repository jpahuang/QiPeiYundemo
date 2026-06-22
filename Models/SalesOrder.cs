using System.ComponentModel.DataAnnotations.Schema;

namespace PartsMgmt.Models;

public enum SalesOrderStatus
{
    Draft = 0,        // 草稿
    Shipped = 1,      // 已出库
    Returned = 2,     // 已退货(库存回滚)
    Cancelled = 3      // 已取消
}

public class SalesOrder
{
    public int Id { get; set; }
    public string OrderNo { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public SalesOrderStatus Status { get; set; } = SalesOrderStatus.Draft;
    public decimal TotalAmount { get; set; }
    public string? Remark { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ShippedAt { get; set; }
    public DateTime? ReturnedAt { get; set; }
    public List<SalesOrderItem> Items { get; set; } = new();
}

public class SalesOrderItem
{
    public int Id { get; set; }
    public int SalesOrderId { get; set; }
    public SalesOrder? SalesOrder { get; set; }
    public int PartId { get; set; }
    public Part? Part { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    [NotMapped]
    public decimal Subtotal => Quantity * UnitPrice;
}
