using Banaag.Data;
using Banaag.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Banaag.Controllers;

[Authorize]
public sealed class StudentsController(ClinicDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? q)
    {
        var query = db.Students.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(x => x.StudentNumber.Contains(term) || x.FirstName.Contains(term) || x.LastName.Contains(term) || x.Program.Contains(term));
        }
        ViewBag.Query = q;
        return View(await query.OrderBy(x => x.LastName).ThenBy(x => x.FirstName).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var student = await db.Students.AsNoTracking().AsSplitQuery()
            .Include(x => x.EmergencyPlan)
            .Include(x => x.MedicalHistories)
            .Include(x => x.FamilyHistories)
            .Include(x => x.Hospitalizations)
            .Include(x => x.Operations)
            .Include(x => x.OutpatientRecords)
            .FirstOrDefaultAsync(x => x.Id == id);
        return student is null ? NotFound() : View(student);
    }

    public IActionResult Create() => View("Form", new StudentFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StudentFormViewModel model)
    {
        ValidateHistoryEntries(model);
        if (!ModelState.IsValid) return View("Form", model);
        if (await db.Students.IgnoreQueryFilters().AnyAsync(x => x.StudentNumber == model.StudentNumber.Trim()))
        {
            ModelState.AddModelError(nameof(model.StudentNumber), "That student number is already in use.");
            return View("Form", model);
        }
        var student = new StudentEhr();
        Apply(student, model);
        ReplaceHistories(student, model);
        db.Students.Add(student);
        await db.SaveChangesAsync();
        TempData["Success"] = "Student health record created.";
        return RedirectToAction(nameof(Details), new { id = student.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var student = await db.Students.AsSplitQuery().Include(x => x.MedicalHistories).Include(x => x.FamilyHistories)
            .Include(x => x.Hospitalizations).Include(x => x.Operations)
            .FirstOrDefaultAsync(x => x.Id == id);
        return student is null ? NotFound() : View("Form", ToForm(student));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, StudentFormViewModel model)
    {
        if (id != model.Id) return BadRequest();
        ValidateHistoryEntries(model);
        if (!ModelState.IsValid) return View("Form", model);
        var student = await db.Students.AsSplitQuery().Include(x => x.MedicalHistories).Include(x => x.FamilyHistories)
            .Include(x => x.Hospitalizations).Include(x => x.Operations)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (student is null) return NotFound();
        if (await db.Students.IgnoreQueryFilters().AnyAsync(x => x.Id != id && x.StudentNumber == model.StudentNumber.Trim()))
        {
            ModelState.AddModelError(nameof(model.StudentNumber), "That student number is already in use.");
            return View("Form", model);
        }
        Apply(student, model);
        ReplaceHistories(student, model);
        await db.SaveChangesAsync();
        TempData["Success"] = "Student health record updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(int id)
    {
        var student = await db.Students.FirstOrDefaultAsync(x => x.Id == id);
        if (student is null) return NotFound();
        student.ArchivedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = "Student record archived; it has not been permanently deleted.";
        return RedirectToAction(nameof(Index));
    }

    private static void Apply(StudentEhr target, StudentFormViewModel source)
    {
        target.StudentNumber = source.StudentNumber.Trim();
        target.FirstName = source.FirstName.Trim();
        target.MiddleName = source.MiddleName?.Trim();
        target.LastName = source.LastName.Trim();
        target.Program = source.Program?.Trim() ?? string.Empty;
        target.PhoneNumber = source.PhoneNumber?.Trim() ?? string.Empty;
        target.DateOfBirth = source.DateOfBirth;
        target.Gender = source.Gender?.Trim() ?? string.Empty;
        target.HeightCm = source.HeightCm;
        target.WeightKg = source.WeightKg;
        target.BloodType = source.BloodType?.Trim() ?? string.Empty;
        target.GuardianName = source.GuardianName?.Trim() ?? string.Empty;
        target.GuardianContact = source.GuardianContact?.Trim() ?? string.Empty;
        target.BloodPressure = source.BloodPressure?.Trim() ?? string.Empty;
        target.Address = source.Address?.Trim() ?? string.Empty;
        target.CurrentMedications = source.CurrentMedications?.Trim() ?? string.Empty;
        target.Allergies = source.Allergies?.Trim() ?? string.Empty;
        target.SmokesCigarettes = source.SmokesCigarettes;
        target.SticksPerDay = source.SticksPerDay;
        target.YearsSmoked = source.YearsSmoked;
        target.DrinksAlcohol = source.DrinksAlcohol;
        target.AlcoholFrequency = source.AlcoholFrequency?.Trim() ?? string.Empty;
        target.MenstrualStartAge = source.MenstrualStartAge;
        target.PeriodsRegular = source.PeriodsRegular;
        target.IrregularFrequency = source.IrregularFrequency?.Trim() ?? string.Empty;
        target.PeriodDurationDays = source.PeriodDurationDays;
        target.PregnanciesCount = source.PregnanciesCount;
        target.LiveChildrenCount = source.LiveChildrenCount;
        target.LastDoctorExamDate = source.LastDoctorExamDate;
        target.PhysicianName = source.PhysicianName?.Trim() ?? string.Empty;
        target.PrimaryPhysicianName = source.PrimaryPhysicianName?.Trim() ?? string.Empty;
        target.PrimaryPhysicianContact = source.PrimaryPhysicianContact?.Trim() ?? string.Empty;
    }

    private static void ReplaceHistories(StudentEhr student, StudentFormViewModel source)
    {
        student.MedicalHistories.Clear();
        foreach (var line in Lines(source.MedicalHistoryText))
        {
            var parts = line.Split('|', 2, StringSplitOptions.TrimEntries);
            DateTime? diagnosedAt = parts.Length == 2 && DateTime.TryParse(parts[1], out var date) ? date.Date : null;
            student.MedicalHistories.Add(new MedicalHistory { Condition = parts[0], DiagnosedAt = diagnosedAt });
        }

        student.FamilyHistories.Clear();
        foreach (var line in Lines(source.FamilyHistoryText))
        {
            var separator = line.IndexOf(':');
            student.FamilyHistories.Add(new FamilyHistory
            {
                RelativeType = separator > 0 ? line[..separator].Trim() : "Relative",
                Condition = separator > 0 ? line[(separator + 1)..].Trim() : line.Trim()
            });
        }

        student.Hospitalizations.Clear();
        foreach (var line in Lines(source.HospitalizationText))
        {
            var parts = line.Split('|', 3, StringSplitOptions.TrimEntries);
            student.Hospitalizations.Add(new HospitalizationRecord
            {
                Reason = parts[0], Year = int.Parse(parts[1]), Hospital = parts[2]
            });
        }

        student.Operations.Clear();
        foreach (var line in Lines(source.OperationText))
        {
            var parts = line.Split('|', 3, StringSplitOptions.TrimEntries);
            student.Operations.Add(new OperationRecord
            {
                Operation = parts[0], Year = int.Parse(parts[1]), Hospital = parts[2]
            });
        }
    }

    private void ValidateHistoryEntries(StudentFormViewModel model)
    {
        foreach (var line in Lines(model.MedicalHistoryText))
        {
            var parts = line.Split('|', 2, StringSplitOptions.TrimEntries);
            if (parts[0].Length == 0 || parts[0].Length > 200 || (parts.Length == 2 && (!DateTime.TryParse(parts[1], out var date) || date.Date > DateTime.Today)))
                ModelState.AddModelError(nameof(model.MedicalHistoryText), "Use condition | optional diagnosis date (YYYY-MM-DD); conditions must be 200 characters or fewer and dates cannot be in the future.");
        }
        foreach (var line in Lines(model.FamilyHistoryText))
        {
            var separator = line.IndexOf(':');
            var relative = separator > 0 ? line[..separator].Trim() : "Relative";
            var condition = separator > 0 ? line[(separator + 1)..].Trim() : line.Trim();
            if (relative.Length == 0 || relative.Length > 100 || condition.Length == 0 || condition.Length > 200)
                ModelState.AddModelError(nameof(model.FamilyHistoryText), "Relative names are limited to 100 characters and conditions to 200.");
        }
        ValidateYearEntries(model.HospitalizationText, nameof(model.HospitalizationText), 300);
        ValidateYearEntries(model.OperationText, nameof(model.OperationText), 250);
    }

    private void ValidateYearEntries(string? text, string field, int descriptionLimit)
    {
        foreach (var line in Lines(text))
        {
            var parts = line.Split('|', 3, StringSplitOptions.TrimEntries);
            if (parts.Length != 3 || !int.TryParse(parts[1], out var year) || year < 1900 || year > DateTime.Today.Year || parts[0].Length == 0 || parts[0].Length > descriptionLimit || parts[2].Length > 200)
                ModelState.AddModelError(field, "Use description | year | hospital; year must be from 1900 through the current year, and text must fit the displayed limits.");
        }
    }

    private static string[] Lines(string? text) => (text ?? string.Empty)
        .Replace("\r\n", "\n", StringComparison.Ordinal)
        .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static StudentFormViewModel ToForm(StudentEhr student) => new()
    {
        Id = student.Id, StudentNumber = student.StudentNumber, FirstName = student.FirstName, MiddleName = student.MiddleName,
        LastName = student.LastName, Program = student.Program, PhoneNumber = student.PhoneNumber, DateOfBirth = student.DateOfBirth,
        Gender = student.Gender, HeightCm = student.HeightCm, WeightKg = student.WeightKg, BloodType = student.BloodType,
        GuardianName = student.GuardianName, GuardianContact = student.GuardianContact, BloodPressure = student.BloodPressure,
        Address = student.Address, CurrentMedications = student.CurrentMedications, Allergies = student.Allergies,
        MedicalHistoryText = string.Join(Environment.NewLine, student.MedicalHistories.Select(x => x.DiagnosedAt.HasValue ? $"{x.Condition} | {x.DiagnosedAt:yyyy-MM-dd}" : x.Condition)),
        FamilyHistoryText = string.Join(Environment.NewLine, student.FamilyHistories.Select(x => $"{x.RelativeType}: {x.Condition}")),
        HospitalizationText = string.Join(Environment.NewLine, student.Hospitalizations.Select(x => $"{x.Reason} | {x.Year} | {x.Hospital}")),
        OperationText = string.Join(Environment.NewLine, student.Operations.Select(x => $"{x.Operation} | {x.Year} | {x.Hospital}")),
        SmokesCigarettes = student.SmokesCigarettes, SticksPerDay = student.SticksPerDay, YearsSmoked = student.YearsSmoked,
        DrinksAlcohol = student.DrinksAlcohol, AlcoholFrequency = student.AlcoholFrequency,
        MenstrualStartAge = student.MenstrualStartAge, PeriodsRegular = student.PeriodsRegular,
        IrregularFrequency = student.IrregularFrequency, PeriodDurationDays = student.PeriodDurationDays,
        PregnanciesCount = student.PregnanciesCount, LiveChildrenCount = student.LiveChildrenCount,
        LastDoctorExamDate = student.LastDoctorExamDate, PhysicianName = student.PhysicianName,
        PrimaryPhysicianName = student.PrimaryPhysicianName, PrimaryPhysicianContact = student.PrimaryPhysicianContact
    };
}
