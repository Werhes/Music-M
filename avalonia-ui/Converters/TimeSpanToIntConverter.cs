using Avalonia.Data.Converters;
using System;

namespace VK_UI3.Converters
{
    internal class TimeSpanToDouble : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            TimeSpan a = (TimeSpan)value;
            return a.Milliseconds * 0.0001;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            double a = (double)value;
            return TimeSpan.FromSeconds(a);


        }
    }
}
