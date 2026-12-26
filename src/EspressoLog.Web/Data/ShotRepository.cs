using Dapper;
using EspressoLog.Web.Models;
using Npgsql;

namespace EspressoLog.Web.Data;

public sealed class ShotRepository(NpgsqlDataSource dataSource)
{
    private const string SelectShot = """
        SELECT s.id, s.batch_id, s.brewed_at, s.grind_setting, s.dose_g, s.yield_g,
               s.shot_time_s, s.preinfusion_s, s.temp_level, s.portafilter, s.channeling,
               s.acidity, s.bitterness, s.body, s.overall,
               s.notes, s.next_adjustment, s.is_favorite,
               bb.bean_id, bb.roast_date,
               bb.price_eur AS batch_price_eur, bb.weight_g AS batch_weight_g,
               CASE WHEN b.roaster IS NULL OR btrim(b.roaster) = '' THEN b.name
                    ELSE b.roaster || ' – ' || b.name END AS bean_name
        FROM shots s
        JOIN bean_batches bb ON bb.id = s.batch_id
        JOIN beans b ON b.id = bb.bean_id
        """;

    public async Task<IReadOnlyList<Shot>> GetRecentAsync(int limit = 100, int? beanId = null, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var rows = await connection.QueryAsync<Shot>(new CommandDefinition($"""
            {SelectShot}
            WHERE (@beanId::int IS NULL OR bb.bean_id = @beanId)
            ORDER BY s.brewed_at DESC, s.id DESC
            LIMIT @limit
            """, new { limit, beanId }, cancellationToken: ct));

        return [.. rows.Select(Localize)];
    }

    public async Task<Shot?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var shot = await connection.QuerySingleOrDefaultAsync<Shot>(new CommandDefinition(
            $"{SelectShot} WHERE s.id = @id", new { id }, cancellationToken: ct));

