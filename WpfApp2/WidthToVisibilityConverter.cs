using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace WpfApp2;

public class WidthToVisibilityConverter : IValueConverter
{
    // Text sichtbar, wenn Breite >= Schwellwert (ConverterParameter)
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        double width = (double)value;
        double threshold = double.Parse(parameter.ToString(), CultureInfo.InvariantCulture);
        return width >= threshold ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
