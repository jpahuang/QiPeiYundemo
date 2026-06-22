namespace PartsMgmt.Models;

public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ContactPerson { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Level { get; set; } = "Regular";  // Regular / Gold / VIP(智能报价用)
    public decimal DiscountRate { get; set; } = 0;  // 折扣率 0.05 = 5%
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
