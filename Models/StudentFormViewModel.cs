using System.ComponentModel.DataAnnotations;

namespace Banaag.Models;

public sealed class StudentFormViewModel
{
    public int? Id { get; set; }
    [Required, MaxLength(50), Display(Name = "Student number")] public string StudentNumber { get; set; } = string.Empty;
    [Required, MaxLength(100), Display(Name = "First name")] public string FirstName { get; set; } = string.Empty;
    [MaxLength(100), Display(Name = "Middle name")] public string? MiddleName { get; set; }
    [Required, MaxLength(100), Display(Name = "Last name")] public string LastName { get; set; } = string.Empty;
    [MaxLength(150)] public string Program { get; set; } = string.Empty;
    [MaxLength(30), OptionalPhone, Display(Name = "Phone number")] public string PhoneNumber { get; set; } = string.Empty;
    [DataType(DataType.Date), Display(Name = "Date of birth")] public DateTime? DateOfBirth { get; set; }
    [MaxLength(20)] public string Gender { get; set; } = string.Empty;
    [Range(0, 250), Display(Name = "Height (cm)")] public decimal? HeightCm { get; set; }
    [Range(0, 500), Display(Name = "Weight (kg)")] public decimal? WeightKg { get; set; }
    [MaxLength(10), Display(Name = "Blood type")] public string BloodType { get; set; } = string.Empty;
    [MaxLength(150), Display(Name = "Guardian name")] public string GuardianName { get; set; } = string.Empty;
    [MaxLength(30), OptionalPhone, Display(Name = "Guardian contact")] public string GuardianContact { get; set; } = string.Empty;
    [MaxLength(30), Display(Name = "Blood pressure")] public string BloodPressure { get; set; } = string.Empty;
    [MaxLength(255)] public string Address { get; set; } = string.Empty;
    [MaxLength(500), Display(Name = "Current medications")] public string CurrentMedications { get; set; } = string.Empty;
    [MaxLength(500)] public string Allergies { get; set; } = string.Empty;
    [MaxLength(3000), Display(Name = "Medical history (condition | date diagnosed, one per line)")] public string MedicalHistoryText { get; set; } = string.Empty;
    [MaxLength(3000), Display(Name = "Family history (Relative: condition, one per line)")] public string FamilyHistoryText { get; set; } = string.Empty;
    [MaxLength(3000), Display(Name = "Hospitalizations (reason | year | hospital, one per line)")] public string HospitalizationText { get; set; } = string.Empty;
    [MaxLength(3000), Display(Name = "Operations (procedure | year | hospital, one per line)")] public string OperationText { get; set; } = string.Empty;
    public bool SmokesCigarettes { get; set; }
    [Range(0, 100), Display(Name = "Cigarettes per day")] public int? SticksPerDay { get; set; }
    [Range(0, 100), Display(Name = "Years smoked")] public int? YearsSmoked { get; set; }
    public bool DrinksAlcohol { get; set; }
    [MaxLength(100), Display(Name = "Alcohol frequency")] public string AlcoholFrequency { get; set; } = string.Empty;
    [Range(0, 100), Display(Name = "Menstrual start age")] public int? MenstrualStartAge { get; set; }
    [Display(Name = "Are periods regular?")] public bool? PeriodsRegular { get; set; }
    [MaxLength(100), Display(Name = "Irregular frequency")] public string IrregularFrequency { get; set; } = string.Empty;
    [Range(0, 100), Display(Name = "Period duration (days)")] public int? PeriodDurationDays { get; set; }
    [Range(0, 100), Display(Name = "Number of pregnancies")] public int? PregnanciesCount { get; set; }
    [Range(0, 100), Display(Name = "Number of live children")] public int? LiveChildrenCount { get; set; }
    [DataType(DataType.Date), Display(Name = "Last doctor exam")] public DateTime? LastDoctorExamDate { get; set; }
    [MaxLength(150), Display(Name = "Physician name")] public string PhysicianName { get; set; } = string.Empty;
    [MaxLength(150), Display(Name = "Primary physician")] public string PrimaryPhysicianName { get; set; } = string.Empty;
    [MaxLength(30), OptionalPhone, Display(Name = "Primary physician contact")] public string PrimaryPhysicianContact { get; set; } = string.Empty;
}
