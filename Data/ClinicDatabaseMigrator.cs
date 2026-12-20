using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Banaag.Data;

public static class ClinicDatabaseMigrator
{
    private const string MigrationVersion = "20261221_AddStudentHealthFieldsAndHistoryTables";

    private static readonly (string Name, string Definition)[] StudentColumns =
    [
        ("SmokesCigarettes", "INTEGER NOT NULL DEFAULT 0"),
        ("SticksPerDay", "INTEGER NULL"),
        ("YearsSmoked", "INTEGER NULL"),
        ("DrinksAlcohol", "INTEGER NOT NULL DEFAULT 0"),
        ("AlcoholFrequency", "TEXT NOT NULL DEFAULT ''"),
        ("MenstrualStartAge", "INTEGER NULL"),
        ("PeriodsRegular", "INTEGER NULL"),
        ("IrregularFrequency", "TEXT NOT NULL DEFAULT ''"),
        ("PeriodDurationDays", "INTEGER NULL"),
        ("PregnanciesCount", "INTEGER NULL"),
        ("LiveChildrenCount", "INTEGER NULL"),
        ("LastDoctorExamDate", "TEXT NULL"),
        ("PhysicianName", "TEXT NOT NULL DEFAULT ''"),
        ("PrimaryPhysicianName", "TEXT NOT NULL DEFAULT ''"),
        ("PrimaryPhysicianContact", "TEXT NOT NULL DEFAULT ''")
    ];

    public static async Task MigrateAsync(ClinicDbContext db, ILogger logger, CancellationToken cancellationToken = default)
    {
        var connection = (SqliteConnection)db.Database.GetDbConnection();
        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            using var transaction = connection.BeginTransaction();
            await ExecuteAsync(connection, transaction,
                "CREATE TABLE IF NOT EXISTS \"__BanaagSchemaMigrations\" (\"Version\" TEXT NOT NULL CONSTRAINT \"PK___BanaagSchemaMigrations\" PRIMARY KEY, \"AppliedAt\" TEXT NOT NULL)",
                cancellationToken);

            var alreadyApplied = await ScalarAsync<long>(connection, transaction,
                "SELECT COUNT(*) FROM \"__BanaagSchemaMigrations\" WHERE \"Version\" = $version",
                cancellationToken, ("$version", MigrationVersion));
            if (alreadyApplied != 0)
            {
                transaction.Commit();
                return;
            }

            var studentColumns = await GetColumnsAsync(connection, transaction, "Students", cancellationToken);
            if (studentColumns.Count == 0)
                throw new InvalidOperationException("The SQLite database is missing the required Students table; no schema migration was applied.");

            foreach (var column in StudentColumns)
            {
                if (studentColumns.Contains(column.Name)) continue;
                await ExecuteAsync(connection, transaction,
                    $"ALTER TABLE \"Students\" ADD COLUMN \"{column.Name}\" {column.Definition}", cancellationToken);
            }

            await ExecuteAsync(connection, transaction,
                "CREATE TABLE IF NOT EXISTS \"Hospitalizations\" (\"Id\" INTEGER NOT NULL CONSTRAINT \"PK_Hospitalizations\" PRIMARY KEY AUTOINCREMENT, \"StudentEhrId\" INTEGER NOT NULL, \"Reason\" TEXT NOT NULL, \"Year\" INTEGER NOT NULL, \"Hospital\" TEXT NOT NULL, CONSTRAINT \"FK_Hospitalizations_Students_StudentEhrId\" FOREIGN KEY (\"StudentEhrId\") REFERENCES \"Students\" (\"Id\") ON DELETE CASCADE)",
                cancellationToken);
            await ExecuteAsync(connection, transaction,
                "CREATE INDEX IF NOT EXISTS \"IX_Hospitalizations_StudentEhrId\" ON \"Hospitalizations\" (\"StudentEhrId\")",
                cancellationToken);
            await ExecuteAsync(connection, transaction,
                "CREATE TABLE IF NOT EXISTS \"Operations\" (\"Id\" INTEGER NOT NULL CONSTRAINT \"PK_Operations\" PRIMARY KEY AUTOINCREMENT, \"StudentEhrId\" INTEGER NOT NULL, \"Operation\" TEXT NOT NULL, \"Year\" INTEGER NOT NULL, \"Hospital\" TEXT NOT NULL, CONSTRAINT \"FK_Operations_Students_StudentEhrId\" FOREIGN KEY (\"StudentEhrId\") REFERENCES \"Students\" (\"Id\") ON DELETE CASCADE)",
                cancellationToken);
            await ExecuteAsync(connection, transaction,
                "CREATE INDEX IF NOT EXISTS \"IX_Operations_StudentEhrId\" ON \"Operations\" (\"StudentEhrId\")",
                cancellationToken);

            await ExecuteAsync(connection, transaction,
                "INSERT INTO \"__BanaagSchemaMigrations\" (\"Version\", \"AppliedAt\") VALUES ($version, $appliedAt)",
                cancellationToken, ("$version", MigrationVersion), ("$appliedAt", DateTime.UtcNow.ToString("O")));
            transaction.Commit();
            logger.LogInformation("Applied SQLite schema migration {MigrationVersion}.", MigrationVersion);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private static async Task<HashSet<string>> GetColumnsAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string tableName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"PRAGMA table_info(\"{tableName}\")";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (await reader.ReadAsync(cancellationToken))
            columns.Add(reader.GetString(1));
        return columns;
    }

    private static async Task ExecuteAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string sql,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<T> ScalarAsync<T>(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string sql,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value);
        return (T)(await command.ExecuteScalarAsync(cancellationToken))!;
    }
}
