using Banaag.Data;
using Banaag.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Banaag.Controllers;

[Authorize]
public sealed class CalendarController(ClinicDbContext db) : Controller
{
    public async Task<IActionResult> Index(DateTime? month)
    {
        var selectedMonth = new DateTime((month ?? DateTime.Today).Year, (month ?? DateTime.Today).Month, 1);
        ViewBag.Month = selectedMonth.ToString("yyyy-MM");
        ViewBag.PreviousMonth = selectedMonth.AddMonths(-1).ToString("yyyy-MM-dd");
        ViewBag.NextMonth = selectedMonth.AddMonths(1).ToString("yyyy-MM-dd");
        return View(await db.CalendarEvents.AsNoTracking()
            .Where(x => x.StartAt >= selectedMonth && x.StartAt < selectedMonth.AddMonths(1))
            .OrderBy(x => x.StartAt).ToListAsync());
    }

    public IActionResult Create() => View("Form", new EventFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EventFormViewModel model)
    {
        ValidateRange(model);
        if (!ModelState.IsValid) return View("Form", model);
        var calendarEvent = new CalendarEvent();
        Apply(calendarEvent, model);
        db.CalendarEvents.Add(calendarEvent);
        await db.SaveChangesAsync();
        TempData["Success"] = "Calendar task created.";
        return RedirectToAction(nameof(Index), new { month = calendarEvent.StartAt });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var item = await db.CalendarEvents.FirstOrDefaultAsync(x => x.Id == id);
        return item is null ? NotFound() : View("Form", new EventFormViewModel
        {
            Id = item.Id, Title = item.Title, Description = item.Description, Location = item.Location,
            StartAt = item.StartAt, EndAt = item.EndAt, Status = item.Status, RemindAt = item.RemindAt
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EventFormViewModel model)
    {
        if (id != model.Id) return BadRequest();
        ValidateRange(model);
        if (!ModelState.IsValid) return View("Form", model);
        var item = await db.CalendarEvents.FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();
        Apply(item, model);
        await db.SaveChangesAsync();
        TempData["Success"] = "Calendar task updated.";
        return RedirectToAction(nameof(Index), new { month = item.StartAt });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.CalendarEvents.FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();
        var month = item.StartAt;
        db.CalendarEvents.Remove(item);
        await db.SaveChangesAsync();
        TempData["Success"] = "Calendar task deleted.";
        return RedirectToAction(nameof(Index), new { month });
    }

    private void ValidateRange(EventFormViewModel model)
    {
        if (model.EndAt <= model.StartAt) ModelState.AddModelError(nameof(model.EndAt), "End time must be after start time.");
        if (model.RemindAt.HasValue && model.RemindAt.Value > model.StartAt) ModelState.AddModelError(nameof(model.RemindAt), "Reminder must be at or before the event start.");
        if (model.Status is not ("Not started" or "In progress" or "Done")) ModelState.AddModelError(nameof(model.Status), "Choose a valid task status.");
    }

    private static void Apply(CalendarEvent target, EventFormViewModel source)
    {
        target.Title = source.Title.Trim();
        target.Description = source.Description?.Trim() ?? string.Empty;
        target.Location = source.Location?.Trim() ?? string.Empty;
        target.StartAt = source.StartAt;
        target.EndAt = source.EndAt;
        target.Status = source.Status;
        target.RemindAt = source.RemindAt;
        target.UpdatedAt = DateTime.UtcNow;
    }
}
