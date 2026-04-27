namespace ClaudeStats.Models;

public class ModelPricing
{
    public string ModelId            { get; set; } = string.Empty;
    public string DisplayName        { get; set; } = string.Empty;
    public double InputPer1M         { get; set; }
    public double OutputPer1M        { get; set; }
    public double CacheHitPer1M      { get; set; }
    public double CacheCreationPer1M { get; set; }
}
