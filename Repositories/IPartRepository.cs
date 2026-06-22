using PartsMgmt.Models;

namespace PartsMgmt.Repositories;

/// <summary>
/// 配件仓储接口(数据访问抽象层)
/// 汽配云真实项目里这种接口会更多(InquiryRepository, OrderRepository 等)
/// </summary>
public interface IPartRepository
{
    Task<List<Part>> GetAllAsync();
    Task<Part?> GetByIdAsync(int id);
    Task<(List<Part> items, int total)> SearchAsync(string? keyword, string? category, int page, int pageSize);
    Task<List<string>> GetCategoriesAsync();
    Task<List<Part>> GetLowStockAsync(int threshold = 50);
    Task AddAsync(Part part);
    Task UpdateAsync(Part part);
    Task DeleteAsync(int id);
    Task<bool> ExistsAsync(int id);
}