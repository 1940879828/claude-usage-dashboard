namespace ClaudeStats.Models;

public class UsageRecord
{
    public string RequestId { get; set; } = string.Empty;
    public string ProviderId { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string AppType { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public long InputTokens { get; set; }
    public long OutputTokens { get; set; }
    public long CacheReadTokens { get; set; }
    public long CacheCreationTokens { get; set; }
    public double TotalCostUsd { get; set; }
    public int LatencyMs { get; set; }
    public int StatusCode { get; set; }
    public string? ErrorMessage { get; set; }
    public string? SessionId { get; set; }
    public bool IsStreaming { get; set; }
    public DateTime CreatedAt { get; set; }
    public string DataSource { get; set; } = string.Empty;

    public bool IsSuccess => StatusCode >= 200 && StatusCode < 300;
    public long TotalTokens => InputTokens + OutputTokens;
}
