using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace ClaudeStats.Converters;

[ValueConversion(typeof(int), typeof(Brush))]
public class StatusCodeToBrushConverter : IValueConverter
{
    private static readonly Brush Green = new SolidColorBrush(Color.FromRgb(63, 185, 80));
    private static readonly Brush Red   = new SolidColorBrush(Color.FromRgb(248, 81, 73));
    private static readonly Brush Gray  = new SolidColorBrush(Color.FromRgb(139, 148, 158));

    static StatusCodeToBrushConverter()
    {
        Green.Freeze(); Red.Freeze(); Gray.Freeze();
    }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is int code)
            return code is >= 200 and < 300 ? Green : code > 0 ? Red : Gray;
        return Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

[ValueConversion(typeof(bool), typeof(Brush))]
public class BoolToBrushConverter : IValueConverter
{
    public Brush TrueBrush  { get; set; } = new SolidColorBrush(Colors.LimeGreen);
    public Brush FalseBrush { get; set; } = new SolidColorBrush(Colors.OrangeRed);

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true ? TrueBrush : FalseBrush;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
