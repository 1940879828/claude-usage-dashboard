using Microsoft.Data.Sqlite;
using ClaudeStats.Models;

namespace ClaudeStats.Services;

public class SqliteDataSource
{
    private readonly string _dbPath;

    public SqliteDataSource()
    {
        _dbPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".cc-switch", "cc-switch.db");
    }

    public bool IsAvailable => File.Exists(_dbPath);

    private SqliteConnection CreateConnection()
    {
        // Pooling=False: always open a fresh SQLite connection so we see
        // writes committed by cc-switch (another process) since the last query.
        // Cache=Shared caused stale page-cache reads across refreshes.
        var conn = new SqliteConnection($"Data Source={_dbPath};Mode=ReadOnly;Pooling=False;");
        conn.Open();
        return conn;
    }

    // ─────────────────────────────────────────────────────────
    //  Summary
    // ─────────────────────────────────────────────────────────
    public async Task<SummaryStats> GetSummaryAsync(TimeRange range)
    {
        if (!IsAvailable) return new SummaryStats();

        var startTs = ToUnixSeconds(range.Start);
        var endTs = ToUnixSeconds(range.End);
        var startDate = range.Start.ToString("yyyy-MM-dd");
        var rollupCutoff = DateTime.Today.ToString("yyyy-MM-dd"); // rollups only cover complete days

        using var conn = CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
SELECT
    COALESCE(SUM(req_count), 0),
    COALESCE(SUM(suc_count), 0),
    COALESCE(SUM(cost),      0.0),
    COALESCE(SUM(inp),       0),
    COALESCE(SUM(outp),      0),
    COALESCE(SUM(cread),     0),
    COALESCE(SUM(cwrite),    0),
    COALESCE(SUM(lat_sum) / NULLIF(SUM(req_count), 0), 0)
FROM (
    -- Recent detail records
    SELECT
        COUNT(*)                                                                AS req_count,
        SUM(CASE WHEN status_code BETWEEN 200 AND 299 THEN 1 ELSE 0 END)       AS suc_count,
        SUM(CAST(total_cost_usd AS REAL))                                       AS cost,
        SUM(input_tokens)                                                        AS inp,
        SUM(output_tokens)                                                       AS outp,
        SUM(cache_read_tokens)                                                   AS cread,
        SUM(cache_creation_tokens)                                               AS cwrite,
        SUM(latency_ms)                                                          AS lat_sum
    FROM proxy_request_logs
    WHERE created_at >= @startTs AND created_at <= @endTs

    UNION ALL

    -- Historical rollups (only complete past days)
    SELECT
        SUM(request_count)                                                       AS req_count,
        SUM(success_count)                                                       AS suc_count,
        SUM(CAST(total_cost_usd AS REAL))                                        AS cost,
        SUM(input_tokens)                                                         AS inp,
        SUM(output_tokens)                                                        AS outp,
        SUM(cache_read_tokens)                                                    AS cread,
        SUM(cache_creation_tokens)                                                AS cwrite,
        SUM(CAST(avg_latency_ms AS REAL) * request_count)                        AS lat_sum
    FROM usage_daily_rollups
    WHERE date >= @startDate AND date < @rollupCutoff
)";
        cmd.Parameters.AddWithValue("@startTs", startTs);
        cmd.Parameters.AddWithValue("@endTs", endTs);
        cmd.Parameters.AddWithValue("@startDate", startDate);
        cmd.Parameters.AddWithValue("@rollupCutoff", rollupCutoff);

        using var r = await cmd.ExecuteReaderAsync();
        if (await r.ReadAsync())
        {
            return new SummaryStats
            {
                RequestCount = r.GetInt64(0),
                SuccessCount = r.GetInt64(1),
                TotalCostUsd = r.GetDouble(2),
                InputTokens = r.GetInt64(3),
                OutputTokens = r.GetInt64(4),
                CacheReadTokens = r.GetInt64(5),
                CacheCreationTokens = r.GetInt64(6),
                AvgLatencyMs = r.GetDouble(7)
            };
        }
        return new SummaryStats();
    }

    // ─────────────────────────────────────────────────────────
    //  Logs
    // ─────────────────────────────────────────────────────────
    public async Task<List<UsageRecord>> GetLogsAsync(TimeRange range, int page, int pageSize)
    {
        if (!IsAvailable) return [];

        var startTs = ToUnixSeconds(range.Start);
        var endTs = ToUnixSeconds(range.End);

        using var conn = CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
SELECT
    l.request_id,
    l.provider_id,
    COALESCE(p.name, l.provider_id) AS provider_name,
    l.app_type,
    l.model,
    l.input_tokens,
    l.output_tokens,
    l.cache_read_tokens,
    l.cache_creation_tokens,
    CAST(l.total_cost_usd AS REAL),
    l.latency_ms,
    l.status_code,
    l.error_message,
    l.session_id,
    l.is_streaming,
    l.created_at,
    l.data_source
FROM proxy_request_logs l
LEFT JOIN providers p ON l.provider_id = p.id AND l.app_type = p.app_type
WHERE l.created_at >= @startTs AND l.created_at <= @endTs
ORDER BY l.created_at DESC
LIMIT @limit OFFSET @offset";
        cmd.Parameters.AddWithValue("@startTs", startTs);
        cmd.Parameters.AddWithValue("@endTs", endTs);
        cmd.Parameters.AddWithValue("@limit", pageSize);
        cmd.Parameters.AddWithValue("@offset", page * pageSize);

        var records = new List<UsageRecord>();
        using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            records.Add(new UsageRecord
            {
                RequestId = r.GetString(0),
                ProviderId = r.GetString(1),
                ProviderName = r.IsDBNull(2) ? r.GetString(1) : r.GetString(2),
                AppType = r.GetString(3),
                Model = r.GetString(4),
                InputTokens = r.GetInt64(5),
                OutputTokens = r.GetInt64(6),
                CacheReadTokens = r.GetInt64(7),
                CacheCreationTokens = r.GetInt64(8),
                TotalCostUsd = r.IsDBNull(9) ? 0 : r.GetDouble(9),
                LatencyMs = r.GetInt32(10),
                StatusCode = r.GetInt32(11),
                ErrorMessage = r.IsDBNull(12) ? null : r.GetString(12),
                SessionId = r.IsDBNull(13) ? null : r.GetString(13),
                IsStreaming = r.GetInt32(14) == 1,
                CreatedAt = DateTimeOffset.FromUnixTimeSeconds(r.GetInt64(15)).LocalDateTime,
                DataSource = r.GetString(16)
            });
        }
        return records;
    }

    // ─────────────────────────────────────────────────────────
    //  Provider stats
    // ─────────────────────────────────────────────────────────
    public async Task<List<ProviderStats>> GetProviderStatsAsync(TimeRange range)
    {
        if (!IsAvailable) return [];

        var startTs = ToUnixSeconds(range.Start);
        var endTs = ToUnixSeconds(range.End);
        var startDate = range.Start.ToString("yyyy-MM-dd");
        var rollupCutoff = DateTime.Today.ToString("yyyy-MM-dd");

        using var conn = CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
SELECT
    provider_id,
    MAX(provider_name)                                              AS display_name,
    app_type,
    SUM(req_count)                                                  AS request_count,
    SUM(suc_count)                                                  AS success_count,
    SUM(inp)                                                         AS input_tokens,
    SUM(outp)                                                        AS output_tokens,
    SUM(cost)                                                        AS total_cost,
    SUM(lat_sum) / NULLIF(SUM(req_count), 0)                        AS avg_latency
FROM (
    SELECT
        l.provider_id,
        COALESCE(p.name, l.provider_id)                              AS provider_name,
        l.app_type,
        COUNT(*)                                                      AS req_count,
        SUM(CASE WHEN status_code BETWEEN 200 AND 299 THEN 1 ELSE 0 END) AS suc_count,
        SUM(l.input_tokens)                                           AS inp,
        SUM(l.output_tokens)                                          AS outp,
        SUM(CAST(l.total_cost_usd AS REAL))                          AS cost,
        SUM(l.latency_ms)                                             AS lat_sum
    FROM proxy_request_logs l
    LEFT JOIN providers p ON l.provider_id = p.id AND l.app_type = p.app_type
    WHERE l.created_at >= @startTs AND l.created_at <= @endTs
    GROUP BY l.provider_id, l.app_type

    UNION ALL

    SELECT
        r.provider_id,
        COALESCE(p.name, r.provider_id)                              AS provider_name,
        r.app_type,
        SUM(r.request_count)                                          AS req_count,
        SUM(r.success_count)                                          AS suc_count,
        SUM(r.input_tokens)                                           AS inp,
        SUM(r.output_tokens)                                          AS outp,
        SUM(CAST(r.total_cost_usd AS REAL))                          AS cost,
        SUM(CAST(r.avg_latency_ms AS REAL) * r.request_count)        AS lat_sum
    FROM usage_daily_rollups r
    LEFT JOIN providers p ON r.provider_id = p.id AND r.app_type = p.app_type
    WHERE r.date >= @startDate AND r.date < @rollupCutoff
    GROUP BY r.provider_id, r.app_type
)
GROUP BY provider_id, app_type
ORDER BY total_cost DESC";
        cmd.Parameters.AddWithValue("@startTs", startTs);
        cmd.Parameters.AddWithValue("@endTs", endTs);
        cmd.Parameters.AddWithValue("@startDate", startDate);
        cmd.Parameters.AddWithValue("@rollupCutoff", rollupCutoff);

        var stats = new List<ProviderStats>();
        using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            stats.Add(new ProviderStats
            {
                ProviderId = r.GetString(0),
                ProviderName = r.IsDBNull(1) ? r.GetString(0) : r.GetString(1),
                AppType = r.GetString(2),
                RequestCount = r.GetInt64(3),
                SuccessCount = r.GetInt64(4),
                InputTokens = r.GetInt64(5),
                OutputTokens = r.GetInt64(6),
                TotalCostUsd = r.GetDouble(7),
                AvgLatencyMs = r.IsDBNull(8) ? 0 : r.GetDouble(8)
            });
        }
        return stats;
    }

    // ─────────────────────────────────────────────────────────
    //  Model stats
    // ─────────────────────────────────────────────────────────
    public async Task<List<ModelStats>> GetModelStatsAsync(TimeRange range)
    {
        if (!IsAvailable) return [];

        var startTs = ToUnixSeconds(range.Start);
        var endTs = ToUnixSeconds(range.End);
        var startDate = range.Start.ToString("yyyy-MM-dd");
        var rollupCutoff = DateTime.Today.ToString("yyyy-MM-dd");

        using var conn = CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
SELECT
    model,
    SUM(req_count),
    SUM(suc_count),
    SUM(inp),
    SUM(outp),
    SUM(cread),
    SUM(cost)
FROM (
    SELECT
        model,
        COUNT(*)                                                      AS req_count,
        SUM(CASE WHEN status_code BETWEEN 200 AND 299 THEN 1 ELSE 0 END) AS suc_count,
        SUM(input_tokens)                                             AS inp,
        SUM(output_tokens)                                            AS outp,
        SUM(cache_read_tokens)                                        AS cread,
        SUM(CAST(total_cost_usd AS REAL))                            AS cost
    FROM proxy_request_logs
    WHERE created_at >= @startTs AND created_at <= @endTs
    GROUP BY model

    UNION ALL

    SELECT
        model,
        SUM(request_count)                                            AS req_count,
        SUM(success_count)                                            AS suc_count,
        SUM(input_tokens)                                             AS inp,
        SUM(output_tokens)                                            AS outp,
        SUM(cache_read_tokens)                                        AS cread,
        SUM(CAST(total_cost_usd AS REAL))                            AS cost
    FROM usage_daily_rollups
    WHERE date >= @startDate AND date < @rollupCutoff
    GROUP BY model
)
GROUP BY model
ORDER BY cost DESC";
        cmd.Parameters.AddWithValue("@startTs", startTs);
        cmd.Parameters.AddWithValue("@endTs", endTs);
        cmd.Parameters.AddWithValue("@startDate", startDate);
        cmd.Parameters.AddWithValue("@rollupCutoff", rollupCutoff);

        var stats = new List<ModelStats>();
        using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            stats.Add(new ModelStats
            {
                Model = r.GetString(0),
                RequestCount = r.GetInt64(1),
                SuccessCount = r.GetInt64(2),
                InputTokens = r.GetInt64(3),
                OutputTokens = r.GetInt64(4),
                CacheReadTokens = r.GetInt64(5),
                TotalCostUsd = r.GetDouble(6)
            });
        }
        return stats;
    }

    // ─────────────────────────────────────────────────────────
    //  Schema / diagnostic helper
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// Returns (requestCount, costSum, rawCostSample) for the given range.
    /// costSum tries three column expressions in order until one returns > 0.
    /// rawCostSample is the raw TEXT value of the first row's cost column.
    /// </summary>
    public async Task<(long Count, double Cost, string RawSample)> DiagnosticAsync(TimeRange range)
    {
        if (!IsAvailable) return (0, 0, "db missing");

        var startTs = ToUnixSeconds(range.Start);
        var endTs   = ToUnixSeconds(range.End);

        using var conn = CreateConnection();

        // 1. Count rows
        using var countCmd = conn.CreateCommand();
        countCmd.CommandText = "SELECT COUNT(*) FROM proxy_request_logs WHERE created_at >= @s AND created_at <= @e";
        countCmd.Parameters.AddWithValue("@s", startTs);
        countCmd.Parameters.AddWithValue("@e", endTs);
        long count = (long)(await countCmd.ExecuteScalarAsync() ?? 0L);

        // 2. Raw cost value from first row
        string rawSample = "no rows";
        using var sampleCmd = conn.CreateCommand();
        sampleCmd.CommandText = "SELECT total_cost_usd FROM proxy_request_logs WHERE created_at >= @s AND created_at <= @e ORDER BY created_at DESC LIMIT 1";
        sampleCmd.Parameters.AddWithValue("@s", startTs);
        sampleCmd.Parameters.AddWithValue("@e", endTs);
        var scalar = await sampleCmd.ExecuteScalarAsync();
        rawSample = scalar is null ? "NULL" : $"\"{scalar}\" (type={scalar.GetType().Name})";

        // 3. Try SUM three ways
        double cost = 0;
        foreach (var expr in new[]
        {
            "SUM(CAST(total_cost_usd AS REAL))",
            "SUM(CASE WHEN total_cost_usd IS NOT NULL AND total_cost_usd != '' THEN CAST(total_cost_usd AS REAL) ELSE 0 END)",
            "SUM(total_cost_usd)"   // if it's actually a REAL column
        })
        {
            using var costCmd = conn.CreateCommand();
            costCmd.CommandText = $"SELECT {expr} FROM proxy_request_logs WHERE created_at >= @s AND created_at <= @e";
            costCmd.Parameters.AddWithValue("@s", startTs);
            costCmd.Parameters.AddWithValue("@e", endTs);
            try
            {
                var v = await costCmd.ExecuteScalarAsync();
                if (v is not null && v is not DBNull)
                {
                    cost = Convert.ToDouble(v);
                    if (cost > 0) break;
                }
            }
            catch { /* column mismatch etc. */ }
        }

        return (count, cost, rawSample);
    }

    // ─────────────────────────────────────────────────────────
    //  Deduplication helper
    // ─────────────────────────────────────────────────────────
    public async Task<HashSet<string>> GetRequestIdsAsync(TimeRange range)
    {
        if (!IsAvailable) return [];

        var startTs = ToUnixSeconds(range.Start);
        var endTs = ToUnixSeconds(range.End);

        using var conn = CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT request_id FROM proxy_request_logs WHERE created_at >= @s AND created_at <= @e";
        cmd.Parameters.AddWithValue("@s", startTs);
        cmd.Parameters.AddWithValue("@e", endTs);

        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync()) ids.Add(r.GetString(0));
        return ids;
    }

    // ─────────────────────────────────────────────────────────
    //  Time-series (for chart)
    // ─────────────────────────────────────────────────────────
    public async Task<List<TimeSeriesPoint>> GetTimeSeriesAsync(TimeRange range)
    {
        if (!IsAvailable) return [];

        var startTs  = ToUnixSeconds(range.Start);
        var endTs    = ToUnixSeconds(range.End);
        var spanDays = (range.End - range.Start).TotalDays;

        // ≤1 day  → 15-min buckets  (keeps today's data close to real request time)
        // ≤7 days → hourly buckets
        // else    → daily buckets
        var bucketExpr = spanDays <= 1
            ? @"strftime('%Y-%m-%dT%H:', datetime(created_at, 'unixepoch', 'localtime')) ||
               printf('%02d', (cast(strftime('%M', datetime(created_at, 'unixepoch', 'localtime')) AS INTEGER) / 15) * 15) ||
               ':00'"
            : spanDays <= 7
                ? "strftime('%Y-%m-%dT%H:00:00', datetime(created_at, 'unixepoch', 'localtime'))"
                : "strftime('%Y-%m-%dT00:00:00', datetime(created_at, 'unixepoch', 'localtime'))";

        using var conn = CreateConnection();
        using var cmd  = conn.CreateCommand();
        cmd.CommandText = $@"
SELECT
    {bucketExpr}                                                                     AS period,
    COALESCE(SUM(input_tokens),         0)                                           AS inp,
    COALESCE(SUM(output_tokens),        0)                                           AS outp,
    COALESCE(SUM(cache_read_tokens),    0)                                           AS cread,
    COALESCE(SUM(cache_creation_tokens),0)                                           AS cwrite,
    COALESCE(SUM(CASE WHEN total_cost_usd IS NOT NULL AND total_cost_usd != ''
                      THEN CAST(total_cost_usd AS REAL) ELSE 0 END), 0)             AS cost
FROM proxy_request_logs
WHERE created_at >= @start AND created_at <= @end
GROUP BY period
ORDER BY period";
        cmd.Parameters.AddWithValue("@start", startTs);
        cmd.Parameters.AddWithValue("@end",   endTs);

        var points = new List<TimeSeriesPoint>();
        using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            if (r.IsDBNull(0)) continue;
            if (!DateTime.TryParse(r.GetString(0), out var dt)) continue;
            points.Add(new TimeSeriesPoint
            {
                Time                = dt,
                InputTokens         = r.GetInt64(1),
                OutputTokens        = r.GetInt64(2),
                CacheReadTokens     = r.GetInt64(3),
                CacheCreationTokens = r.GetInt64(4),
                CostUsd             = r.GetDouble(5),
            });
        }
        return points;
    }

    private static long ToUnixSeconds(DateTime dt) =>
        new DateTimeOffset(dt, TimeZoneInfo.Local.GetUtcOffset(dt)).ToUnixTimeSeconds();
}
