namespace PartsMgmt.Models;

public class Part
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string PartNumber { get; set; } = string.Empty;
    public string VehicleModel { get; set; } = string.Empty;
    public string? Category { get; set; }  // 分类(刹车/滤清/点火/雨刮...)
    public int StockQty { get; set; }
    public decimal UnitPrice { get; set; }
    public string? Remark { get; set; }
    public string? ImagePath { get; set; }  // 图片相对路径(/uploads/parts/xxx.jpg)
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
