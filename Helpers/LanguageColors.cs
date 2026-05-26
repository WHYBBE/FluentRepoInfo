namespace FluentRepoInfo.Helpers;

public static class LanguageColors
{
    private static readonly Dictionary<string, string> ColorMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Rust"] = "#DEA584",
        ["C#"] = "#178600",
        ["CSharp"] = "#178600",
        ["Python"] = "#3572A5",
        ["JavaScript"] = "#F7DF1E",
        ["TypeScript"] = "#3178C6",
        ["Java"] = "#B07219",
        ["Go"] = "#00ADD8",
        ["C"] = "#555555",
        ["C++"] = "#F34B7D",
        ["Ruby"] = "#CC342D",
        ["PHP"] = "#4F5D95",
        ["Swift"] = "#F05138",
        ["Kotlin"] = "#A97BFF",
        ["Dart"] = "#00B4AB",
        ["Shell"] = "#89E051",
        ["Sh"] = "#89E051",
        ["Bash"] = "#89E051",
        ["PowerShell"] = "#012456",
        ["HTML"] = "#E34C26",
        ["Html"] = "#E34C26",
        ["CSS"] = "#563D7C",
        ["SCSS"] = "#C6538C",
        ["Markdown"] = "#083FA1",
        ["JSON"] = "#292929",
        ["Json"] = "#292929",
        ["YAML"] = "#CB171E",
        ["TOML"] = "#9C4221",
        ["Toml"] = "#9C4221",
        ["SQL"] = "#E38C00",
        ["Lua"] = "#000080",
        ["Perl"] = "#0298C3",
        ["Haskell"] = "#5E5086",
        ["Scala"] = "#DC322F",
        ["Elixir"] = "#6E4A7E",
        ["Clojure"] = "#DB5855",
        ["Makefile"] = "#427819",
        ["Nix"] = "#7E7EFF",
        ["Zig"] = "#F7A41D",
        ["Assembly"] = "#6E4C13",
        ["Objective-C"] = "#438EFF",
        ["CoffeeScript"] = "#244776",
        ["Vue"] = "#41B883",
        ["Svelte"] = "#FF3E00",
        ["R"] = "#198CE7",
        ["Julia"] = "#A270BA",
        ["Fortran"] = "#734F96",
        ["OCaml"] = "#3BE133",
        ["F#"] = "#B845FC",
        ["Erlang"] = "#B83904",
        ["Elm"] = "#60B5CC",
        ["Plain Text"] = "#5B6C5D",
    };

    public static System.Windows.Media.Brush GetBrush(string? language)
    {
        var color = GetColor(language);
        return new System.Windows.Media.SolidColorBrush(color);
    }

    public static System.Windows.Media.Color GetColor(string? language)
    {
        var isDark = App.IsDarkMode;
        var fallback = isDark ? System.Windows.Media.Colors.LightGray : System.Windows.Media.Colors.Gray;

        if (language is null) return fallback;
        if (!ColorMap.TryGetValue(language, out var hex)) return fallback;

        var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex);

        if (isDark && (color.R + color.G + color.B) < 180)
            color = BlendTowardWhite(color, 0.55);

        return color;
    }

    private static System.Windows.Media.Color BlendTowardWhite(System.Windows.Media.Color c, double factor)
    {
        return System.Windows.Media.Color.FromRgb(
            (byte)(c.R + (255 - c.R) * factor),
            (byte)(c.G + (255 - c.G) * factor),
            (byte)(c.B + (255 - c.B) * factor));
    }
}
