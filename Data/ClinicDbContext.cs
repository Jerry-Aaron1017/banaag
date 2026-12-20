using Banaag.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Banaag.Data;

public sealed class ClinicDbContext(DbContextOptions<ClinicDbContext> options, IHttpContextAccessor httpContextAccessor) : IdentityDbContext<ClinicUser>(options)
{
    public DbSet<StudentEhr> Students => Set<StudentEhr>();
    public DbSet<MedicalHistory> MedicalHistories => Set<MedicalHistory>();
    public DbSet<FamilyHistory> FamilyHistories => Set<FamilyHistory>();
    public DbSet<HospitalizationRecord> Hospitalizations => Set<HospitalizationRecord>();
    public DbSet<OperationRecord> Operations => Set<OperationRecord>();
    public DbSet<OutpatientRecord> OutpatientRecords => Set<OutpatientRecord>();
    public DbSet<EmergencyPlan> EmergencyPlans => Set<EmergencyPlan>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<CalendarEvent> CalendarEvents => Set<CalendarEvent>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<ClinicUser>().ToTable("Accounts");
        builder.Entity<StudentEhr>().Property(x => x.StudentNumber).UseCollation("NOCASE");
        builder.Entity<StudentEhr>().HasIndex(x => x.StudentNumber).IsUnique();
        builder.Entity<StudentEhr>().HasQueryFilter(x => x.ArchivedAt == null);
        builder.Entity<OutpatientRecord>().HasQueryFilter(x => x.ArchivedAt == null);
        builder.Entity<OutpatientRecord>().HasOne(x => x.Student).WithMany(x => x.OutpatientRecords).HasForeignKey(x => x.StudentEhrId).OnDelete(DeleteBehavior.SetNull);
        builder.Entity<EmergencyPlan>().HasIndex(x => x.StudentEhrId).IsUnique();
        builder.Entity<EmergencyPlan>().HasQueryFilter(x => x.Student.ArchivedAt == null);
        builder.Entity<EmergencyPlan>().HasOne(x => x.Student).WithOne(x => x.EmergencyPlan).HasForeignKey<EmergencyPlan>(x => x.StudentEhrId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MedicalHistory>().HasQueryFilter(x => x.Student.ArchivedAt == null);
        builder.Entity<MedicalHistory>().HasOne(x => x.Student).WithMany(x => x.MedicalHistories).HasForeignKey(x => x.StudentEhrId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<FamilyHistory>().HasQueryFilter(x => x.Student.ArchivedAt == null);
        builder.Entity<FamilyHistory>().HasOne(x => x.Student).WithMany(x => x.FamilyHistories).HasForeignKey(x => x.StudentEhrId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<HospitalizationRecord>().HasQueryFilter(x => x.Student.ArchivedAt == null);
        builder.Entity<HospitalizationRecord>().HasOne(x => x.Student).WithMany(x => x.Hospitalizations).HasForeignKey(x => x.StudentEhrId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<OperationRecord>().HasQueryFilter(x => x.Student.ArchivedAt == null);
        builder.Entity<OperationRecord>().HasOne(x => x.Student).WithMany(x => x.Operations).HasForeignKey(x => x.StudentEhrId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<Category>().Property(x => x.Name).UseCollation("NOCASE");
        builder.Entity<Category>().HasIndex(x => x.Name).IsUnique();
        builder.Entity<Supplier>().Property(x => x.Name).UseCollation("NOCASE");
        builder.Entity<Supplier>().HasIndex(x => x.Name).IsUnique();
        builder.Entity<InventoryItem>().Property(x => x.Name).UseCollation("NOCASE");
        builder.Entity<InventoryItem>().HasQueryFilter(x => x.ArchivedAt == null);
        builder.Entity<InventoryItem>().Property(x => x.UnitPrice).HasPrecision(12, 2);
        builder.Entity<InventoryItem>().HasIndex(x => x.Name).IsUnique().HasFilter("ArchivedAt IS NULL");
        builder.Entity<StockMovement>().HasQueryFilter(x => x.Item.ArchivedAt == null);
        builder.Entity<StockMovement>().HasOne(x => x.Item).WithMany(x => x.Movements).HasForeignKey(x => x.InventoryItemId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<CalendarEvent>().HasIndex(x => x.StartAt);
        builder.Entity<AuditLog>().HasIndex(x => x.OccurredAt);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var changes = ChangeTracker.Entries()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Where(entry => entry.Entity is not AuditLog)
            .Where(entry => entry.Entity is ClinicUser or StudentEhr or MedicalHistory or FamilyHistory
                or HospitalizationRecord or OperationRecord or OutpatientRecord or EmergencyPlan or Category or Supplier or InventoryItem or StockMovement or CalendarEvent)
            .Select(entry => new PendingAudit(entry, entry.State switch
            {
                EntityState.Added => "Create",
                EntityState.Modified => "Update",
                _ => "Delete"
            }))
            .ToList();

        if (changes.Count == 0) return await base.SaveChangesAsync(cancellationToken);

        var ownsTransaction = Database.CurrentTransaction is null;
        await using var transaction = ownsTransaction ? await Database.BeginTransactionAsync(cancellationToken) : null;
        try
        {
            var savedCount = await base.SaveChangesAsync(cancellationToken);
            var user = httpContextAccessor.HttpContext?.User;
            var logs = changes.Select(change => new AuditLog
            {
                ActorId = user?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty,
                ActorName = user?.Identity?.Name ?? "system",
                Action = change.Action,
                EntityName = change.Entry.Metadata.ClrType.Name,
                RecordId = string.Join(",", change.Entry.Properties.Where(property => property.Metadata.IsPrimaryKey()).Select(property => property.CurrentValue?.ToString() ?? string.Empty)),
                OccurredAt = DateTime.UtcNow
            });
            AuditLogs.AddRange(logs);
            await base.SaveChangesAsync(cancellationToken);
            if (ownsTransaction) await transaction!.CommitAsync(cancellationToken);
            return savedCount;
        }
        catch
        {
            if (ownsTransaction && transaction is not null) await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private sealed record PendingAudit(EntityEntry Entry, string Action);
}
