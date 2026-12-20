using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Banaag.Models;

public sealed class LoginViewModel
{
    [Required, Display(Name = "Username or email")] public string UserName { get; set; } = string.Empty;
    [Required, DataType(DataType.Password)] public string Password { get; set; } = string.Empty;
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public sealed class SetupViewModel
{
    [Required, MaxLength(100), Display(Name = "First name")] public string FirstName { get; set; } = string.Empty;
    [Required, MaxLength(100), Display(Name = "Last name")] public string LastName { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string UserName { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required, MinLength(12), DataType(DataType.Password), Display(Name = "Password (at least 12 characters)")] public string Password { get; set; } = string.Empty;
    [Required, DataType(DataType.Password), Compare(nameof(Password)), Display(Name = "Confirm password")] public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class DashboardViewModel
{
    public int ActiveStudents { get; init; }
    public int VisitsToday { get; init; }
    public int LowStockItems { get; init; }
    public int UpcomingEvents { get; init; }
    public List<CalendarEvent> Events { get; init; } = [];
    public List<OutpatientRecord> Visits { get; init; } = [];
}

public sealed class OutpatientFormViewModel
{
    public int? Id { get; set; }
    [Display(Name = "Link to student record")] public int? StudentEhrId { get; set; }
    public List<SelectListItem> Students { get; set; } = [];
    [MaxLength(250), Display(Name = "Patient name (for an unlinked patient)")] public string PatientName { get; set; } = string.Empty;
    [MaxLength(50), Display(Name = "Student number")] public string StudentNumber { get; set; } = string.Empty;
    [Required, DataType(DataType.Date), Display(Name = "Visit date")] public DateTime VisitAt { get; set; } = DateTime.Today;
    [Required, MaxLength(1000)] public string Description { get; set; } = string.Empty;
    [MaxLength(300)] public string Diagnosis { get; set; } = string.Empty;
    [MaxLength(500)] public string Medication { get; set; } = string.Empty;
}

public sealed class InventoryFormViewModel
{
    public int? Id { get; set; }
    [Required, MaxLength(150), Display(Name = "Item name")] public string Name { get; set; } = string.Empty;
    [MaxLength(500)] public string Description { get; set; } = string.Empty;
    [Range(0, int.MaxValue), Display(Name = "Reorder threshold")] public int ReorderThreshold { get; set; }
    [Range(0, 999999999), DataType(DataType.Currency), Display(Name = "Unit price")] public decimal UnitPrice { get; set; }
    [Range(0, 1000000), Display(Name = "Initial stock")] public int InitialStock { get; set; }
    [MaxLength(150), Display(Name = "Category")] public string CategoryName { get; set; } = string.Empty;
    [MaxLength(150), Display(Name = "Supplier")] public string SupplierName { get; set; } = string.Empty;
}

public sealed class InventoryRowViewModel
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Supplier { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public int ReorderThreshold { get; init; }
    public decimal UnitPrice { get; init; }
    public string Status => Quantity <= 0 ? "Out of stock" : Quantity <= ReorderThreshold ? "Low stock" : "In stock";
}

public sealed class EventFormViewModel
{
    public int? Id { get; set; }
    [Required, MaxLength(200)] public string Title { get; set; } = string.Empty;
    [MaxLength(500)] public string Description { get; set; } = string.Empty;
    [MaxLength(200)] public string Location { get; set; } = string.Empty;
    [Required, DataType(DataType.DateTime), Display(Name = "Start")] public DateTime StartAt { get; set; } = DateTime.Now;
    [Required, DataType(DataType.DateTime), Display(Name = "End")] public DateTime EndAt { get; set; } = DateTime.Now.AddHours(1);
    [Required, MaxLength(30)] public string Status { get; set; } = "Not started";
    [DataType(DataType.DateTime), Display(Name = "Reminder")] public DateTime? RemindAt { get; set; }
}

public sealed class StockAdjustmentViewModel
{
    public int ItemId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public int CurrentQuantity { get; set; }
    [Range(-1000000, 1000000), Display(Name = "Quantity change (negative to issue stock)")] public int QuantityChange { get; set; }
    [Required, MaxLength(30)] public string Reason { get; set; } = "Restock";
    [MaxLength(500)] public string Notes { get; set; } = string.Empty;
}
