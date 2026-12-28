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
        SolidColorBrush Pick(string hell, string warm, string dark) => Brush((Color)ColorConverter.ConvertFromString(!light ? dark : ThemeBrushes.Warm ? warm : hell), 0xFF);
        // Getönter Grund: im Hellen etwas kräftiger (sonst kaum vom Weiß der Karte zu unterscheiden).
        var fill = (byte)Math.Round(255 * (light ? 0.13 : 0.16));
        foreach (var tone in Enum.GetValues<UiTone>())
        {
            var c = ToneColor(tone);
            app.Resources[Key(tone)] = Brush(c, 0xFF);
            app.Resources[FillKey(tone)] = Brush(c, fill);
        }
        // Fester Fenstergrund (kein Mica): im Hellen ein kühler Grauton (warm: Leinen), damit die weißen Karten sich abheben, im Dunklen tiefes Navy.
        app.Resources["Ui.WindowGround"] = Brush(ThemeBrushes.Ground, 0xFF);
        // Kopfleiste etwas abgesetzt, feine Linien, neutrale Balken für Mini-Verläufe (nur der heutige Tag im Akzent)
        app.Resources["Ui.TopBar"] = Pick("#F6F7F9", "#FAF3E9", "#13151D");
        app.Resources["Ui.Line"] = Pick("#D9DDE2", "#E8D9C3", "#222631");
        app.Resources["Ui.Spark"] = Pick("#C9CFD8", "#DCC8AB", "#333846");
        app.Resources["Ui.RingTrack"] = Pick("#E3E6EB", "#EFE2CE", "#252934");
        // zweite Ringfarbe „beobachtet“: gedämpftes Blaugrau-Violett, klar vom Korall zu unterscheiden
        app.Resources["Ui.Ring2"] = Pick("#6E6A9E", "#77668C", "#8580B0");
    }
}
