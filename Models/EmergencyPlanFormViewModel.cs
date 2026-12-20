using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Banaag.Models;

public sealed class EmergencyPlanFormViewModel
{
    public int? Id { get; set; }
    [Required, Display(Name = "Student health record")] public int StudentEhrId { get; set; }
    public List<SelectListItem> Students { get; set; } = [];
    [Required, MaxLength(150), Display(Name = "Emergency contact")] public string EmergencyContact { get; set; } = string.Empty;
    [MaxLength(30), OptionalPhone, Display(Name = "Contact phone")] public string ContactPhone { get; set; } = string.Empty;
    [Required, MaxLength(1000), Display(Name = "Emergency description")] public string Description { get; set; } = string.Empty;
    [MaxLength(1000), Display(Name = "Initial assessment")] public string InitialAssessment { get; set; } = string.Empty;
    [MaxLength(1000), Display(Name = "Response instructions")] public string ResponseInstructions { get; set; } = string.Empty;
}
