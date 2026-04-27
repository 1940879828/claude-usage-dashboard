# Claude Usage Dashboard

> A Windows desktop app for monitoring Claude API usage, token costs, cache statistics, and more — in real time.

![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet)
![Platform](https://img.shields.io/badge/platform-Windows-0078D4?logo=windows)
![WPF](https://img.shields.io/badge/UI-WPF-68217A)
![License](https://img.shields.io/badge/license-MIT-green)

---

## Screenshots

![Claude Usage Dashboard](docs/screenshot.png)

---

## Features

- **Dashboard** — at-a-glance summary of requests, total cost, token counts, cache hit rate, success rate, and average latency
- **Request Logs** — paginated log of every API call with model, status, latency, and cost
- **Provider Stats** — usage and cost breakdown per provider (Claude, Codex, Gemini…)
- **Model Stats** — per-model request count, token usage, cache hits, total and per-request cost
- **Cost Pricing** — configure per-model token prices (input / output / cache hit / cache creation per 1M tokens); persisted locally
- **Time range filter** — Today / 7 days / 30 days / custom date range
- **Auto refresh** — data reloads every 30 seconds in the background
- **Always-on-top** — optional pin mode for keeping the window visible while you work
- **Dark theme** — native dark UI, no system theme dependency

---

## Data Sources

The app reads from two local sources — no cloud, no account required:

| Source | Path | What it contains |
|---|---|---|
| [cc-switch](https://github.com/cc-switch/cc-switch) proxy DB | `~/.cc-switch/cc-switch.db` | Full request logs with token counts and pre-calculated costs |
| Claude session files | `~/.claude/projects/**/*.jsonl` | Local Claude Code session history |

The SQLite database is read-only — the app never modifies it.

---

## Requirements

- Windows 10 / 11 (x64)
- [.NET 9 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/9.0)
- [cc-switch](https://github.com/cc-switch/cc-switch) running locally (to populate the database)

---

## Installation

### Option A — Download release

1. Go to [Releases](../../releases) and download the latest `.zip`
2. Extract and run `ClaudeStats.exe`

> **Windows SmartScreen warning** — Because the app is not commercially code-signed, Windows may show
> "Windows protected your PC". Click **More info → Run anyway** to proceed.
> This is normal for open-source apps without a paid certificate.

### Option B — Build from source

```bash
git clone https://github.com/your-username/claude-usage-dashboard.git
cd claude-usage-dashboard
dotnet build ClaudeStats/ClaudeStats.csproj -c Release
```

The output is at `ClaudeStats/bin/Release/net9.0-windows/`.

---

## Configuration

### Cost Pricing

Click the **成本定价** tab to configure per-model token prices. On first launch the app seeds a default price table for common Claude models:

| Model | Input $/1M | Output $/1M | Cache Hit $/1M | Cache Creation $/1M |
|---|---|---|---|---|
| claude-haiku-4-5 | $0.80 | $4.00 | $0.08 | $1.00 |
| claude-3-5-haiku-20241022 | $0.80 | $4.00 | $0.08 | $1.00 |
| claude-sonnet-4-6 | $3.00 | $15.00 | $0.30 | $3.75 |
| claude-3-5-sonnet-20241022 | $3.00 | $15.00 | $0.30 | $3.75 |
| claude-opus-4-6 | $15.00 | $75.00 | $1.50 | $18.75 |

Pricing config is saved to `%APPDATA%\ClaudeStats\pricing.json`.

---

## Tech Stack

| Layer | Technology |
|---|---|
| Language | C# 13 / .NET 9 |
| UI framework | WPF (Windows Presentation Foundation) |
| Architecture | MVVM via [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) |
| Database | SQLite via [Microsoft.Data.Sqlite](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/) |
| Charts | [OxyPlot.Wpf](https://oxyplot.github.io/) |
| Config storage | System.Text.Json → local JSON file |

---

## Project Structure

```
ClaudeStats/
├── Models/          # Data transfer objects (ModelStats, UsageRecord, PricingConfig…)
├── ViewModels/      # MVVM ViewModels (Dashboard, ModelStats, ModelPricing…)
├── Views/           # WPF UserControls (XAML)
├── Services/        # Data access (SqliteDataSource, JsonlDataSource, PricingService)
├── Converters/      # Value converters (cost, token, visibility…)
└── Resources/       # Styles.xaml — dark theme palette and control styles
```

---

## Contributing

Issues and pull requests are welcome. Please open an issue first for significant changes.

---

## License

[MIT](LICENSE)
