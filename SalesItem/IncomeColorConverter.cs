using System.Globalization;
using Microsoft.Maui.Graphics;

namespace SalesItem
{
    public class IncomeColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (parameter is string incomeType)
            {
                return incomeType switch
                {
                    "ROM" => Colors.Blue,
                    "RST" => Colors.Orange,
                    "Total" => Colors.Green,
                    _ => Colors.Gray
                };
            }
            return Colors.Gray;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}