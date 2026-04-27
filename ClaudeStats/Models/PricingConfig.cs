namespace ClaudeStats.Models;

public class PricingConfig
{
    public List<AppBillingDefault> AppBillingDefaults { get; set; } = [];
    public List<ModelPricing>      ModelPricings      { get; set; } = [];
}
