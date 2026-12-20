using Banaag.Data;
using Banaag.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Banaag.Controllers;

[Authorize]
public sealed class OutpatientController(ClinicDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? q, DateTime? from, DateTime? to)
    {
        var query = db.OutpatientRecords.AsNoTracking().Include(x => x.Student).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(x => x.PatientName.Contains(term) || x.StudentNumberSnapshot!.Contains(term) || x.Diagnosis.Contains(term));
        }
        if (from.HasValue) query = query.Where(x => x.VisitAt >= from.Value.Date);
        if (to.HasValue) query = query.Where(x => x.VisitAt < to.Value.Date.AddDays(1));
        ViewBag.Query = q;
        ViewBag.From = from?.ToString("yyyy-MM-dd");
        ViewBag.To = to?.ToString("yyyy-MM-dd");
        return View(await query.OrderByDescending(x => x.VisitAt).ToListAsync());
    }

    public async Task<IActionResult> Create()
    {
        var model = new OutpatientFormViewModel();
        await LoadStudents(model);
        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OutpatientFormViewModel model)
    {
        if (model.StudentEhrId.HasValue)
        {
            var student = await db.Students.FirstOrDefaultAsync(x => x.Id == model.StudentEhrId.Value);
            if (student is null) ModelState.AddModelError(nameof(model.StudentEhrId), "Select an active student record.");
            if (!ModelState.IsValid) { await LoadStudents(model); return View("Form", model); }
            model.PatientName = student!.FullName;
            model.StudentNumber = student.StudentNumber;
        }
        else if (string.IsNullOrWhiteSpace(model.PatientName))
        {
            ModelState.AddModelError(nameof(model.PatientName), "Enter the name for an unlinked patient or select a student record.");
        }
        if (!ModelState.IsValid) { await LoadStudents(model); return View("Form", model); }

        var record = new OutpatientRecord
        {
            StudentEhrId = model.StudentEhrId,
            PatientName = model.PatientName.Trim(),
            StudentNumberSnapshot = string.IsNullOrWhiteSpace(model.StudentNumber) ? null : model.StudentNumber.Trim(),
            VisitAt = model.VisitAt.Date,
            Description = model.Description.Trim(),
            Diagnosis = model.Diagnosis?.Trim() ?? string.Empty,
            Medication = model.Medication?.Trim() ?? string.Empty
        };
        db.OutpatientRecords.Add(record);
        await db.SaveChangesAsync();
        TempData["Success"] = "Outpatient visit recorded.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var record = await db.OutpatientRecords.FirstOrDefaultAsync(x => x.Id == id);
        if (record is null) return NotFound();
        var model = new OutpatientFormViewModel
        {
            Id = record.Id, StudentEhrId = record.StudentEhrId, PatientName = record.PatientName,
            StudentNumber = record.StudentNumberSnapshot ?? string.Empty, VisitAt = record.VisitAt,
            Description = record.Description, Diagnosis = record.Diagnosis, Medication = record.Medication
        };
        await LoadStudents(model);
        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, OutpatientFormViewModel model)
    {
        if (id != model.Id) return BadRequest();
        StudentEhr? student = null;
        if (model.StudentEhrId.HasValue)
        {
            student = await db.Students.FirstOrDefaultAsync(x => x.Id == model.StudentEhrId.Value);
            if (student is null) ModelState.AddModelError(nameof(model.StudentEhrId), "Select an active student record.");
        }
        else if (string.IsNullOrWhiteSpace(model.PatientName))
        {
            ModelState.AddModelError(nameof(model.PatientName), "Enter a patient name or select a student record.");
        }
        if (!ModelState.IsValid) { await LoadStudents(model); return View("Form", model); }
        var record = await db.OutpatientRecords.FirstOrDefaultAsync(x => x.Id == id);
        if (record is null) return NotFound();
        record.StudentEhrId = student?.Id;
        record.PatientName = student?.FullName ?? model.PatientName.Trim();
        record.StudentNumberSnapshot = student?.StudentNumber ?? (string.IsNullOrWhiteSpace(model.StudentNumber) ? null : model.StudentNumber.Trim());
        record.VisitAt = model.VisitAt.Date;
        record.Description = model.Description.Trim();
        record.Diagnosis = model.Diagnosis?.Trim() ?? string.Empty;
        record.Medication = model.Medication?.Trim() ?? string.Empty;
        await db.SaveChangesAsync();
        TempData["Success"] = "Outpatient visit updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(int id)
    {
        var record = await db.OutpatientRecords.FirstOrDefaultAsync(x => x.Id == id);
        if (record is null) return NotFound();
        record.ArchivedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = "Visit archived.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadStudents(OutpatientFormViewModel model)
    {
        model.Students = await db.Students.AsNoTracking().OrderBy(x => x.LastName).ThenBy(x => x.FirstName)
            .Select(x => new SelectListItem($"{x.StudentNumber} — {x.LastName}, {x.FirstName}", x.Id.ToString(), x.Id == model.StudentEhrId))
            .ToListAsync();
        model.Students.Insert(0, new SelectListItem("Unlinked patient", string.Empty, !model.StudentEhrId.HasValue));
    }
}
