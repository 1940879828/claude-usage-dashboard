using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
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
        if (model is null || model.Series.Count == 0) { HideTracker(); return; }

        // ── Coordinate spaces ─────────────────────────────────
        // posChart  : position in PlotView/OxyPlot coordinate space
        //             → used for InverseTransform / PlotArea boundary check
        // posCanvas : position in TrackCanvas coordinate space
        //             → used for drawing on the Canvas and for TrackOverlay.Margin
        // origin    : TrendChart's (0,0) expressed in TrackCanvas coordinates
        //             = TrendChart.Margin.Left / Top (approx 8, 4)
        var posChart  = e.GetPosition(TrendChart);
        var posCanvas = e.GetPosition(TrackCanvas);
        var origin    = TrendChart.TranslatePoint(new Point(0, 0), TrackCanvas);

        var xAxis = model.Axes.OfType<DateTimeAxis>().FirstOrDefault();
        if (xAxis is null) { HideTracker(); return; }

        // Only show inside the actual plot area (OxyPlot coords)
        var pa = model.PlotArea;
        if (posChart.X < pa.Left || posChart.X > pa.Right ||
            posChart.Y < pa.Top  || posChart.Y > pa.Bottom)
        { HideTracker(); return; }

        var dataX = xAxis.InverseTransform(posChart.X);
        var dt    = DateTime.FromOADate(dataX);

        // ── Vertical white line (Canvas coords) ───────────────
        TrackCanvas.Children.Clear();

        var vLine = new Line
        {
            X1 = posCanvas.X,
            Y1 = pa.Top    + origin.Y,
            X2 = posCanvas.X,
            Y2 = pa.Bottom + origin.Y,
            Stroke          = new SolidColorBrush(Color.FromArgb(140, 255, 255, 255)),
            StrokeThickness = 1,
        };
        TrackCanvas.Children.Add(vLine);

        // ── Tooltip text + intersection dots ──────────────────
        var timeFmt = (xAxis.StringFormat ?? "MM/dd").Contains("HH") ? "MM/dd HH:mm" : "yyyy/MM/dd";
        var sb      = new StringBuilder();
        sb.AppendLine(dt.ToString(timeFmt));

        foreach (var series in model.Series.OfType<LineSeries>())
        {
            if (series.Points.Count == 0) continue;

            // Interpolate Y at cursor X so the dot sits exactly on the line
            var interpY = InterpolateY(series, dataX);

            var val = series.YAxisKey == "usd"
                ? $"${interpY:F4}"
                : interpY >= 1000 ? $"{interpY / 1000.0:F1}K" : interpY.ToString("F0");
            sb.AppendLine($"{series.Title}: {val}");

            var yAxis = model.Axes.FirstOrDefault(a => a.Key == series.YAxisKey) as LinearAxis;
            if (yAxis is null) continue;

            // Convert OxyPlot Y (PlotView space) → Canvas space
            var screenY  = yAxis.Transform(interpY);   // relative to PlotView origin
            double dotY  = screenY + origin.Y;          // relative to Canvas origin

            if (dotY < pa.Top + origin.Y || dotY > pa.Bottom + origin.Y) continue;

            var c = series.Color;
            var dot = new Ellipse
            {
                Width           = 8,
                Height          = 8,
                Fill            = new SolidColorBrush(Color.FromArgb(c.A, c.R, c.G, c.B)),
                Stroke          = Brushes.White,
                StrokeThickness = 1.5,
            };
            Canvas.SetLeft(dot, posCanvas.X - 4);
            Canvas.SetTop(dot,  dotY - 4);
            TrackCanvas.Children.Add(dot);
        }

        // ── Overlay tooltip (Canvas / Grid coords) ────────────
        TrackText.Text = sb.ToString().TrimEnd();
        TrackOverlay.Visibility = Visibility.Visible;

        var tipW = TrackOverlay.ActualWidth > 0 ? TrackOverlay.ActualWidth : 160;
        var left = posCanvas.X + 14;
        if (left + tipW > TrackCanvas.ActualWidth - 8) left = posCanvas.X - tipW - 14;
        TrackOverlay.Margin = new Thickness(
            Math.Max(0, left),
            Math.Max(0, posCanvas.Y - 10),
            0, 0);
    }

    private void TrendChart_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        => HideTracker();

    private void HideTracker()
    {
        TrackOverlay.Visibility = Visibility.Collapsed;
        TrackCanvas.Children.Clear();
    }

    /// <summary>
    /// Linear interpolation of Y at <paramref name="dataX"/> along the series line.
    /// </summary>
    private static double InterpolateY(LineSeries series, double dataX)
    {
        var pts = series.Points;
        if (dataX <= pts[0].X)             return pts[0].Y;
        if (dataX >= pts[pts.Count - 1].X) return pts[pts.Count - 1].Y;

        // Binary search for left neighbour
        int lo = 0, hi = pts.Count - 1;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) / 2;
            if (pts[mid].X <= dataX) lo = mid;
            else                     hi = mid;
        }

        var left  = pts[lo];
        var right = pts[hi];
        if (right.X == left.X) return left.Y;

        var t = (dataX - left.X) / (right.X - left.X);
        return left.Y + t * (right.Y - left.Y);
    }
}
