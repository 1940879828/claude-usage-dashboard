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

        // Chart — fill in zero buckets so lines span the full range
        var pts = await _svc.GetTimeSeriesAsync(range);
        ChartModel = BuildChart(FillGaps(pts, range), range);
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

        // X axis format matches bucket granularity:
        //   ≤1 day  → 15-min buckets → "HH:mm"
        //   ≤7 days → hourly buckets → "MM/dd HH:mm"
        //   else    → daily buckets  → "MM/dd"
        var xFmt = spanDays <= 1 ? "HH:mm"
                 : spanDays <= 7 ? "MM/dd HH:mm"
                 : "MM/dd";

        // For today view: pin X axis to 00:00 – 24:00 so empty early hours are visible
        var isToday = spanDays <= 1;
        var xAxisDay = isToday ? range.Start.Date : range.Start;   // midnight of the day

        var xAxis = new DateTimeAxis
        {
            Position           = AxisPosition.Bottom,
            StringFormat       = xFmt,
            TextColor          = clrText,
            TicklineColor      = OxyColors.Transparent,
            AxislineColor      = clrBorder,
            MajorGridlineStyle = LineStyle.Solid,
            MajorGridlineColor = clrGrid,
            MinorGridlineStyle = LineStyle.None,
            IntervalLength     = 60,
        };
        if (isToday)
        {
            xAxis.Minimum = DateTimeAxis.ToDouble(xAxisDay);
            xAxis.Maximum = DateTimeAxis.ToDouble(xAxisDay.AddDays(1));
        }
        model.Axes.Add(xAxis);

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

    // ── Gap filling ───────────────────────────────────────────
    /// <summary>
    /// Generates every expected bucket timestamp for the range and fills
    /// missing ones with zero-value points, so chart lines span the full axis.
    /// </summary>
    private static List<TimeSeriesPoint> FillGaps(List<TimeSeriesPoint> points, TimeRange range)
    {
        var spanDays = (range.End - range.Start).TotalDays;

        // Bucket size mirrors SqliteDataSource.GetTimeSeriesAsync
        var bucket = spanDays <= 1 ? TimeSpan.FromMinutes(15)
                   : spanDays <= 7 ? TimeSpan.FromHours(1)
                   : TimeSpan.FromDays(1);

        // For today, always start at midnight; otherwise start at range.Start.Date
        var slotStart = range.Start.Date;
        var slotEnd   = spanDays <= 1
            ? slotStart.AddDays(1)                   // 00:00 → 24:00
            : range.End.Date.Add(bucket);            // include last day's first bucket

        // Index actual points by their truncated bucket time
        var lookup = points.ToDictionary(
            p => TruncateToBucket(p.Time, bucket),
            p => p);

        var result = new List<TimeSeriesPoint>();
        for (var t = slotStart; t < slotEnd; t += bucket)
        {
            result.Add(lookup.TryGetValue(t, out var pt)
                ? pt
                : new TimeSeriesPoint { Time = t });  // all tokens/cost default to 0
        }
        return result;
    }

    private static DateTime TruncateToBucket(DateTime dt, TimeSpan bucket)
    {
        // Round DOWN to the nearest bucket boundary (works for 15-min, 1-hour, 1-day)
        var ticks = dt.Ticks / bucket.Ticks * bucket.Ticks;
        return new DateTime(ticks, DateTimeKind.Unspecified);
    }
}
