using System.Globalization;
using System.Windows.Data;

namespace PathPilot.Converters;

public sealed class FileSizeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not long size)
        {
            return "—";
        }

        var amount = (double)size;
        var units = new[] { "Б", "КБ", "МБ", "ГБ", "ТБ" };
        var index = 0;

        while (amount >= 1024 && index < units.Length - 1)
        {
            amount /= 1024;
            index++;
        }

        return $"{amount:0.#} {units[index]}";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
