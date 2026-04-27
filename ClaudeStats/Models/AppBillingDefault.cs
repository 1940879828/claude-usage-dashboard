namespace ClaudeStats.Models;

public class AppBillingDefault
{
    public string App               { get; set; } = string.Empty;
    public double DefaultMultiplier { get; set; } = 1.0;
    public string BillingMode       { get; set; } = "返回模型";
}
