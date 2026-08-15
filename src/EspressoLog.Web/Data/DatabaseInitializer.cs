using Npgsql;

namespace EspressoLog.Web.Data;

/// <summary>
/// Legt das Schema beim Start an. Wartet dabei auf die Datenbank, damit der
/// Container-Start nicht an einer noch nicht bereiten Postgres-Instanz scheitert.
/// </summary>
public sealed class DatabaseInitializer(
    NpgsqlDataSource dataSource,
    IWebHostEnvironment environment,
    ILogger<DatabaseInitializer> logger)
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);
    private const int MaxAttempts = 30;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var scriptPath = Path.Combine(environment.ContentRootPath, "Data", "Schema.sql");
        var script = await File.ReadAllTextAsync(scriptPath, cancellationToken);

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
                await using var command = new NpgsqlCommand(script, connection);
                await command.ExecuteNonQueryAsync(cancellationToken);

                logger.LogInformation("Datenbankschema ist aktuell.");
                return;
            }
            catch (Exception ex) when (attempt < MaxAttempts && ex is NpgsqlException or TimeoutException)
            {
                logger.LogWarning(
                    "Datenbank noch nicht erreichbar (Versuch {Attempt}/{Max}): {Message}",
                    attempt, MaxAttempts, ex.Message);
                await Task.Delay(RetryDelay, cancellationToken);
            }
        }
    }
}
