using System.IO;
using System.Text.Json;
using ClaudeStats.Models;

namespace ClaudeStats.Services;

public class PricingService
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ClaudeStats", "pricing.json");

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public async Task<PricingConfig> LoadAsync()
    {
        if (!File.Exists(FilePath))
        {
            var def = CreateDefault();
            await SaveAsync(def);
            return def;
        }

        try
        {
            var json = await File.ReadAllTextAsync(FilePath);
            return JsonSerializer.Deserialize<PricingConfig>(json, JsonOpts) ?? CreateDefault();
        }
        catch
        {
            return CreateDefault();
        }
    }

    public async Task SaveAsync(PricingConfig config)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        var json = JsonSerializer.Serialize(config, JsonOpts);
        await File.WriteAllTextAsync(FilePath, json);
    }

    public static PricingConfig CreateDefault() => new()
    {
        AppBillingDefaults =
        [
            new() { App = "Claude", DefaultMultiplier = 1.0, BillingMode = "返回模型" },
            new() { App = "Codex",  DefaultMultiplier = 1.0, BillingMode = "返回模型" },
            new() { App = "Gemini", DefaultMultiplier = 1.0, BillingMode = "返回模型" },
        ],
        ModelPricings =
        [
            new() { ModelId = "claude-haiku-4-5",            DisplayName = "Claude Haiku 4.5",    InputPer1M = 0.80,  OutputPer1M = 4.00,  CacheHitPer1M = 0.08, CacheCreationPer1M = 1.00  },
            new() { ModelId = "claude-3-5-haiku-20241022",   DisplayName = "Claude 3.5 Haiku",    InputPer1M = 0.80,  OutputPer1M = 4.00,  CacheHitPer1M = 0.08, CacheCreationPer1M = 1.00  },
            new() { ModelId = "claude-sonnet-4-6",           DisplayName = "Claude Sonnet 4.6",   InputPer1M = 3.00,  OutputPer1M = 15.00, CacheHitPer1M = 0.30, CacheCreationPer1M = 3.75  },
            new() { ModelId = "claude-3-5-sonnet-20241022",  DisplayName = "Claude 3.5 Sonnet",   InputPer1M = 3.00,  OutputPer1M = 15.00, CacheHitPer1M = 0.30, CacheCreationPer1M = 3.75  },
            new() { ModelId = "claude-3-7-sonnet-20250219",  DisplayName = "Claude 3.7 Sonnet",   InputPer1M = 3.00,  OutputPer1M = 15.00, CacheHitPer1M = 0.30, CacheCreationPer1M = 3.75  },
            new() { ModelId = "claude-opus-4-6",             DisplayName = "Claude Opus 4.6",     InputPer1M = 15.00, OutputPer1M = 75.00, CacheHitPer1M = 1.50, CacheCreationPer1M = 18.75 },
            new() { ModelId = "claude-3-opus-20240229",      DisplayName = "Claude 3 Opus",       InputPer1M = 15.00, OutputPer1M = 75.00, CacheHitPer1M = 1.50, CacheCreationPer1M = 18.75 },
        ]
    };
}
