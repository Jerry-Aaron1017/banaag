using Banaag.Data;
using Banaag.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Banaag.Controllers;

[Authorize]
public sealed class EmergencyPlansController(ClinicDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? studentNumber)
    {
        if (!string.IsNullOrWhiteSpace(studentNumber))
        {
            var student = await db.Students.Include(x => x.EmergencyPlan)
                .FirstOrDefaultAsync(x => x.StudentNumber == studentNumber.Trim());
            if (student is null) TempData["Error"] = "No active student was found for that student number.";
            else if (student.EmergencyPlan is null) TempData["Error"] = "This student does not have an emergency plan yet.";
            else return RedirectToAction(nameof(Details), new { id = student.EmergencyPlan.Id });
        }
        var plans = await db.EmergencyPlans.AsNoTracking().Include(x => x.Student)
            .OrderBy(x => x.Student.LastName).ThenBy(x => x.Student.FirstName).ToListAsync();
        ViewBag.StudentNumber = studentNumber;
        return View(plans);
    }

    public async Task<IActionResult> Details(int id)
    {
        var plan = await db.EmergencyPlans.AsNoTracking().Include(x => x.Student).FirstOrDefaultAsync(x => x.Id == id);
        return plan is null ? NotFound() : View(plan);
    }

    public async Task<IActionResult> Create()
    {
        var model = new EmergencyPlanFormViewModel();
        await LoadStudents(model);
        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EmergencyPlanFormViewModel model)
    {
        var student = await db.Students.FirstOrDefaultAsync(x => x.Id == model.StudentEhrId);
        if (student is null) ModelState.AddModelError(nameof(model.StudentEhrId), "Select an active student.");
        else if (await db.EmergencyPlans.AnyAsync(x => x.StudentEhrId == student.Id)) ModelState.AddModelError(nameof(model.StudentEhrId), "A plan already exists for this student; edit the existing plan instead.");
        if (!ModelState.IsValid) { await LoadStudents(model); return View("Form", model); }
        var plan = new EmergencyPlan
        {
            StudentEhrId = student!.Id, EmergencyContact = model.EmergencyContact.Trim(), ContactPhone = model.ContactPhone?.Trim() ?? string.Empty,
            Description = model.Description.Trim(), InitialAssessment = model.InitialAssessment?.Trim() ?? string.Empty, ResponseInstructions = model.ResponseInstructions?.Trim() ?? string.Empty
        };
        db.EmergencyPlans.Add(plan);
        await db.SaveChangesAsync();
        TempData["Success"] = "Emergency plan saved.";
        return RedirectToAction(nameof(Details), new { id = plan.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var plan = await db.EmergencyPlans.FirstOrDefaultAsync(x => x.Id == id);
        if (plan is null) return NotFound();
        var model = new EmergencyPlanFormViewModel
        {
            Id = id, StudentEhrId = plan.StudentEhrId, EmergencyContact = plan.EmergencyContact,
            ContactPhone = plan.ContactPhone, Description = plan.Description,
            InitialAssessment = plan.InitialAssessment, ResponseInstructions = plan.ResponseInstructions
        };
        await LoadStudents(model, plan.StudentEhrId);
        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EmergencyPlanFormViewModel model)
    {
        if (id != model.Id) return BadRequest();
        if (!await db.Students.AnyAsync(x => x.Id == model.StudentEhrId)) ModelState.AddModelError(nameof(model.StudentEhrId), "Select an active student.");
        if (await db.EmergencyPlans.AnyAsync(x => x.Id != id && x.StudentEhrId == model.StudentEhrId)) ModelState.AddModelError(nameof(model.StudentEhrId), "A plan already exists for this student.");
        if (!ModelState.IsValid) { await LoadStudents(model, model.StudentEhrId); return View("Form", model); }
        var plan = await db.EmergencyPlans.FirstOrDefaultAsync(x => x.Id == id);
        if (plan is null) return NotFound();
        plan.StudentEhrId = model.StudentEhrId;
        plan.EmergencyContact = model.EmergencyContact.Trim();
        plan.ContactPhone = model.ContactPhone?.Trim() ?? string.Empty;
        plan.Description = model.Description.Trim();
        plan.InitialAssessment = model.InitialAssessment?.Trim() ?? string.Empty;
        plan.ResponseInstructions = model.ResponseInstructions?.Trim() ?? string.Empty;
        plan.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = "Emergency plan updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var plan = await db.EmergencyPlans.FirstOrDefaultAsync(x => x.Id == id);
        if (plan is null) return NotFound();
        db.EmergencyPlans.Remove(plan);
        await db.SaveChangesAsync();
        TempData["Success"] = "Emergency plan deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadStudents(EmergencyPlanFormViewModel model, int? includeStudentId = null)
    {
        var students = await db.Students.AsNoTracking()
            .Where(x => includeStudentId == x.Id || !db.EmergencyPlans.Any(p => p.StudentEhrId == x.Id))
            .OrderBy(x => x.LastName).ThenBy(x => x.FirstName)
            .Select(x => new SelectListItem($"{x.StudentNumber} — {x.LastName}, {x.FirstName}", x.Id.ToString(), x.Id == model.StudentEhrId))
            .ToListAsync();
        model.Students = students;
    }
}
