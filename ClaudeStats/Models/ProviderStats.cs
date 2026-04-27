namespace ClaudeStats.Models;

public class ProviderStats
{
    public string ProviderId { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string AppType { get; set; } = string.Empty;
    public long RequestCount { get; set; }
    public long SuccessCount { get; set; }
    public long InputTokens { get; set; }
    public long OutputTokens { get; set; }
    public double TotalCostUsd { get; set; }
    public double AvgLatencyMs { get; set; }

    public double SuccessRate => RequestCount > 0 ? (double)SuccessCount / RequestCount * 100 : 0;
    public long TotalTokens => InputTokens + OutputTokens;
}
