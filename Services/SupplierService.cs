using PartsMgmt.DTOs;

namespace PartsMgmt.Services;

public class SupplierDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ContactPerson { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public interface ISupplierService
{
    Task<List<SupplierDto>> GetAllAsync();
    Task<SupplierDto?> GetByIdAsync(int id);
    Task<SupplierDto> CreateAsync(SupplierDto dto);
    Task UpdateAsync(int id, SupplierDto dto);
    Task DeleteAsync(int id);
    Task EnsureSeedDataAsync();
}

public class SupplierService : ISupplierService
{
    private readonly Data.PartsContext _context;
    private static bool _seeded = false;

    public SupplierService(Data.PartsContext context) { _context = context; }

    public async Task<List<SupplierDto>> GetAllAsync()
    {
        var list = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .ToListAsync(_context.Suppliers.OrderBy(s => s.Name));
        return list.Select(ToDto).ToList();
    }

    public async Task<SupplierDto?> GetByIdAsync(int id)
    {
        var e = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .FirstOrDefaultAsync(_context.Suppliers, s => s.Id == id);
        return e == null ? null : ToDto(e);
    }

    private static SupplierDto ToDto(Models.Supplier s) => new()
    {
        Id = s.Id,
        Name = s.Name,
        ContactPerson = s.ContactPerson,
        Phone = s.Phone,
        Address = s.Address,
        CreatedAt = s.CreatedAt
    };

    public async Task<SupplierDto> CreateAsync(SupplierDto dto)
    {
        var entity = new Models.Supplier
        {
            Name = dto.Name,
            ContactPerson = dto.ContactPerson,
            Phone = dto.Phone,
            Address = dto.Address,
            CreatedAt = DateTime.Now
        };
        _context.Suppliers.Add(entity);
        await _context.SaveChangesAsync();
        dto.Id = entity.Id;
        dto.CreatedAt = entity.CreatedAt;
        return dto;
    }

    public async Task UpdateAsync(int id, SupplierDto dto)
    {
        var entity = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .FirstOrDefaultAsync(_context.Suppliers, s => s.Id == id);
        if (entity == null) throw new InvalidOperationException($"供应商 #{id} 不存在");
        entity.Name = dto.Name;
        entity.ContactPerson = dto.ContactPerson;
        entity.Phone = dto.Phone;
        entity.Address = dto.Address;
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .FirstOrDefaultAsync(_context.Suppliers, s => s.Id == id);
        if (entity == null) throw new InvalidOperationException($"供应商 #{id} 不存在");
        _context.Suppliers.Remove(entity);
        await _context.SaveChangesAsync();
    }

    public async Task EnsureSeedDataAsync()
    {
        if (_seeded) return;
        if (await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AnyAsync(_context.Suppliers))
        { _seeded = true; return; }
        _context.Suppliers.AddRange(
            // ===== 10 家真实汽配代理商(品牌总代/区域代理) =====
            new Models.Supplier { Name = "博世(中国)投资有限公司上海分公司", ContactPerson = "张经理", Phone = "021-58881111", Address = "上海市浦东新区张江高科技园区博世大厦" },
            new Models.Supplier { Name = "电装(中国)投资有限公司广州分公司", ContactPerson = "李总", Phone = "020-87772222", Address = "广州市天河区珠江新城电装中心" },
            new Models.Supplier { Name = "法雷奥汽车零部件贸易(北京)", ContactPerson = "王经理", Phone = "010-63334444", Address = "北京市朝阳区建国门外大街法雷奥大厦" },
            new Models.Supplier { Name = "海拉(上海)管理有限公司", ContactPerson = "陈经理", Phone = "021-68680000", Address = "上海市黄浦区海拉中心" },
            new Models.Supplier { Name = "盖茨优霓塔传动系统(苏州)", ContactPerson = "赵主管", Phone = "0512-62998888", Address = "苏州市工业园区盖茨工厂" },
            new Models.Supplier { Name = "辉门(上海)管理有限公司", ContactPerson = "孙经理", Phone = "021-50790000", Address = "上海市闵行区辉门亚太总部" },
            new Models.Supplier { Name = "ACDelco 上海通用配件直供", ContactPerson = "周经理", Phone = "021-28980000", Address = "上海市浦东金桥通用汽车配套园" },
            new Models.Supplier { Name = "KYB 凯迩必杭州分公司", ContactPerson = "吴经理", Phone = "0571-86650000", Address = "杭州市经济技术开发区 KYB 工业园" },
            new Models.Supplier { Name = "采埃孚(中国)投资有限公司", ContactPerson = "郑总", Phone = "021-39253333", Address = "上海市嘉定区安亭汽车城采埃孚园" },
            new Models.Supplier { Name = "NGK 火花塞华南总代(深圳)", ContactPerson = "冯经理", Phone = "0755-29880000", Address = "深圳市宝安区福永 NGK 物流中心" }
        );
        await _context.SaveChangesAsync();
        _seeded = true;
    }
}