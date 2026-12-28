using System.Windows;
using System.Windows.Media;

namespace GuiForIPBan.App.Controls;

public enum UiTone
{
    Accent,
    Ok,
    Info,
    Warn,
    Error,
    Neutral,
}

/// <summary>
/// Ressourcen je Ton: „Ui.{Ton}“ (Text, Symbol), „Ui.{Ton}.Fill“ (getönter Grund).
/// Nur über DynamicResource bzw. SetResourceReference, sonst zieht der Designwechsel nicht nach.
/// </summary>
public static class UiTheme
{
    public static string Key(UiTone tone) => "Ui." + tone;

    public static string FillKey(UiTone tone) => "Ui." + tone + ".Fill";

    public static Color ToneColor(UiTone tone) => tone switch
    {
        UiTone.Accent => ThemeBrushes.AccentText.Color,
        UiTone.Ok => ThemeBrushes.Ok.Color,
        UiTone.Info => ThemeBrushes.Info.Color,
        UiTone.Warn => ThemeBrushes.Warn.Color,
        UiTone.Error => ThemeBrushes.Err.Color,
        _ => ThemeBrushes.Neutral.Color,
    };

    private static SolidColorBrush Brush(Color c, byte alpha)
    {
        var b = new SolidColorBrush(Color.FromArgb(alpha, c.R, c.G, c.B));
        b.Freeze();
        return b;
    }

    /// <summary>Von <see cref="ThemeBrushes.Refresh"/> aufgerufen, nachdem die Grundfarben umgestellt sind.</summary>
    internal static void Apply()
    {
        if (Application.Current is not { } app) return;
        var light = ThemeBrushes.IsLight;
        // Getönter Grund: im Hellen etwas kräftiger (sonst kaum vom Weiß der Karte zu unterscheiden).
        var fill = (byte)Math.Round(255 * (light ? 0.13 : 0.16));
        foreach (var tone in Enum.GetValues<UiTone>())
        {
            var c = ToneColor(tone);
            app.Resources[Key(tone)] = Brush(c, 0xFF);
            app.Resources[FillKey(tone)] = Brush(c, fill);
        }
        // Fester Fenstergrund (kein Mica): im Hellen ein kühler Grauton, damit die weißen Karten sich abheben, im Dunklen tiefes Navy.
        app.Resources["Ui.WindowGround"] = Brush(light ? ThemeBrushes.LightGround : ThemeBrushes.DarkGround, 0xFF);
        // Kopfleiste etwas abgesetzt, feine Linien, neutrale Balken für Mini-Verläufe (nur der heutige Tag im Akzent)
        app.Resources["Ui.TopBar"] = Brush(light ? Color.FromRgb(0xF6, 0xF7, 0xF9) : Color.FromRgb(0x13, 0x15, 0x1D), 0xFF);
        app.Resources["Ui.Line"] = Brush(light ? Color.FromRgb(0xD9, 0xDD, 0xE2) : Color.FromRgb(0x22, 0x26, 0x31), 0xFF);
        app.Resources["Ui.Spark"] = Brush(light ? Color.FromRgb(0xC9, 0xCF, 0xD8) : Color.FromRgb(0x33, 0x38, 0x46), 0xFF);
        app.Resources["Ui.RingTrack"] = Brush(light ? Color.FromRgb(0xE3, 0xE6, 0xEB) : Color.FromRgb(0x25, 0x29, 0x34), 0xFF);
        // zweite Ringfarbe „beobachtet“: gedämpftes Blaugrau-Violett, klar vom Korall zu unterscheiden
        app.Resources["Ui.Ring2"] = Brush(light ? Color.FromRgb(0x6E, 0x6A, 0x9E) : Color.FromRgb(0x85, 0x80, 0xB0), 0xFF);
    }
}
