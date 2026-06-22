using PartsMgmt.DTOs;

namespace PartsMgmt.Services;

public class CustomerDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ContactPerson { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Level { get; set; } = "Regular";  // Regular / Gold / VIP(智能报价用)
    public decimal DiscountRate { get; set; } = 0;  // 折扣率 0.05 = 5%
    public DateTime CreatedAt { get; set; }

    public bool IsVip => Level == "VIP" || Level == "Gold";
    public string LevelBadgeColor => Level switch
    {
        "VIP" => "bg-red-lt text-red",
        "Gold" => "bg-yellow-lt text-yellow",
        _ => "bg-secondary-lt text-secondary"
    };
}

public interface ICustomerService
{
    Task<List<CustomerDto>> GetAllAsync();
    Task<CustomerDto?> GetByIdAsync(int id);
    Task<CustomerDto> CreateAsync(CustomerDto dto);
    Task UpdateAsync(int id, CustomerDto dto);
    Task DeleteAsync(int id);
    Task EnsureSeedDataAsync();
}

public class CustomerService : ICustomerService
{
    private readonly Data.PartsContext _context;
    private static bool _seeded = false;

    public CustomerService(Data.PartsContext context) { _context = context; }

    public async Task<List<CustomerDto>> GetAllAsync()
    {
        var list = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .ToListAsync(_context.Customers.OrderBy(c => c.Name));
        return list.Select(ToDto).ToList();
    }

    public async Task<CustomerDto?> GetByIdAsync(int id)
    {
        var e = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .FirstOrDefaultAsync(_context.Customers, c => c.Id == id);
        return e == null ? null : ToDto(e);
    }

    private static CustomerDto ToDto(Models.Customer c) => new()
    {
        Id = c.Id,
        Name = c.Name,
        ContactPerson = c.ContactPerson,
        Phone = c.Phone,
        Address = c.Address,
        Level = c.Level,
        DiscountRate = c.DiscountRate,
        CreatedAt = c.CreatedAt
    };

    public async Task<CustomerDto> CreateAsync(CustomerDto dto)
    {
        var entity = new Models.Customer
        {
            Name = dto.Name,
            ContactPerson = dto.ContactPerson,
            Phone = dto.Phone,
            Address = dto.Address,
            Level = dto.Level,
            DiscountRate = dto.DiscountRate,
            CreatedAt = DateTime.Now
        };
        _context.Customers.Add(entity);
        await _context.SaveChangesAsync();
        dto.Id = entity.Id;
        dto.CreatedAt = entity.CreatedAt;
        return dto;
    }

    public async Task UpdateAsync(int id, CustomerDto dto)
    {
        var entity = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .FirstOrDefaultAsync(_context.Customers, c => c.Id == id);
        if (entity == null) throw new InvalidOperationException($"客户 #{id} 不存在");
        entity.Name = dto.Name;
        entity.ContactPerson = dto.ContactPerson;
        entity.Phone = dto.Phone;
        entity.Address = dto.Address;
        entity.Level = dto.Level;
        entity.DiscountRate = dto.DiscountRate;
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .FirstOrDefaultAsync(_context.Customers, c => c.Id == id);
        if (entity == null) throw new InvalidOperationException($"客户 #{id} 不存在");
        _context.Customers.Remove(entity);
        await _context.SaveChangesAsync();
    }

    public async Task EnsureSeedDataAsync()
    {
        if (_seeded) return;
        if (await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AnyAsync(_context.Customers))
        { _seeded = true; return; }
        _context.Customers.AddRange(
            // ===== 15 家真实客户(汽配店/修理厂/4S 店/连锁) =====
            // VIP 客户(6 家,大型连锁 + 修理厂集团)
            new Models.Customer { Name = "中鑫之宝汽车服务有限公司(全国连锁)", ContactPerson = "采购部王总", Phone = "400-800-1111", Address = "北京市朝阳区东三环中路", Level = "VIP", DiscountRate = 0.10m },
            new Models.Customer { Name = "途虎养车(上海)供应链管理", ContactPerson = "供应链总监李经理", Phone = "021-62220000", Address = "上海市闵行区申虹路", Level = "VIP", DiscountRate = 0.10m },
            new Models.Customer { Name = "驰加汽车服务中心(米其林旗下)", ContactPerson = "区域采购陈经理", Phone = "020-38110000", Address = "广州市天河区珠江新城", Level = "VIP", DiscountRate = 0.10m },
            new Models.Customer { Name = "厦门建发汽车 4S 店集群", ContactPerson = "配件采购张主管", Phone = "0592-58883333", Address = "厦门市思明区莲前西路", Level = "VIP", DiscountRate = 0.12m },
            new Models.Customer { Name = "福州中升集团(豪华车 4S 店)", ContactPerson = "配件部林经理", Phone = "0591-83338888", Address = "福州市仓山区则徐大道", Level = "VIP", DiscountRate = 0.12m },
            new Models.Customer { Name = "泉州远通汽车贸易集团", ContactPerson = "采购黄经理", Phone = "0595-22887777", Address = "泉州市丰泽区田安路", Level = "VIP", DiscountRate = 0.11m },

            // Gold 客户(5 家,中型修理厂 + 区域连锁)
            new Models.Customer { Name = "厦门鑫旺达汽配连锁(10 家分店)", ContactPerson = "陈老板", Phone = "0592-5666777", Address = "厦门市湖里区兴隆路", Level = "Gold", DiscountRate = 0.05m },
            new Models.Customer { Name = "福州快修哥汽车服务", ContactPerson = "吴老板", Phone = "0591-83334444", Address = "福州市鼓楼区五一北路", Level = "Gold", DiscountRate = 0.05m },
            new Models.Customer { Name = "温州宏达汽配经营部", ContactPerson = "李老板", Phone = "0577-88881111", Address = "温州市瓯海区娄桥工业园", Level = "Gold", DiscountRate = 0.05m },
            new Models.Customer { Name = "泉州老吴修车厂(20 年老店)", ContactPerson = "吴师傅", Phone = "0595-22776666", Address = "泉州市鲤城区新华南路", Level = "Gold", DiscountRate = 0.06m },
            new Models.Customer { Name = "广州白云区陈氏修理厂", ContactPerson = "陈师傅", Phone = "020-86667777", Address = "广州市白云区石井街", Level = "Gold", DiscountRate = 0.05m },

            // Regular 客户(4 家,小型修理厂/汽配店)
            new Models.Customer { Name = "漳州龙海小林汽配", ContactPerson = "小林", Phone = "0596-6555666", Address = "漳州市龙海区石码镇", Level = "Regular", DiscountRate = 0m },
            new Models.Customer { Name = "三明尤溪老张修车铺", ContactPerson = "张师傅", Phone = "0598-6322111", Address = "三明市尤溪县城关镇", Level = "Regular", DiscountRate = 0m },
            new Models.Customer { Name = "莆田涵江个体修理户", ContactPerson = "陈师傅", Phone = "0594-3588777", Address = "莆田市涵江区工业路", Level = "Regular", DiscountRate = 0m },
            new Models.Customer { Name = "宁德霞浦陈氏车行", ContactPerson = "陈老板", Phone = "0593-8633555", Address = "宁德市霞浦县松港街道", Level = "Regular", DiscountRate = 0m }
        );
        await _context.SaveChangesAsync();
        _seeded = true;
    }
}