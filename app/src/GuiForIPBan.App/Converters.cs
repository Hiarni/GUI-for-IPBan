using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace GuiForIPBan.App;

public sealed class BoolVisConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Shown(value) ^ Invert ? Visibility.Visible : Visibility.Collapsed;

    // true, Zahl über 0, nicht leerer Text oder irgendein Objekt (z. B. ein Bild) = sichtbar
    private static bool Shown(object? value) => value switch
    {
        null => false,
        bool b => b,
        int i => i > 0,
        string s => s.Length > 0,
        _ => true,
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Für RadioButtons an einer Aufzählung: IsChecked = Wert == Parameter; beim Anklicken den Parameter zurück.</summary>
public sealed class EqualsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        string.Equals(value?.ToString(), parameter?.ToString(), StringComparison.Ordinal);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true && parameter is string s ? (targetType.IsEnum ? Enum.Parse(targetType, s) : s) : Binding.DoNothing;
}

public sealed class TextVisConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        string.IsNullOrEmpty(value as string) ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Zahl über 0 = true (Knöpfe nur mit Auswahl aktiv).</summary>
public sealed class AnyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is int i && i > 0;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Index ab 0 als Nummer ab 1 („Stufe 1“).</summary>
public sealed class PlusOneConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is int i ? (i + 1).ToString(culture) : "";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Nicht leerer Text = true (abhängige Einstellung nur mit Inhalt darüber aktiv).</summary>
public sealed class HasTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => !string.IsNullOrWhiteSpace(value as string);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Text in Großbuchstaben (Überzeilen), in der Sprache der Oberfläche.</summary>
public sealed class UpperConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => (value as string ?? "").ToUpper(L.Culture);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}
