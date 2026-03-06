using System.Globalization;
using System.Windows.Data;

namespace PhotoDedupOrganizer.UI.Converters;

public sealed class DateTimeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is DateTime dt ? dt.ToString("yyyy-MM-dd HH:mm:ss") : "-";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
