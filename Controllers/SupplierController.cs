using Microsoft.AspNetCore.Mvc;
using PartsMgmt.Services;

namespace PartsMgmt.Controllers;

public class SupplierController : Controller
{
    private readonly ISupplierService _service;

    public SupplierController(ISupplierService service) { _service = service; }

    public async Task<IActionResult> Index()
    {
        var list = await _service.GetAllAsync();
        return View(list);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var dto = await _service.GetByIdAsync(id.Value);
        if (dto == null) return NotFound();
        return View(dto);
    }

    public IActionResult Create() => View(new SupplierDto());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SupplierDto dto)
    {
        if (!ModelState.IsValid) return View(dto);
        try
        {
            await _service.CreateAsync(dto);
            TempData["Success"] = $"供应商「{dto.Name}」已创建";
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View(dto);
        }
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var dto = await _service.GetByIdAsync(id.Value);
        if (dto == null) return NotFound();
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SupplierDto dto)
    {
        if (id != dto.Id) return NotFound();
        if (!ModelState.IsValid) return View(dto);
        try
        {
            await _service.UpdateAsync(id, dto);
            TempData["Success"] = $"供应商「{dto.Name}」已更新";
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View(dto);
        }
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var dto = await _service.GetByIdAsync(id.Value);
        if (dto == null) return NotFound();
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            await _service.DeleteAsync(id);
            TempData["Success"] = $"供应商 #{id} 已删除";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}