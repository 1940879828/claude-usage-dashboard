using System.Globalization;
using System.Windows.Data;

namespace ClaudeStats.Converters;

[ValueConversion(typeof(long), typeof(string))]
public class TokenConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is long n) return n switch
        {
            >= 1_000_000_000 => $"{n / 1_000_000_000.0:F2}B",
            >= 1_000_000     => $"{n / 1_000_000.0:F2}M",
            >= 1_000         => $"{n / 1_000.0:F1}K",
            _                => n.ToString("N0")
        };
        return "0";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
