using ClaudeStats.Models;

namespace ClaudeStats.Services;

public class DataService
{
    private readonly SqliteDataSource _sqlite = new();
    private readonly JsonlDataSource  _jsonl  = new();

    public bool HasSqliteData => _sqlite.IsAvailable;
    public bool HasJsonlData  => _jsonl.IsAvailable;

    public string StatusInfo =>
        $"cc-switch.db: {(_sqlite.IsAvailable ? "✓" : "✗")}  JSONL: {(_jsonl.IsAvailable ? "✓" : "✗")}";

    // ─── Summary ─────────────────────────────────────────────
    public async Task<SummaryStats> GetSummaryAsync(TimeRange range)
    {
        // Only use cc-switch.db — JSONL is intentionally excluded to avoid
        // double-counting (its request_id format doesn't match cc-switch's).
        return await _sqlite.GetSummaryAsync(range);
    }

    // ─── Logs ─────────────────────────────────────────────────
    public async Task<List<UsageRecord>> GetLogsAsync(TimeRange range, int page, int pageSize)
        => await _sqlite.GetLogsAsync(range, page, pageSize);

    // ─── Provider stats ───────────────────────────────────────
    public async Task<List<ProviderStats>> GetProviderStatsAsync(TimeRange range)
        => await _sqlite.GetProviderStatsAsync(range);

    // ─── Model stats ──────────────────────────────────────────
    public async Task<List<ModelStats>> GetModelStatsAsync(TimeRange range)
        => await _sqlite.GetModelStatsAsync(range);

    // ─── Time series (chart) ──────────────────────────────────
    public Task<List<TimeSeriesPoint>> GetTimeSeriesAsync(TimeRange range)
        => _sqlite.GetTimeSeriesAsync(range);
}
