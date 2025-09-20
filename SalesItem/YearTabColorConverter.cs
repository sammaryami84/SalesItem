using System;
using System.Globalization;
using Microsoft.Maui.Controls;

namespace SalesItem
{
    public class YearTabColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string selectedYear = value?.ToString();
            string currentYear = parameter?.ToString();

            return selectedYear == currentYear
                ? Color.FromArgb("#8F87F1") // سبز انتخاب‌شده
                : Color.FromArgb("#E5E7EB"); // خاکستری روشن برای غیرفعال
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}