        return shot is null ? null : Localize(shot);
    }

    /// <summary>Der zuletzt gebrühte Shot – optional für eine bestimmte Bohne.</summary>
    public async Task<Shot?> GetLatestAsync(int? beanId = null, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var shot = await connection.QuerySingleOrDefaultAsync<Shot>(new CommandDefinition($"""
            {SelectShot}
            WHERE (@beanId::int IS NULL OR bb.bean_id = @beanId)
            ORDER BY s.brewed_at DESC, s.id DESC
            LIMIT 1
            """, new { beanId }, cancellationToken: ct));

        return shot is null ? null : Localize(shot);
    }

    /// <summary>
    /// Je Bohne der als Referenz markierte Shot – bei mehreren Markierungen der zuletzt gebrühte.
    /// Bohnen ohne markierten Shot fehlen im Ergebnis.
    /// </summary>
    public async Task<Dictionary<int, Shot>> GetReferencePerBeanAsync(CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var rows = await connection.QueryAsync<Shot>(new CommandDefinition($"""
            {SelectShot}
            WHERE s.id IN (
                SELECT DISTINCT ON (ref_bb.bean_id) ref.id
                FROM shots ref
                JOIN bean_batches ref_bb ON ref_bb.id = ref.batch_id
                WHERE ref.is_favorite
                ORDER BY ref_bb.bean_id, ref.brewed_at DESC, ref.id DESC
            )
            """, cancellationToken: ct));

        return rows.Select(Localize).ToDictionary(s => s.BeanId);
    }

    public async Task<int> InsertAsync(Shot shot, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition("""
            INSERT INTO shots (batch_id, brewed_at, grind_setting, dose_g, yield_g, shot_time_s,
                               preinfusion_s, temp_level, portafilter, channeling, acidity, bitterness, body, overall,
                               notes, next_adjustment, is_favorite)
            VALUES (@BatchId, @BrewedAt, @GrindSetting, @DoseG, @YieldG, @ShotTimeS,
                    @PreinfusionS, @TempLevel, @Portafilter, @Channeling, @Acidity, @Bitterness, @Body, @Overall,
                    @Notes, @NextAdjustment, @IsFavorite)
            RETURNING id
            """, ToParameters(shot), cancellationToken: ct));
    }

    public async Task UpdateAsync(Shot shot, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE shots
            SET batch_id = @BatchId, brewed_at = @BrewedAt, grind_setting = @GrindSetting,
                dose_g = @DoseG, yield_g = @YieldG, shot_time_s = @ShotTimeS,
                preinfusion_s = @PreinfusionS,
                temp_level = @TempLevel, portafilter = @Portafilter, channeling = @Channeling,
                acidity = @Acidity, bitterness = @Bitterness,
                body = @Body, overall = @Overall, notes = @Notes,
                next_adjustment = @NextAdjustment, is_favorite = @IsFavorite
            WHERE id = @Id
            """, ToParameters(shot), cancellationToken: ct));
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition(
            "DELETE FROM shots WHERE id = @id", new { id }, cancellationToken: ct));
    }

    public async Task SetFavoriteAsync(int id, bool isFavorite, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE shots SET is_favorite = @isFavorite WHERE id = @id",
            new { id, isFavorite }, cancellationToken: ct));
    }

    public async Task<LogOverview> GetOverviewAsync(CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.QuerySingleAsync<LogOverview>(new CommandDefinition("""
            SELECT count(*)                                                            AS total_shots,
                   count(*) FILTER (WHERE brewed_at >= now() - interval '7 days')      AS shots_last7_days,
                   count(*) FILTER (WHERE brewed_at >= date_trunc('day', now()))       AS shots_today,
                   round(avg(overall), 1)                                              AS avg_overall,
                   round(avg(ratio), 2)                                                AS avg_ratio,
                   round(avg(shot_time_s), 1)                                          AS avg_shot_time,
                   (SELECT count(*) FROM beans)                                        AS bean_count
            FROM shots
            """, cancellationToken: ct));
    }

    /// <summary>Pro Bohne: Anzahl, Durchschnitt und die Parameter des bestbewerteten Bezugs.</summary>
    public async Task<IReadOnlyList<BeanStat>> GetBeanStatsAsync(CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var rows = await connection.QueryAsync<BeanStat>(new CommandDefinition("""
            SELECT b.id                     AS bean_id,
                   b.name,
                   b.roaster,
                   agg.shot_count,
                   agg.avg_overall,
                   agg.last_brewed_at,
                   best.id                  AS best_shot_id,
                   best.overall             AS best_overall,
                   best.grind_setting       AS best_grind_setting,
                   best.dose_g              AS best_dose_g,
                   best.yield_g             AS best_yield_g,
                   best.shot_time_s         AS best_shot_time_s,
                   best.temp_level          AS best_temp_level,
                   best.roast_date          AS best_roast_date,
                   best.brewed_at           AS best_brewed_at
            FROM beans b
            JOIN LATERAL (
                SELECT count(*)              AS shot_count,
                       round(avg(s.overall),1) AS avg_overall,
                       max(s.brewed_at)      AS last_brewed_at
                FROM shots s
                JOIN bean_batches bb ON bb.id = s.batch_id
                WHERE bb.bean_id = b.id
            ) agg ON agg.shot_count > 0
            LEFT JOIN LATERAL (
                SELECT s.id, s.overall, s.grind_setting, s.dose_g, s.yield_g,
                       s.shot_time_s, s.temp_level, s.brewed_at, bb.roast_date
                FROM shots s
                JOIN bean_batches bb ON bb.id = s.batch_id
                WHERE bb.bean_id = b.id AND s.overall IS NOT NULL
                ORDER BY s.overall DESC, s.brewed_at DESC
                LIMIT 1
            ) best ON true
            ORDER BY agg.last_brewed_at DESC
            """, cancellationToken: ct));

        return [.. rows.Select(s =>
        {
            s.LastBrewedAt = ToLocal(s.LastBrewedAt);
            if (s.BestBrewedAt is { } best)
            {
                s.BestBrewedAt = ToLocal(best);
            }

            return s;
        })];
    }

    /// <summary>Bewertungsverlauf (älteste zuerst) für den Trend-Chart.</summary>
    public async Task<IReadOnlyList<RatingPoint>> GetRatingTrendAsync(int limit = 20, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var rows = await connection.QueryAsync<RatingPoint>(new CommandDefinition("""
            SELECT brewed_at, overall
            FROM (
                SELECT brewed_at, overall
                FROM shots
                WHERE overall IS NOT NULL
                ORDER BY brewed_at DESC
                LIMIT @limit
            ) recent
            ORDER BY brewed_at
            """, new { limit }, cancellationToken: ct));

        return [.. rows.Select(p =>
        {
            p.BrewedAt = ToLocal(p.BrewedAt);
            return p;
        })];
    }

    private static object ToParameters(Shot shot) => new
    {
        shot.Id,
        shot.BatchId,
        BrewedAt = ToUtc(shot.BrewedAt),
        shot.GrindSetting,
        shot.DoseG,
        shot.YieldG,
        shot.ShotTimeS,
        shot.PreinfusionS,
        TempLevel = (short)shot.TempLevel,
        Portafilter = (short)shot.Portafilter,
        shot.Channeling,
        shot.Acidity,
        shot.Bitterness,
        shot.Body,
        shot.Overall,
        Notes = string.IsNullOrWhiteSpace(shot.Notes) ? null : shot.Notes.Trim(),
        NextAdjustment = string.IsNullOrWhiteSpace(shot.NextAdjustment) ? null : shot.NextAdjustment.Trim(),
        shot.IsFavorite
    };

    private static Shot Localize(Shot shot)
    {
        shot.BrewedAt = ToLocal(shot.BrewedAt);
        return shot;
    }

    private static DateTime ToLocal(DateTime value) =>
        DateTime.SpecifyKind(value, DateTimeKind.Utc).ToLocalTime();

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Local).ToUniversalTime()
    };
}
