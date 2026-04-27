using System.Globalization;
using System.Windows.Data;

namespace ClaudeStats.Converters;

[ValueConversion(typeof(double), typeof(string))]
public class CostConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is double d)
            return d >= 1 ? $"${d:F2}" : d > 0 ? $"${d:F4}" : "$0";
        return "$0";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
