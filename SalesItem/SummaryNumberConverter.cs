using System.Globalization;
namespace SalesItem;
public class SummaryNumberConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is double d)
        {
            if (d >= 1_000_000)
                return $"{d / 1_000_000:F1}M";
            if (d >= 1_000)
                return $"{d / 1_000:F1}K";
            return d.ToString("N0");
        }
        return value?.ToString() ?? "";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}