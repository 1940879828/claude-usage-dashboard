namespace ClaudeStats.Models;

public class TimeSeriesPoint
{
    public DateTime Time               { get; set; }
    public long     InputTokens        { get; set; }
    public long     OutputTokens       { get; set; }
    public long     CacheReadTokens    { get; set; }
    public long     CacheCreationTokens { get; set; }
    public double   CostUsd            { get; set; }
}
