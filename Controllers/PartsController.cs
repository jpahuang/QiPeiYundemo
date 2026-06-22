using Microsoft.AspNetCore.Mvc;
using PartsMgmt.DTOs;
using PartsMgmt.Services;

namespace PartsMgmt.Controllers;

/// <summary>
/// 配件 Controller — 现在只做"传参+调 Service+返回 View"
/// 业务逻辑全部在 Service 层(像汽配云真实项目那样)
/// </summary>
public class PartsController : Controller
{
    private readonly IPartService _service;

    public PartsController(IPartService service)
    {
        _service = service;
    }

    // GET: Parts
    public async Task<IActionResult> Index(string? search, string? category, int page = 1, int pageSize = 10)
    {
        ViewData["CurrentFilter"] = search;
        ViewData["CurrentCategory"] = category;
        ViewBag.Categories = await _service.GetCategoriesAsync();

        var paged = await _service.SearchAsync(search, category, page, pageSize);
        return View(paged);
    }

    // GET: Parts/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var part = await _service.GetByIdAsync(id.Value);
        if (part == null) return NotFound();
        return View(part);
    }

    // GET: Parts/Create
    public IActionResult Create() => View(new PartDto());

    // POST: Parts/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PartDto dto)
    {
        if (ModelState.IsValid)
        {
            await _service.CreateAsync(dto);
            return RedirectToAction(nameof(Index));
        }
        return View(dto);
    }

    // GET: Parts/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var part = await _service.GetByIdAsync(id.Value);
        if (part == null) return NotFound();
        return View(part);
    }

    // POST: Parts/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PartDto dto)
    {
        if (id != dto.Id) return NotFound();
        if (ModelState.IsValid)
        {
            try
            {
                await _service.UpdateAsync(id, dto);
            }
            catch (InvalidOperationException)
            {
                return NotFound();
            }
            return RedirectToAction(nameof(Index));
        }
        return View(dto);
    }

    // GET: Parts/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var part = await _service.GetByIdAsync(id.Value);
        if (part == null) return NotFound();
        return View(part);
    }

    // POST: Parts/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            await _service.DeleteAsync(id);
        }
        catch (InvalidOperationException)
        {
            return NotFound();
        }
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// 上传配件图片(multipart/form-data)
    /// 存储到 wwwroot/uploads/parts/{guid}.{ext}
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadImage(int id, IFormFile? image)
    {
        if (image == null || image.Length == 0)
        {
            TempData["Error"] = "请选择图片文件";
            return RedirectToAction(nameof(Edit), new { id });
        }
        if (image.Length > 5 * 1024 * 1024)
        {
            TempData["Error"] = "图片不能超过 5 MB";
            return RedirectToAction(nameof(Edit), new { id });
        }
        var allowedExt = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        var ext = Path.GetExtension(image.FileName).ToLowerInvariant();
        if (!allowedExt.Contains(ext))
        {
            TempData["Error"] = "只支持 jpg/png/gif/webp 格式";
            return RedirectToAction(nameof(Edit), new { id });
        }

        var part = await _service.GetByIdAsync(id);
        if (part == null) return NotFound();

        // 存到 wwwroot/uploads/parts/
        var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "parts");
        Directory.CreateDirectory(uploadDir);
        var fileName = $"{Guid.NewGuid()}{ext}";
        var filePath = Path.Combine(uploadDir, fileName);
        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await image.CopyToAsync(stream);
        }

        // 更新数据库(ImagePath)
        part.ImagePath = $"/uploads/parts/{fileName}";
        await _service.UpdateAsync(id, part);

        TempData["Success"] = $"图片已上传 ({image.Length / 1024} KB)";
        return RedirectToAction(nameof(Edit), new { id });
    }
}
