using System.Data.Common;
using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AccountingERP.Infrastructure.Persistence;

/// <summary>Per-connection SQLite settings: foreign keys, busy timeout and full durability.</summary>
internal sealed class SqlitePragmaInterceptor : DbConnectionInterceptor
{
    private const string Pragmas = "PRAGMA foreign_keys = ON; PRAGMA busy_timeout = 10000; PRAGMA synchronous = FULL;";

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var command = connection.CreateCommand();
        command.CommandText = Pragmas;
        command.ExecuteNonQuery();
        base.ConnectionOpened(connection, eventData);
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = Pragmas;
        await command.ExecuteNonQueryAsync(cancellationToken);
        await base.ConnectionOpenedAsync(connection, eventData, cancellationToken);
    }
}

public static class AccountingDatabase
{
    // One shared instance: a new interceptor per DbContext would make EF Core build a new internal
    // service provider every time (slow, and EF eventually refuses with ManyServiceProvidersCreatedWarning).
    private static readonly SqlitePragmaInterceptor PragmaInterceptor = new();

    public static string BuildConnectionString(string databasePath)
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true
        };
        return builder.ToString();
    }

    public static void Configure(DbContextOptionsBuilder options, string databasePath)
    {
        options.UseSqlite(BuildConnectionString(databasePath));
        options.AddInterceptors(PragmaInterceptor);
    }

    public static DbContextOptions<AccountingDbContext> CreateOptions(string databasePath)
    {
        var builder = new DbContextOptionsBuilder<AccountingDbContext>();
        Configure(builder, databasePath);
        return builder.Options;
    }
}

/// <summary>
/// Creates or upgrades the database and installs the integrity guards.
/// While the project has no EF migrations the schema is created from the model; as soon as the first
/// migration exists (scripts/add-migration.ps1) <c>Migrate()</c> is used instead.
/// </summary>
public static class AccountingDatabaseInitializer
{
    public static async Task InitializeAsync(AccountingDbContext db, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        if (db.Database.GetMigrations().Any())
        {
            await db.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            await db.Database.EnsureCreatedAsync(cancellationToken);
        }

        await ExecuteScriptAsync(db, "PRAGMA journal_mode = WAL;", cancellationToken);
        await ExecuteScriptAsync(db, LoadGuardScript(), cancellationToken);
    }

    private static string LoadGuardScript()
    {
        var assembly = typeof(AccountingDatabaseInitializer).Assembly;
        using var stream = assembly.GetManifestResourceStream("sqlite-guards.sql")
            ?? throw new InvalidOperationException("The embedded resource 'sqlite-guards.sql' was not found.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private static async Task ExecuteScriptAsync(AccountingDbContext db, string sql, CancellationToken cancellationToken)
    {
        var connection = db.Database.GetDbConnection();
        var wasClosed = connection.State != System.Data.ConnectionState.Open;
        if (wasClosed)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        finally
        {
            if (wasClosed)
            {
                await connection.CloseAsync();
            }
        }
    }
}
