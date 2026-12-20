using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Banaag.Models;

public sealed class ClinicUser : IdentityUser
{
    [MaxLength(100)] public string FirstName { get; set; } = string.Empty;
    [MaxLength(100)] public string LastName { get; set; } = string.Empty;
}

public sealed class StudentEhr
{
    public int Id { get; set; }
    [Required, MaxLength(50), Display(Name = "Student number")] public string StudentNumber { get; set; } = string.Empty;
    [Required, MaxLength(100), Display(Name = "First name")] public string FirstName { get; set; } = string.Empty;
    [MaxLength(100), Display(Name = "Middle name")] public string? MiddleName { get; set; }
    [Required, MaxLength(100), Display(Name = "Last name")] public string LastName { get; set; } = string.Empty;
    [MaxLength(150)] public string Program { get; set; } = string.Empty;
    [MaxLength(30), OptionalPhone] public string PhoneNumber { get; set; } = string.Empty;
    [DataType(DataType.Date), Display(Name = "Date of birth")] public DateTime? DateOfBirth { get; set; }
    [MaxLength(20)] public string Gender { get; set; } = string.Empty;
    [Range(0, 250)] public decimal? HeightCm { get; set; }
    [Range(0, 500)] public decimal? WeightKg { get; set; }
    [MaxLength(10), Display(Name = "Blood type")] public string BloodType { get; set; } = string.Empty;
    [MaxLength(150), Display(Name = "Guardian name")] public string GuardianName { get; set; } = string.Empty;
    [MaxLength(30), OptionalPhone, Display(Name = "Guardian contact")] public string GuardianContact { get; set; } = string.Empty;
    [MaxLength(30), Display(Name = "Blood pressure")] public string BloodPressure { get; set; } = string.Empty;
    [MaxLength(255), Display(Name = "Permanent address")] public string Address { get; set; } = string.Empty;
    [MaxLength(500), Display(Name = "Current medications")] public string CurrentMedications { get; set; } = string.Empty;
    [MaxLength(500)] public string Allergies { get; set; } = string.Empty;
    public bool SmokesCigarettes { get; set; }
    [Range(0, 100)] public int? SticksPerDay { get; set; }
    [Range(0, 100)] public int? YearsSmoked { get; set; }
    public bool DrinksAlcohol { get; set; }
    [MaxLength(100)] public string AlcoholFrequency { get; set; } = string.Empty;
    [Range(0, 100)] public int? MenstrualStartAge { get; set; }
    public bool? PeriodsRegular { get; set; }
    [MaxLength(100)] public string IrregularFrequency { get; set; } = string.Empty;
    [Range(0, 100)] public int? PeriodDurationDays { get; set; }
    [Range(0, 100)] public int? PregnanciesCount { get; set; }
    [Range(0, 100)] public int? LiveChildrenCount { get; set; }
    [DataType(DataType.Date)] public DateTime? LastDoctorExamDate { get; set; }
    [MaxLength(150)] public string PhysicianName { get; set; } = string.Empty;
    [MaxLength(150)] public string PrimaryPhysicianName { get; set; } = string.Empty;
    [MaxLength(30), OptionalPhone] public string PrimaryPhysicianContact { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ArchivedAt { get; set; }
    public ICollection<OutpatientRecord> OutpatientRecords { get; set; } = new List<OutpatientRecord>();
    public EmergencyPlan? EmergencyPlan { get; set; }
    public ICollection<MedicalHistory> MedicalHistories { get; set; } = new List<MedicalHistory>();
    public ICollection<FamilyHistory> FamilyHistories { get; set; } = new List<FamilyHistory>();
    public ICollection<HospitalizationRecord> Hospitalizations { get; set; } = new List<HospitalizationRecord>();
    public ICollection<OperationRecord> Operations { get; set; } = new List<OperationRecord>();
    public string FullName => string.Join(" ", new[] { FirstName, MiddleName, LastName }.Where(s => !string.IsNullOrWhiteSpace(s)));
}

public sealed class MedicalHistory
{
    public int Id { get; set; }
    public int StudentEhrId { get; set; }
    public StudentEhr Student { get; set; } = null!;
    [Required, MaxLength(200)] public string Condition { get; set; } = string.Empty;
    public DateTime? DiagnosedAt { get; set; }
}

public sealed class FamilyHistory
{
    public int Id { get; set; }
    public int StudentEhrId { get; set; }
    public StudentEhr Student { get; set; } = null!;
    [Required, MaxLength(100)] public string RelativeType { get; set; } = string.Empty;
    [Required, MaxLength(200)] public string Condition { get; set; } = string.Empty;
}

public sealed class HospitalizationRecord
{
    public int Id { get; set; }
    public int StudentEhrId { get; set; }
    public StudentEhr Student { get; set; } = null!;
    [Required, MaxLength(300)] public string Reason { get; set; } = string.Empty;
    [Range(1900, 2200)] public int Year { get; set; }
    [MaxLength(200)] public string Hospital { get; set; } = string.Empty;
}

public sealed class OperationRecord
{
    public int Id { get; set; }
    public int StudentEhrId { get; set; }
    public StudentEhr Student { get; set; } = null!;
    [Required, MaxLength(250)] public string Operation { get; set; } = string.Empty;
    [Range(1900, 2200)] public int Year { get; set; }
    [MaxLength(200)] public string Hospital { get; set; } = string.Empty;
}

public sealed class OutpatientRecord
{
    public int Id { get; set; }
    public int? StudentEhrId { get; set; }
    public StudentEhr? Student { get; set; }
    [MaxLength(50), Display(Name = "Student number")] public string? StudentNumberSnapshot { get; set; }
    [MaxLength(250), Display(Name = "Patient name")] public string PatientName { get; set; } = string.Empty;
    [DataType(DataType.Date), Display(Name = "Visit date")] public DateTime VisitAt { get; set; } = DateTime.Today;
    [Required, MaxLength(1000)] public string Description { get; set; } = string.Empty;
    [MaxLength(300)] public string Diagnosis { get; set; } = string.Empty;
    [MaxLength(500)] public string Medication { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ArchivedAt { get; set; }
}

public sealed class EmergencyPlan
{
    public int Id { get; set; }
    public int StudentEhrId { get; set; }
    public StudentEhr Student { get; set; } = null!;
    [Required, MaxLength(150), Display(Name = "Emergency contact")] public string EmergencyContact { get; set; } = string.Empty;
    [MaxLength(30), OptionalPhone, Display(Name = "Contact phone")] public string ContactPhone { get; set; } = string.Empty;
    [Required, MaxLength(1000), Display(Name = "Emergency description")] public string Description { get; set; } = string.Empty;
    [MaxLength(1000), Display(Name = "Initial assessment")] public string InitialAssessment { get; set; } = string.Empty;
    [MaxLength(1000), Display(Name = "Response instructions")] public string ResponseInstructions { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class Category
{
    public int Id { get; set; }
    [Required, MaxLength(150)] public string Name { get; set; } = string.Empty;
    public ICollection<InventoryItem> Items { get; set; } = new List<InventoryItem>();
}

public sealed class Supplier
{
    public int Id { get; set; }
    [Required, MaxLength(150)] public string Name { get; set; } = string.Empty;
    [MaxLength(100)] public string Contact { get; set; } = string.Empty;
    [MaxLength(150), EmailAddress] public string Email { get; set; } = string.Empty;
    [MaxLength(255)] public string Address { get; set; } = string.Empty;
    public ICollection<InventoryItem> Items { get; set; } = new List<InventoryItem>();
}

public sealed class InventoryItem
{
    public int Id { get; set; }
    [Required, MaxLength(150), Display(Name = "Item name")] public string Name { get; set; } = string.Empty;
    [MaxLength(500)] public string Description { get; set; } = string.Empty;
    [Range(0, int.MaxValue), Display(Name = "Reorder threshold")] public int ReorderThreshold { get; set; }
    [Range(0, 999999999), DataType(DataType.Currency), Display(Name = "Unit price")] public decimal UnitPrice { get; set; }
    public int? CategoryId { get; set; }
    public Category? Category { get; set; }
    public int? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ArchivedAt { get; set; }
    public ICollection<StockMovement> Movements { get; set; } = new List<StockMovement>();
}

public sealed class StockMovement
{
    public int Id { get; set; }
    public int InventoryItemId { get; set; }
    public InventoryItem Item { get; set; } = null!;
    [Range(-1000000, 1000000)] public int QuantityChange { get; set; }
    [Required, MaxLength(30)] public string Reason { get; set; } = string.Empty;
    [MaxLength(500)] public string Notes { get; set; } = string.Empty;
    public DateTime LoggedAt { get; set; } = DateTime.UtcNow;
}

public sealed class CalendarEvent
{
    public int Id { get; set; }
    [Required, MaxLength(200)] public string Title { get; set; } = string.Empty;
    [MaxLength(500)] public string Description { get; set; } = string.Empty;
    [MaxLength(200)] public string Location { get; set; } = string.Empty;
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    [Required, MaxLength(30)] public string Status { get; set; } = "Not started";
    public DateTime? RemindAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
