using System.Globalization;
using System.Windows.Data;

namespace PathPilot.Converters;

public sealed class LocalDateTimeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is DateTime dateTime
            ? dateTime.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)
            : "—";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
