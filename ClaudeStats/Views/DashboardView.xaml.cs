using System.Text;
using System.Windows;
using OxyPlot.Axes;
using OxyPlot.Series;

namespace ClaudeStats.Views;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
        TrendChart.MouseMove  += TrendChart_MouseMove;
        TrendChart.MouseLeave += TrendChart_MouseLeave;
    }

    private void TrendChart_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        var model = TrendChart.Model;
        if (model is null || model.Series.Count == 0)
        {
            TrackOverlay.Visibility = Visibility.Collapsed;
            return;
        }

        var pos   = e.GetPosition(TrendChart);
        var xAxis = model.Axes.OfType<DateTimeAxis>().FirstOrDefault();
        if (xAxis is null) { TrackOverlay.Visibility = Visibility.Collapsed; return; }

        // Only show inside the actual plot area
        var pa = model.PlotArea;
        if (pos.X < pa.Left || pos.X > pa.Right || pos.Y < pa.Top || pos.Y > pa.Bottom)
        {
            TrackOverlay.Visibility = Visibility.Collapsed;
            return;
        }

        var dataX = xAxis.InverseTransform(pos.X);
        var dt    = DateTime.FromOADate(dataX);           // OADate is OxyPlot's internal format

        var timeFmt = (xAxis.StringFormat ?? "MM/dd") == "HH:mm" ? "MM/dd HH:mm" : "yyyy/MM/dd";
        var sb      = new StringBuilder();
        sb.AppendLine(dt.ToString(timeFmt));

        foreach (var series in model.Series.OfType<LineSeries>())
        {
            if (series.Points.Count == 0) continue;
            var nearest = series.Points.MinBy(p => Math.Abs(p.X - dataX));
            var val = series.YAxisKey == "usd"
                ? $"${nearest.Y:F4}"
                : nearest.Y >= 1000 ? $"{nearest.Y / 1000.0:F1}K" : nearest.Y.ToString("F0");
            sb.AppendLine($"{series.Title}: {val}");
        }

        TrackText.Text = sb.ToString().TrimEnd();
        TrackOverlay.Visibility = Visibility.Visible;

        // Position tooltip: prefer right of cursor, flip left near edge
        var tipW = TrackOverlay.ActualWidth > 0 ? TrackOverlay.ActualWidth : 160;
        var left = pos.X + 14;
        if (left + tipW > TrendChart.ActualWidth - 8) left = pos.X - tipW - 14;
        TrackOverlay.Margin = new Thickness(Math.Max(0, left), Math.Max(0, pos.Y - 10), 0, 0);
    }

    private void TrendChart_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        => TrackOverlay.Visibility = Visibility.Collapsed;
}
