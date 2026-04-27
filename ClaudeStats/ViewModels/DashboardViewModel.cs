using CommunityToolkit.Mvvm.ComponentModel;
using ClaudeStats.Models;
using ClaudeStats.Services;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Legends;
using OxyPlot.Series;

namespace ClaudeStats.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly DataService _svc;

    // ── Summary cards ─────────────────────────────────────────
    [ObservableProperty] private string _requestCount = "—";
    [ObservableProperty] private string _totalCost    = "—";
    [ObservableProperty] private string _inputTokens  = "—";
    [ObservableProperty] private string _outputTokens = "—";
    [ObservableProperty] private string _totalTokens  = "—";
    [ObservableProperty] private string _cacheHitRate = "—";
    [ObservableProperty] private string _successRate  = "—";
    [ObservableProperty] private string _avgLatency   = "—";

    // ── Chart ─────────────────────────────────────────────────
    [ObservableProperty] private PlotModel _chartModel = BuildEmptyChart();

    public DashboardViewModel(DataService svc) => _svc = svc;

    public async Task LoadAsync(TimeRange range)
    {
        // Summary
        var s = await _svc.GetSummaryAsync(range);
        RequestCount = s.RequestCount.ToString("N0");
        TotalCost    = s.TotalCostUsd >= 1 ? $"${s.TotalCostUsd:F2}" : $"${s.TotalCostUsd:F4}";
        InputTokens  = FormatTokens(s.InputTokens);
        OutputTokens = FormatTokens(s.OutputTokens);
        TotalTokens  = FormatTokens(s.TotalTokens);
        CacheHitRate = $"{s.CacheHitRate:F1}%";
        SuccessRate  = $"{s.SuccessRate:F1}%";
        AvgLatency   = s.AvgLatencyMs > 0 ? $"{s.AvgLatencyMs:F0} ms" : "N/A";

        // Chart
        var pts = await _svc.GetTimeSeriesAsync(range);
        ChartModel = BuildChart(pts, range);
    }

    // ── Chart builder ─────────────────────────────────────────
    private static PlotModel BuildEmptyChart()
    {
        var m = new PlotModel { Background = OxyColors.Transparent };
        return m;
    }

    private static PlotModel BuildChart(List<TimeSeriesPoint> points, TimeRange range)
    {
        // Palette
        var clrInput  = OxyColor.Parse("#58A6FF");   // blue
        var clrOutput = OxyColor.Parse("#3FB950");   // green
        var clrCRead  = OxyColor.Parse("#BC8CFF");   // purple
        var clrCWrite = OxyColor.Parse("#FFA657");   // orange
        var clrCost   = OxyColor.Parse("#F78166");   // coral/red
        var clrText   = OxyColor.Parse("#8B949E");
        var clrGrid   = OxyColor.FromArgb(30, 255, 255, 255);
        var clrBorder = OxyColor.Parse("#30363D");

        var model = new PlotModel
        {
            Background          = OxyColors.Transparent,
            PlotAreaBackground  = OxyColors.Transparent,
            TextColor           = clrText,
            PlotAreaBorderColor = clrBorder,
            DefaultFont         = "Segoe UI",
            DefaultFontSize     = 11,
        };

        // Legend (below x-axis)
        model.Legends.Add(new Legend
        {
            LegendPosition    = LegendPosition.BottomCenter,
            LegendPlacement   = LegendPlacement.Outside,
            LegendOrientation = LegendOrientation.Horizontal,
            LegendTextColor   = clrText,
            LegendBackground  = OxyColors.Transparent,
            LegendBorder      = OxyColors.Transparent,
            LegendFontSize    = 11,
            LegendItemSpacing = 16,
        });

        var spanDays = (range.End - range.Start).TotalDays;

        // X axis — DateTime
        model.Axes.Add(new DateTimeAxis
        {
            Position           = AxisPosition.Bottom,
            StringFormat       = spanDays <= 2 ? "HH:mm" : "MM/dd",
            TextColor          = clrText,
            TicklineColor      = OxyColors.Transparent,
            AxislineColor      = clrBorder,
            MajorGridlineStyle = LineStyle.Solid,
            MajorGridlineColor = clrGrid,
            MinorGridlineStyle = LineStyle.None,
            IntervalLength     = 60,
        });

        // Left Y — tokens
        model.Axes.Add(new LinearAxis
        {
            Position           = AxisPosition.Left,
            Key                = "tok",
            TextColor          = clrText,
            TicklineColor      = OxyColors.Transparent,
            AxislineColor      = OxyColors.Transparent,
            MajorGridlineStyle = LineStyle.Solid,
            MajorGridlineColor = clrGrid,
            MinorGridlineStyle = LineStyle.None,
            LabelFormatter     = v => $"{v / 1000.0:F0}K",
            MinimumPadding     = 0.05,
            MaximumPadding     = 0.15,
            Minimum            = 0,
        });

        // Right Y — cost ($)
        model.Axes.Add(new LinearAxis
        {
            Position           = AxisPosition.Right,
            Key                = "usd",
            TextColor          = clrCost,
            TicklineColor      = OxyColors.Transparent,
            AxislineColor      = OxyColors.Transparent,
            MajorGridlineStyle = LineStyle.None,
            MinorGridlineStyle = LineStyle.None,
            LabelFormatter     = v => $"${v:F2}",
            MinimumPadding     = 0.05,
            MaximumPadding     = 0.25,
            Minimum            = 0,
        });

        if (points.Count == 0) return model;

        // Helper
        static DataPoint Dp(TimeSeriesPoint p, double v) =>
            new(DateTimeAxis.ToDouble(p.Time), v);

        LineSeries MakeLine(string title, string yKey, OxyColor color, double thickness = 1.5) =>
            new()
            {
                Title           = title,
                YAxisKey        = yKey,
                Color           = color,
                StrokeThickness = thickness,
                MarkerType      = MarkerType.None,
                LineStyle       = LineStyle.Solid,
                TrackerFormatString = "{0}\n{2:HH:mm}\n{4:N0}",
            };

        var sInput  = MakeLine("输入",     "tok", clrInput);
        var sOutput = MakeLine("输出",     "tok", clrOutput);
        var sCRead  = MakeLine("缓存命中", "tok", clrCRead);
        var sCWrite = MakeLine("缓存创建", "tok", clrCWrite);
        var sCost   = MakeLine("成本",     "usd", clrCost, 2.0);
        sCost.TrackerFormatString = "{0}\n{2:HH:mm}\n${4:F4}";

        foreach (var p in points)
        {
            sInput .Points.Add(Dp(p, p.InputTokens));
            sOutput.Points.Add(Dp(p, p.OutputTokens));
            sCRead .Points.Add(Dp(p, p.CacheReadTokens));
            sCWrite.Points.Add(Dp(p, p.CacheCreationTokens));
            sCost  .Points.Add(Dp(p, p.CostUsd));
        }

        model.Series.Add(sInput);
        model.Series.Add(sOutput);
        model.Series.Add(sCRead);
        model.Series.Add(sCWrite);
        model.Series.Add(sCost);

        return model;
    }

    // ── Helpers ───────────────────────────────────────────────
    private static string FormatTokens(long n) => n switch
    {
        >= 1_000_000_000 => $"{n / 1_000_000_000.0:F2}B",
        >= 1_000_000     => $"{n / 1_000_000.0:F2}M",
        >= 1_000         => $"{n / 1_000.0:F1}K",
        _                => n.ToString("N0")
    };

    private static string FormatAxisTokens(long n) => n switch
    {
        >= 1_000_000 => $"{n / 1_000_000.0:F1}M",
        >= 1_000     => $"{n / 1_000.0:F0}K",
        _            => n.ToString()
    };
}
