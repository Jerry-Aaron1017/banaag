using Banaag.Data;
using Banaag.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Banaag.Controllers;

[Authorize]
public sealed class InventoryController(ClinicDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? q)
    {
        var query = db.InventoryItems.AsNoTracking().Include(x => x.Category).Include(x => x.Supplier).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(x => x.Name.Contains(term) || x.Category!.Name.Contains(term) || x.Supplier!.Name.Contains(term));
        }
        ViewBag.Query = q;
        var items = await query.OrderBy(x => x.Name).Select(x => new InventoryRowViewModel
        {
            Id = x.Id, Name = x.Name, Category = x.Category == null ? "—" : x.Category.Name,
            Supplier = x.Supplier == null ? "—" : x.Supplier.Name,
            Quantity = x.Movements.Sum(m => (int?)m.QuantityChange) ?? 0,
            ReorderThreshold = x.ReorderThreshold, UnitPrice = x.UnitPrice
        }).ToListAsync();
        return View(items);
    }

    public IActionResult Create() => View("Form", new InventoryFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(InventoryFormViewModel model)
    {
        if (!ModelState.IsValid) return View("Form", model);
        var cleanName = model.Name.Trim();
        if (await db.InventoryItems.IgnoreQueryFilters().AnyAsync(x => x.ArchivedAt == null && x.Name.ToLower() == cleanName.ToLower()))
        {
            ModelState.AddModelError(nameof(model.Name), "An active item with that name already exists.");
            return View("Form", model);
        }
        await using var tx = await db.Database.BeginTransactionAsync();
        var item = new InventoryItem
        {
            Name = cleanName, Description = model.Description?.Trim() ?? string.Empty, ReorderThreshold = model.ReorderThreshold,
            UnitPrice = model.UnitPrice, Category = await ResolveCategory(model.CategoryName), Supplier = await ResolveSupplier(model.SupplierName)
        };
        db.InventoryItems.Add(item);
        if (model.InitialStock > 0)
        {
            item.Movements.Add(new StockMovement { QuantityChange = model.InitialStock, Reason = "Opening stock", Notes = "Initial stock" });
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["Success"] = "Inventory item created.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var item = await db.InventoryItems.Include(x => x.Category).Include(x => x.Supplier).FirstOrDefaultAsync(x => x.Id == id);
        return item is null ? NotFound() : View("Form", new InventoryFormViewModel
        {
            Id = item.Id, Name = item.Name, Description = item.Description, ReorderThreshold = item.ReorderThreshold,
            UnitPrice = item.UnitPrice, CategoryName = item.Category?.Name ?? string.Empty, SupplierName = item.Supplier?.Name ?? string.Empty
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, InventoryFormViewModel model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View("Form", model);
        var item = await db.InventoryItems.FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();
        var cleanName = model.Name.Trim();
        if (await db.InventoryItems.IgnoreQueryFilters().AnyAsync(x => x.Id != id && x.ArchivedAt == null && x.Name.ToLower() == cleanName.ToLower()))
        {
            ModelState.AddModelError(nameof(model.Name), "An active item with that name already exists.");
            return View("Form", model);
        }
        item.Name = cleanName;
        item.Description = model.Description?.Trim() ?? string.Empty;
        item.ReorderThreshold = model.ReorderThreshold;
        item.UnitPrice = model.UnitPrice;
        item.Category = await ResolveCategory(model.CategoryName);
        item.Supplier = await ResolveSupplier(model.SupplierName);
        await db.SaveChangesAsync();
        TempData["Success"] = "Inventory item updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Adjust(int id)
    {
        var item = await db.InventoryItems.FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();
        return View(new StockAdjustmentViewModel
        {
            ItemId = item.Id, ItemName = item.Name,
            CurrentQuantity = await db.StockMovements.Where(x => x.InventoryItemId == id).SumAsync(x => (int?)x.QuantityChange) ?? 0
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Adjust(StockAdjustmentViewModel model)
    {
        var item = await db.InventoryItems.FirstOrDefaultAsync(x => x.Id == model.ItemId);
        if (item is null) return NotFound();
        var current = await db.StockMovements.Where(x => x.InventoryItemId == item.Id).SumAsync(x => (int?)x.QuantityChange) ?? 0;
        model.ItemName = item.Name;
        model.CurrentQuantity = current;
        if (model.QuantityChange == 0) ModelState.AddModelError(nameof(model.QuantityChange), "Enter a non-zero stock change.");
        if ((long)current + model.QuantityChange < 0) ModelState.AddModelError(nameof(model.QuantityChange), "Stock cannot become negative.");
        if (!ModelState.IsValid) return View(model);
        await using var tx = await db.Database.BeginTransactionAsync();
        db.StockMovements.Add(new StockMovement
        {
            InventoryItemId = item.Id, QuantityChange = model.QuantityChange,
            Reason = model.Reason.Trim(), Notes = model.Notes?.Trim() ?? string.Empty
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["Success"] = "Stock movement recorded.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(int id)
    {
        var item = await db.InventoryItems.FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();
        item.ArchivedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = "Inventory item archived; its stock ledger was retained.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<Category?> ResolveCategory(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        var clean = name.Trim();
        var existing = await db.Categories.FirstOrDefaultAsync(x => x.Name.ToLower() == clean.ToLower());
        if (existing is not null) return existing;
        var category = new Category { Name = clean };
        db.Categories.Add(category);
        return category;
    }

    private async Task<Supplier?> ResolveSupplier(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        var clean = name.Trim();
        var existing = await db.Suppliers.FirstOrDefaultAsync(x => x.Name.ToLower() == clean.ToLower());
        if (existing is not null) return existing;
        var supplier = new Supplier { Name = clean };
        db.Suppliers.Add(supplier);
        return supplier;
    }
}
