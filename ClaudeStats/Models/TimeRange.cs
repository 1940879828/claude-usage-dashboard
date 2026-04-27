namespace ClaudeStats.Models;

public enum TimeRangeType { Today, Yesterday, Last7Days, Last30Days, ThisMonth, Custom }

public class TimeRange
{
    public TimeRangeType Type { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public string Label { get; set; } = string.Empty;

    public static TimeRange Today() => new()
    {
        Type = TimeRangeType.Today,
        Start = DateTime.Today,
        End = DateTime.Today.AddDays(1).AddTicks(-1),
        Label = "今天"
    };

    public static TimeRange Yesterday() => new()
    {
        Type = TimeRangeType.Yesterday,
        Start = DateTime.Today.AddDays(-1),
        End = DateTime.Today.AddTicks(-1),
        Label = "昨天"
    };

    public static TimeRange Last7Days() => new()
    {
        Type = TimeRangeType.Last7Days,
        Start = DateTime.Today.AddDays(-6),
        End = DateTime.Today.AddDays(1).AddTicks(-1),
        Label = "最近7天"
    };

    public static TimeRange Last30Days() => new()
    {
        Type = TimeRangeType.Last30Days,
        Start = DateTime.Today.AddDays(-29),
        End = DateTime.Today.AddDays(1).AddTicks(-1),
        Label = "最近30天"
    };

    public static TimeRange ThisMonth() => new()
    {
        Type = TimeRangeType.ThisMonth,
        Start = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1),
        End = DateTime.Today.AddDays(1).AddTicks(-1),
        Label = "本月"
    };

    public static TimeRange Custom(DateTime start, DateTime end) => new()
    {
        Type = TimeRangeType.Custom,
        Start = start.Date,
        End = end.Date.AddDays(1).AddTicks(-1),
        Label = $"{start:MM/dd} - {end:MM/dd}"
    };

    public override string ToString() => Label;
}
