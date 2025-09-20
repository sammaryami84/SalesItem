using System.Globalization;
using Microsoft.Maui.Graphics;

namespace SalesItem
{
    public class IndexToColorConverter : IValueConverter
    {
        private static readonly List<Color> CustomColors = new()
        {
            Colors.Blue,
            Colors.Green,
            Colors.Orange,
            Colors.Red,
            Colors.Purple,
            Colors.Teal,
            Colors.Brown,
            Colors.Pink,
            Colors.Indigo,
            Colors.Cyan,
            Colors.Lime,
            Colors.Yellow
        };

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int index)
            {
                return CustomColors[index % CustomColors.Count];
            }
            return Colors.Gray;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}