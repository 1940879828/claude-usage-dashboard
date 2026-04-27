using System.Text.Json;
using ClaudeStats.Models;

namespace ClaudeStats.Services;

public class JsonlDataSource
{
    private readonly string _projectsRoot;

    public JsonlDataSource()
    {
        _projectsRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".claude", "projects");
    }

    public bool IsAvailable => Directory.Exists(_projectsRoot);

    /// <summary>
    /// Scan all JSONL files, return records in range that are NOT already in cc-switch.db
    /// </summary>
    public async Task<List<UsageRecord>> GetRecordsAsync(TimeRange range, HashSet<string> existingIds)
    {
        if (!IsAvailable) return [];

        var startTs = ToUnixSeconds(range.Start);
        var endTs   = ToUnixSeconds(range.End);

        string[] files;
        try { files = Directory.GetFiles(_projectsRoot, "*.jsonl", SearchOption.AllDirectories); }
        catch { return []; }

        var records = new List<UsageRecord>();

        foreach (var file in files)
        {
            // Quick check: skip files not modified in range (rough filter)
            try
            {
                var lastWrite = new FileInfo(file).LastWriteTimeUtc;
                if (lastWrite < range.Start.ToUniversalTime().AddDays(-1)) continue;
            }
            catch { continue; }

            try
            {
                var lines = await File.ReadAllLinesAsync(file);
                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var rec = ParseLine(line);
                    if (rec is null) continue;

                    var ts = ToUnixSeconds(rec.CreatedAt);
                    if (ts < startTs || ts > endTs) continue;
                    if (existingIds.Contains(rec.RequestId)) continue;

                    records.Add(rec);
                }
            }
            catch { /* skip unreadable files */ }
        }

        return records;
    }

    private static UsageRecord? ParseLine(string line)
    {
        try
        {
            using var doc = JsonDocument.Parse(line);
            var root = doc.RootElement;

            if (!root.TryGetProperty("message", out var message)) return null;

            // Must have a completed stop_reason
            if (!message.TryGetProperty("stop_reason", out var stopReason)) return null;
            if (stopReason.ValueKind == JsonValueKind.Null) return null;

            if (!message.TryGetProperty("id", out var msgId)) return null;
            var requestId = "session:" + msgId.GetString();

            // Parse usage
            long inputTokens = 0, outputTokens = 0, cacheRead = 0, cacheCreate = 0;
            if (message.TryGetProperty("usage", out var usage))
            {
                inputTokens  = GetLong(usage, "input_tokens");
                outputTokens = GetLong(usage, "output_tokens");
                cacheRead    = GetLong(usage, "cache_read_input_tokens");
                cacheCreate  = GetLong(usage, "cache_creation_input_tokens");
            }

            var model     = GetString(message, "model") ?? "unknown";
            var sessionId = GetString(root, "sessionId");

            // Parse timestamp
            var createdAt = DateTime.UtcNow;
            if (root.TryGetProperty("timestamp", out var tsEl) &&
                tsEl.ValueKind == JsonValueKind.String)
            {
                DateTime.TryParse(tsEl.GetString(),
                    null,
                    System.Globalization.DateTimeStyles.RoundtripKind,
                    out createdAt);
            }

            return new UsageRecord
            {
                RequestId          = requestId,
                ProviderId         = "session_log",
                ProviderName       = "Session Log",
                AppType            = "claude",
                Model              = model,
                InputTokens        = inputTokens,
                OutputTokens       = outputTokens,
                CacheReadTokens    = cacheRead,
                CacheCreationTokens = cacheCreate,
                TotalCostUsd       = 0,
                LatencyMs          = 0,
                StatusCode         = 200,
                SessionId          = sessionId,
                CreatedAt          = createdAt.ToLocalTime(),
                DataSource         = "session_log"
            };
        }
        catch { return null; }
    }

    private static long GetLong(JsonElement el, string key) =>
        el.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt64() : 0;

    private static string? GetString(JsonElement el, string key) =>
        el.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static long ToUnixSeconds(DateTime dt) =>
        new DateTimeOffset(dt.Kind == DateTimeKind.Utc ? dt : dt.ToUniversalTime()).ToUnixTimeSeconds();
}
