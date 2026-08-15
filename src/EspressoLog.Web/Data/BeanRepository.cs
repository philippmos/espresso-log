using Dapper;
using EspressoLog.Web.Models;
using Npgsql;

namespace EspressoLog.Web.Data;

public sealed class BeanRepository(NpgsqlDataSource dataSource)
{
    private const string SelectColumns = """
        id, name, roaster, notes, is_active, created_at
        """;

    /// <summary>Aktive Bohnen zuerst, innerhalb der Gruppen alphabetisch.</summary>
    public async Task<IReadOnlyList<Bean>> GetAllAsync(bool includeInactive = true, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var rows = await connection.QueryAsync<Bean>(new CommandDefinition($"""
            SELECT {SelectColumns}
            FROM beans
            WHERE (@includeInactive OR is_active)
            ORDER BY is_active DESC, lower(name)
            """, new { includeInactive }, cancellationToken: ct));

        return [.. rows];
    }

    public async Task<Bean?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.QuerySingleOrDefaultAsync<Bean>(new CommandDefinition($"""
            SELECT {SelectColumns} FROM beans WHERE id = @id
            """, new { id }, cancellationToken: ct));
    }

    public async Task<int> InsertAsync(Bean bean, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition("""
            INSERT INTO beans (name, roaster, notes, is_active)
            VALUES (@Name, @Roaster, @Notes, @IsActive)
            RETURNING id
            """, Normalize(bean), cancellationToken: ct));
    }

    public async Task UpdateAsync(Bean bean, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE beans
            SET name = @Name, roaster = @Roaster, notes = @Notes, is_active = @IsActive
            WHERE id = @Id
            """, Normalize(bean), cancellationToken: ct));
    }

    /// <summary>Löscht die Bohne samt Packungen. Schlägt fehl, solange noch Bezüge daran hängen.</summary>
    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition(
            "DELETE FROM beans WHERE id = @id", new { id }, cancellationToken: ct));
    }

    /// <summary>Bezüge je Bohne, über alle Packungen hinweg.</summary>
    public async Task<Dictionary<int, int>> GetShotCountsAsync(CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var rows = await connection.QueryAsync<BeanShotCount>(new CommandDefinition("""
            SELECT bb.bean_id, count(s.id)::int AS shot_count
            FROM bean_batches bb
            LEFT JOIN shots s ON s.batch_id = bb.id
            GROUP BY bb.bean_id
            """, cancellationToken: ct));

        return rows.ToDictionary(r => r.BeanId, r => r.ShotCount);
    }

    private sealed class BeanShotCount
    {
        public int BeanId { get; set; }
        public int ShotCount { get; set; }
    }

    private static object Normalize(Bean bean) => new
    {
        bean.Id,
        Name = bean.Name.Trim(),
        Roaster = string.IsNullOrWhiteSpace(bean.Roaster) ? null : bean.Roaster.Trim(),
        Notes = string.IsNullOrWhiteSpace(bean.Notes) ? null : bean.Notes.Trim(),
        bean.IsActive
    };
}
