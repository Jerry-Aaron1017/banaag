using Banaag.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Banaag.Controllers;

[Authorize(Roles = "Admin")]
public sealed class AuditController(ClinicDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        page = Math.Max(1, page);
        var query = db.AuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(x => x.ActorName.Contains(term) || x.Action.Contains(term) || x.EntityName.Contains(term) || x.RecordId.Contains(term));
        }
        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / 50d));
        page = Math.Min(page, totalPages);
        ViewBag.Query = q;
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.Total = total;
        return View(await query.OrderByDescending(x => x.OccurredAt).Skip((page - 1) * 50).Take(50).ToListAsync());
    }
}
