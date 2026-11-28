using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace WpfApp2;

public class WidthToVisibilityConverter : IValueConverter
{
    // Text is visible, if width >= threshold (ConverterParameter)
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        double width = (double)value;
        if(parameter != null && double.TryParse(parameter.ToString(), out double threshold))
        {
            return width >= threshold ? Visibility.Visible : Visibility.Collapsed;
        }
        return Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
