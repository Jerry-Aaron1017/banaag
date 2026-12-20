using System.ComponentModel.DataAnnotations;

namespace Banaag.Models;

public sealed class AuditLog
{
    public long Id { get; set; }
    [MaxLength(100)] public string ActorId { get; set; } = string.Empty;
    [MaxLength(256)] public string ActorName { get; set; } = string.Empty;
    [Required, MaxLength(20)] public string Action { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string EntityName { get; set; } = string.Empty;
    [MaxLength(100)] public string RecordId { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}
