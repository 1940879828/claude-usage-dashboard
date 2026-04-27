namespace ClaudeStats.Models;

public class ModelStats
{
    public string Model { get; set; } = string.Empty;
    public long RequestCount { get; set; }
    public long SuccessCount { get; set; }
    public long InputTokens { get; set; }
    public long OutputTokens { get; set; }
    public long CacheReadTokens { get; set; }
    public double TotalCostUsd { get; set; }

    public double SuccessRate => RequestCount > 0 ? (double)SuccessCount / RequestCount * 100 : 0;
    public long TotalTokens => InputTokens + OutputTokens;
    public double CostPerRequest => RequestCount > 0 ? TotalCostUsd / RequestCount : 0;
}
