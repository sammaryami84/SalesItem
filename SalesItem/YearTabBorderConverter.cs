using System;
using System.Globalization;
using Microsoft.Maui.Controls;

namespace SalesItem
{
    public class YearTabBorderConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string selectedYear = value?.ToString();
            string currentYear = parameter?.ToString();

            return selectedYear == currentYear
                ? Color.FromArgb("#8F87F1") // خط سبز زیر تب انتخاب‌شده
                : Colors.Transparent; // بدون خط برای تب‌های دیگر
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}