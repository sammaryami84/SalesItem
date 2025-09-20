using System;
using System.Globalization;
using Microsoft.Maui.Controls;

namespace SalesItem
{
    public class PercentToProgressConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double percent)
                return Math.Min(1.0, Math.Max(0.0, percent / 100.0));
            return 0.0;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}