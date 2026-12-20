using System.Diagnostics;
using Banaag.Data;
using Banaag.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Banaag.Controllers;

[Authorize]
public sealed class HomeController(ClinicDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;
        var model = new DashboardViewModel
        {
            ActiveStudents = await db.Students.CountAsync(),
            VisitsToday = await db.OutpatientRecords.CountAsync(x => x.VisitAt >= today && x.VisitAt < today.AddDays(1)),
            LowStockItems = await db.InventoryItems.CountAsync(x => (x.Movements.Sum(m => (int?)m.QuantityChange) ?? 0) <= x.ReorderThreshold),
            UpcomingEvents = await db.CalendarEvents.CountAsync(x => x.StartAt >= DateTime.Now && x.Status != "Done"),
            Events = await db.CalendarEvents.Where(x => x.StartAt >= DateTime.Now).OrderBy(x => x.StartAt).Take(5).ToListAsync(),
            Visits = await db.OutpatientRecords.Include(x => x.Student).OrderByDescending(x => x.VisitAt).Take(5).ToListAsync()
        };
        return View(model);
    }

    [AllowAnonymous, ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
