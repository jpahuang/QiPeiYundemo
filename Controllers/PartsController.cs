using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PartsMgmt.Data;
using PartsMgmt.Models;

namespace PartsMgmt.Controllers;

public class PartsController : Controller
{
    private readonly PartsContext _context;

    public PartsController(PartsContext context)
    {
        _context = context;
    }

    // GET: Parts
    public async Task<IActionResult> Index(string? search)
    {
        ViewData["CurrentFilter"] = search;
        var query = _context.Parts.AsQueryable();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(p =>
                p.Name.Contains(search) ||
                p.PartNumber.Contains(search) ||
                p.VehicleModel.Contains(search));
        }
        var parts = await query.OrderByDescending(p => p.CreatedAt).ToListAsync();

        if (parts.Count == 0)
        {
            parts = SeedData();
        }
        return View(parts);
    }

    // GET: Parts/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var part = await _context.Parts.FindAsync(id);
        if (part == null) return NotFound();
        return View(part);
    }

    // GET: Parts/Create
    public IActionResult Create() => View();

    // POST: Parts/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,PartNumber,VehicleModel,StockQty,UnitPrice,Remark")] Part part)
    {
        if (ModelState.IsValid)
        {
            part.CreatedAt = DateTime.Now;
            _context.Add(part);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(part);
    }

    // GET: Parts/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var part = await _context.Parts.FindAsync(id);
        if (part == null) return NotFound();
        return View(part);
    }

    // POST: Parts/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,PartNumber,VehicleModel,StockQty,UnitPrice,Remark,CreatedAt")] Part part)
    {
        if (id != part.Id) return NotFound();
        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(part);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.Parts.Any(e => e.Id == id)) return NotFound();
                throw;
            }
            return RedirectToAction(nameof(Index));
        }
        return View(part);
    }

    // GET: Parts/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var part = await _context.Parts.FindAsync(id);
        if (part == null) return NotFound();
        return View(part);
    }

    // POST: Parts/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var part = await _context.Parts.FindAsync(id);
        if (part != null)
        {
            _context.Parts.Remove(part);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    private List<Part> SeedData()
    {
        var seed = new List<Part>
        {
            new Part { Name = "前刹车片", PartNumber = "BP-2014-F", VehicleModel = "丰田凯美瑞 2018-2022", StockQty = 50, UnitPrice = 280.00m, Remark = "陶瓷配方" },
            new Part { Name = "机油滤清器", PartNumber = "OF-HON-001", VehicleModel = "本田雅阁 2.0L", StockQty = 200, UnitPrice = 35.50m, Remark = "正品 OEM" },
            new Part { Name = "空气滤清器", PartNumber = "AF-VW-G7", VehicleModel = "大众朗逸 1.6L", StockQty = 120, UnitPrice = 58.00m, Remark = "曼牌" },
            new Part { Name = "火花塞", PartNumber = "NGK-LZKAR7A", VehicleModel = "通用别克英朗", StockQty = 80, UnitPrice = 45.00m, Remark = "铱金" },
            new Part { Name = "雨刮片", PartNumber = "WB-24INCH", VehicleModel = "通用", StockQty = 300, UnitPrice = 28.00m, Remark = "24 寸无骨" }
        };
        _context.Parts.AddRange(seed);
        _context.SaveChanges();
        return seed;
    }
}
