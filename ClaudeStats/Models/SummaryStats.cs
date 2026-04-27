namespace ClaudeStats.Models;

public class SummaryStats
{
    public long RequestCount { get; set; }
    public long SuccessCount { get; set; }
    public double TotalCostUsd { get; set; }
    public long InputTokens { get; set; }
    public long OutputTokens { get; set; }
    public long CacheReadTokens { get; set; }
    public long CacheCreationTokens { get; set; }
    public double AvgLatencyMs { get; set; }

    public double SuccessRate => RequestCount > 0 ? (double)SuccessCount / RequestCount * 100 : 0;
    public long TotalTokens => InputTokens + OutputTokens;
    public double CacheHitRate => (InputTokens + CacheReadTokens) > 0
        ? (double)CacheReadTokens / (InputTokens + CacheReadTokens) * 100 : 0;
}
