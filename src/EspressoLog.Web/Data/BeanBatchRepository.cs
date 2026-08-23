using Dapper;
using EspressoLog.Web.Models;
using Npgsql;

namespace EspressoLog.Web.Data;

public sealed class BeanBatchRepository(NpgsqlDataSource dataSource)
{
    private const string SelectBatch = """
        SELECT bb.id, bb.bean_id, bb.roast_date, bb.weight_g, bb.price_eur, bb.notes,
               bb.is_finished, bb.created_at,
               usage.shot_count, usage.used_g
        FROM bean_batches bb
        CROSS JOIN LATERAL (
            SELECT count(*) AS shot_count, coalesce(sum(s.dose_g), 0) AS used_g
            FROM shots s WHERE s.batch_id = bb.id
        ) usage
        """;

    /// <summary>Packungen einer Bohne, jüngste Röstung zuerst.</summary>
    public async Task<IReadOnlyList<BeanBatch>> GetForBeanAsync(int beanId, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var rows = await connection.QueryAsync<BeanBatch>(new CommandDefinition($"""
            {SelectBatch}
            WHERE bb.bean_id = @beanId
            ORDER BY bb.roast_date DESC NULLS LAST, bb.id DESC
            """, new { beanId }, cancellationToken: ct));

        return [.. rows];
    }

    public async Task<BeanBatch?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.QuerySingleOrDefaultAsync<BeanBatch>(new CommandDefinition(
            $"{SelectBatch} WHERE bb.id = @id", new { id }, cancellationToken: ct));
    }

    /// <summary>
    /// Die Packung, mit der gerade gearbeitet wird: die jüngste noch nicht aufgebrauchte.
    /// Fällt auf die jüngste überhaupt zurück, falls alle als leer markiert sind.
    /// </summary>
    public async Task<BeanBatch?> GetCurrentForBeanAsync(int beanId, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.QuerySingleOrDefaultAsync<BeanBatch>(new CommandDefinition($"""
            {SelectBatch}
            WHERE bb.bean_id = @beanId
            ORDER BY bb.is_finished, bb.roast_date DESC NULLS LAST, bb.id DESC
            LIMIT 1
            """, new { beanId }, cancellationToken: ct));
    }

    public async Task<int> InsertAsync(BeanBatch batch, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition("""
            INSERT INTO bean_batches (bean_id, roast_date, weight_g, price_eur, notes, is_finished)
            VALUES (@BeanId, @RoastDate, @WeightG, @PriceEur, @Notes, @IsFinished)
            RETURNING id
            """, Normalize(batch), cancellationToken: ct));
    }

    public async Task UpdateAsync(BeanBatch batch, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE bean_batches
            SET roast_date = @RoastDate, weight_g = @WeightG, price_eur = @PriceEur,
                notes = @Notes, is_finished = @IsFinished
            WHERE id = @Id
            """, Normalize(batch), cancellationToken: ct));
    }

    /// <summary>Löscht die Packung. Schlägt fehl, solange noch Bezüge daran hängen.</summary>
    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition(
            "DELETE FROM bean_batches WHERE id = @id", new { id }, cancellationToken: ct));
    }

    public async Task SetFinishedAsync(int id, bool isFinished, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE bean_batches SET is_finished = @isFinished WHERE id = @id",
            new { id, isFinished }, cancellationToken: ct));
    }

    private static object Normalize(BeanBatch batch) => new
    {
        batch.Id,
        batch.BeanId,
        batch.RoastDate,
        batch.WeightG,
        batch.PriceEur,
        Notes = string.IsNullOrWhiteSpace(batch.Notes) ? null : batch.Notes.Trim(),
        batch.IsFinished
    };
}
