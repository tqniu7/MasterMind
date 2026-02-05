using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace MasterMind.Wpf.Converters
{
    public class SymbolToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null) return Brushes.Transparent;

            char ch = value.ToString().ToLowerInvariant()[0];

            switch (ch)
            {
                case 'r': return Brushes.Red;
                case 'y': return Brushes.Yellow;
                case 'g': return Brushes.Green;
                case 'b': return Brushes.DodgerBlue;
                case 'm': return Brushes.Magenta;
                case 'c': return Brushes.Cyan;
                default: return Brushes.Gray;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
