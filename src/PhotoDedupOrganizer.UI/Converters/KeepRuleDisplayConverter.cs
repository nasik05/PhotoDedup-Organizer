using System.Globalization;
using System.Windows.Data;
using PhotoDedupOrganizer.UI.Models;

namespace PhotoDedupOrganizer.UI.Converters;

public sealed class KeepRuleDisplayConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is KeepRule rule
            ? rule switch
            {
                KeepRule.Oldest => "Самое раннее",
                KeepRule.HighestResolution => "Макс. разрешение",
                KeepRule.ShortestPath => "Короткий путь",
                _ => rule.ToString()
            }
            : string.Empty;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => System.Windows.Data.Binding.DoNothing;
}

