using System.Windows;

namespace PhotoDedupOrganizer.UI.Theming;

public static class ThemeManager
{
    private const string LightUri = "Themes/Light.xaml";
    private const string DarkUri = "Themes/Dark.xaml";

    public static bool IsDarkTheme { get; private set; }

    public static void ApplyTheme(bool darkTheme)
    {
        var app = System.Windows.Application.Current;
        if (app is null)
        {
            return;
        }

        var dictionaries = app.Resources.MergedDictionaries;
        var current = dictionaries.FirstOrDefault(d =>
            d.Source is not null &&
            (d.Source.OriginalString.EndsWith(LightUri, StringComparison.OrdinalIgnoreCase)
             || d.Source.OriginalString.EndsWith(DarkUri, StringComparison.OrdinalIgnoreCase)));

        var targetUri = new Uri(darkTheme ? DarkUri : LightUri, UriKind.Relative);

        if (current is not null)
        {
            var index = dictionaries.IndexOf(current);
            dictionaries.RemoveAt(index);
            dictionaries.Insert(index, new ResourceDictionary { Source = targetUri });
        }
        else
        {
            dictionaries.Add(new ResourceDictionary { Source = targetUri });
        }

        IsDarkTheme = darkTheme;
    }
}

