using Microsoft.EntityFrameworkCore;
using PartsMgmt.Data;
using PartsMgmt.Models;

namespace PartsMgmt.Repositories;

/// <summary>
/// 配件仓储实现(EF Core 封装)
/// Controller → Service → Repository → DbContext → Database
/// </summary>
public class PartRepository : IPartRepository
{
    private readonly PartsContext _context;

    public PartRepository(PartsContext context)
    {
        _context = context;
    }

    public async Task<List<Part>> GetAllAsync()
    {
        return await _context.Parts
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<Part?> GetByIdAsync(int id)
    {
        return await _context.Parts.FindAsync(id);
    }

    /// <summary>
    /// 搜索 + 分类筛选 + 分页(汽配云 SaaS 列表标配)
    /// </summary>
    public async Task<(List<Part> items, int total)> SearchAsync(string? keyword, string? category, int page, int pageSize)
    {
        var query = _context.Parts.AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(p => p.Name.Contains(keyword) ||
                                    p.PartNumber.Contains(keyword) ||
                                    p.VehicleModel.Contains(keyword));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(p => p.Category == category);
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public async Task<List<string>> GetCategoriesAsync()
    {
        return await _context.Parts
            .Where(p => !string.IsNullOrEmpty(p.Category))
            .Select(p => p.Category!)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();
    }

    public async Task<List<Part>> GetLowStockAsync(int threshold = 50)
    {
        return await _context.Parts
            .Where(p => p.StockQty < threshold)
            .OrderBy(p => p.StockQty)
            .ToListAsync();
    }

    public async Task AddAsync(Part part)
    {
        _context.Parts.Add(part);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Part part)
    {
        // ⭐ Find-then-Update:避免 InMemory provider 在 tracking 之外 entity 上 Update 报错
        var existing = await _context.Parts.FindAsync(part.Id);
        if (existing == null)
        {
            // 不存在则 Add(允许空 Id 自动分配)
            if (part.Id == 0)
            {
                await _context.Parts.AddAsync(part);
            }
            else
            {
                _context.Parts.Attach(part);
                _context.Entry(part).State = EntityState.Modified;
            }
        }
        else
        {
            // 用 EF Core 的 CurrentValues.SetValues 复制所有标量属性
            _context.Entry(existing).CurrentValues.SetValues(part);
        }
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var part = await _context.Parts.FindAsync(id);
        if (part != null)
        {
            _context.Parts.Remove(part);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsAsync(int id)
    {
        return await _context.Parts.AnyAsync(p => p.Id == id);
    }
}