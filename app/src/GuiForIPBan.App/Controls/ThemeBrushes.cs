using System.Windows;
using System.Windows.Media;

namespace GuiForIPBan.App.Controls;

/// <summary>Kontrast nach WCAG 2.x.</summary>
public static class Contrast
{
    public static double Luminance(Color c)
    {
        static double Lin(byte v) { var s = v / 255d; return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4); }
        return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
    }

    /// <summary>Kontrastverhältnis (1 bis 21) zweier deckender Farben.</summary>
    public static double Ratio(Color a, Color b)
    {
        double la = Luminance(a), lb = Luminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    /// <summary>Legt <paramref name="top"/> mit seiner Deckkraft auf die deckende Farbe <paramref name="bottom"/>.</summary>
    public static Color Over(Color top, Color bottom)
    {
        var a = top.A / 255d;
        byte Mix(byte t, byte b) => (byte)Math.Round(t * a + b * (1 - a));
        return Color.FromRgb(Mix(top.R, bottom.R), Mix(top.G, bottom.G), Mix(top.B, bottom.B));
    }

    public static Color WithAlpha(Color c, double opacity) => Color.FromArgb((byte)Math.Round(255 * Math.Clamp(opacity, 0, 1)), c.R, c.G, c.B);

    /// <summary>So weit abgedunkelt bzw. aufgehellt, dass sie auf <paramref name="background"/> mindestens <paramref name="min"/>:1 erreicht.</summary>
    public static Color Readable(Color color, Color background, double min) => Readable(color, _ => background, min);

    /// <summary>Wie oben, der Hintergrund hängt aber von der Farbe selbst ab (Chip: Tönung derselben Farbe).</summary>
    public static Color Readable(Color color, Func<Color, Color> background, double min)
    {
        var c = Color.FromRgb(color.R, color.G, color.B);
        if (Ratio(c, background(c)) >= min) return c;
        var toward = Luminance(background(c)) > 0.18 ? Colors.Black : Colors.White;
        for (var t = 0.02; t <= 1.0001; t += 0.02)
        {
            byte Mix(byte from, byte to) => (byte)Math.Round(from + (to - from) * t);
            var x = Color.FromRgb(Mix(c.R, toward.R), Mix(c.G, toward.G), Mix(c.B, toward.B));
            if (Ratio(x, background(x)) >= min) return x;
        }
        return toward;
    }
}

/// <summary>
/// Feste Pinsel, deren Farbe beim Designwechsel umgestellt wird: wer einen hält, zeigt ohne neue Bindung die neue Farbe.
/// Text mindestens 4,5:1 (WCAG AA) gegen Karte, Seitengrund und eigene Tönung.
/// </summary>
public static class ThemeBrushes
{
    // Ungünstigste Unterlagen: heller Seitengrund (#E9ECF0, warm #F5ECDF), im Dunklen Zeilen und Pillen #2A2E3A; Karten weiß, #FFFCF6 bzw. #171A22.
    private static readonly Color LightGround = Color.FromRgb(0xE9, 0xEC, 0xF0), WarmGround = Color.FromRgb(0xF5, 0xEC, 0xDF);
    private static readonly Color DarkBase = Color.FromRgb(0x2A, 0x2E, 0x3A), DarkCard = Color.FromRgb(0x17, 0x1A, 0x22);

    private static readonly Color DarkGround = Color.FromRgb(0x10, 0x12, 0x18);

    /// <summary>„Warm“: für WPF-UI ein helles Design, hier mit Leinen und Braun statt Grau. Wirkt beim nächsten <see cref="Refresh"/>.</summary>
    public static bool Warm { get; set; }

    public static Color Ground => !IsLight ? DarkGround : Warm ? WarmGround : LightGround;

    /// <summary>Korall statt der Windows-Akzentfarbe; im Hellen dunkel genug für weiße Schrift auf Knöpfen.</summary>
    private static readonly (Color System, Color Primary, Color Secondary, Color Tertiary) AccentDark =
        (Color.FromRgb(0xC9, 0x72, 0x5A), Color.FromRgb(0xD9, 0x82, 0x6A), Color.FromRgb(0xE3, 0x9A, 0x85), Color.FromRgb(0xEC, 0xB3, 0xA2));
    private static readonly (Color System, Color Primary, Color Secondary, Color Tertiary) AccentLight =
        (Color.FromRgb(0xB4, 0x55, 0x3A), Color.FromRgb(0xA9, 0x50, 0x37), Color.FromRgb(0x9A, 0x48, 0x31), Color.FromRgb(0x87, 0x40, 0x2B));

    /// <summary>Mindestkontrast für Text (etwas über 4,5:1, damit Rundung und Untergrund-Schwankungen nicht darunter fallen).</summary>
    public const double TextMin = 4.6;

    /// <summary>Deckkraft der getönten Flächen hinter Text (Chips, Abzeichen), gegen die Textfarben geprüft werden.</summary>
    public const double ChipTint = 0.18;

    // Textfarben (hell, dunkel): je Bedeutung ein Ton, der auf Karte und eigener Tönung lesbar ist.
    private static readonly (string Light, string Dark) OkHex = ("#116329", "#7FCBA0");
    private static readonly (string Light, string Dark) WarnHex = ("#7D4E00", "#DDBA72");
    private static readonly (string Light, string Dark) ErrHex = ("#B42318", "#EF7C7C");
    private static readonly (string Light, string Dark) InfoHex = ("#0550AE", "#8DB6E4");
    private static readonly (string Light, string Dark) NeutralHex = ("#4B535D", "#AEB7C1");
    private static readonly (string Light, string Dark) AccentTextHex = ("#9A4831", "#E39A85");

    private static SolidColorBrush New() => new(Colors.Gray);

    public static readonly SolidColorBrush Ok = New(), Warn = New(), Err = New(), Info = New(), Neutral = New(), AccentText = New();

    // Schriftfarbe von WPF-UI als fester Pinsel
    public static readonly SolidColorBrush TextTertiary = New();

    private static bool _hooked;

    public static bool IsLight =>
        Wpf.Ui.Appearance.ApplicationThemeManager.GetAppTheme() == Wpf.Ui.Appearance.ApplicationTheme.Light;

    /// <summary>Unterlage, gegen die Text geprüft wird (ungünstigster Fall des aktuellen Designs).</summary>
    public static Color Base => IsLight ? Ground : DarkBase;

    static ThemeBrushes() => Refresh();

    /// <summary>Hängt sich (einmal) an den Designwechsel von WPF-UI; danach ist alles aktuell.</summary>
    public static void Ensure()
    {
        if (_hooked) return;
        _hooked = true;
        Wpf.Ui.Appearance.ApplicationThemeManager.Changed += (_, _) => Refresh();
        Refresh();
    }

    private static Color C(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    private static Color Res(string key, Color fallback) =>
        Application.Current?.TryFindResource(key) switch
        {
            SolidColorBrush b => b.Color,
            Color c => c,
            _ => fallback,
        };

    /// <summary>Textfarbe, die auf Karte, Seitengrund und auf ihrer eigenen Tönung (Chip) mindestens 4,5:1 erreicht.</summary>
    public static Color TextOn(Color c) => Contrast.Readable(c, x => Contrast.Over(Contrast.WithAlpha(x, ChipTint), Base), TextMin);

    public static void Refresh()
    {
        var light = IsLight;
        Color Pick((string Light, string Dark) p) => C(light ? p.Light : p.Dark);

        ApplyAccent(light);
        if (Application.Current is { } app)
        {
            ReloadTheme(app);
            AdjustResources(app, light);
        }

        Ok.Color = TextOn(Pick(OkHex));
        Warn.Color = TextOn(Pick(WarnHex));
        Err.Color = TextOn(Pick(ErrHex));
        Info.Color = TextOn(Pick(InfoHex));
        Neutral.Color = TextOn(light && Warm ? C("#5A4A3A") : Pick(NeutralHex));
        AccentText.Color = TextOn(Res("AccentTextFillColorPrimaryBrush", Pick(AccentTextHex)));

        TextTertiary.Color = Res("TextFillColorTertiaryBrush", TertiaryText(light));

        UiTheme.Apply();
    }

    /// <summary>Setzt den Korall-Akzent passend zum Design (WPF-UI würde sonst die Windows-Akzentfarbe nehmen).</summary>
    private static void ApplyAccent(bool light)
    {
        if (Application.Current is null) return;
        var a = light ? AccentLight : AccentDark;
        Wpf.Ui.Appearance.ApplicationAccentColorManager.Apply(a.System, a.Primary, a.Secondary, a.Tertiary);
    }

    /// <summary>
    /// Beim Designwechsel lesen offene Vorlagen die neuen Pinsel, bevor <see cref="ApplyAccent"/> lief, und frieren sie mit dem
    /// Akzent des alten Designs ein (helle Knöpfe mit weißer Schrift). Frisch geladen bekommen sie den richtigen.
    /// </summary>
    private static void ReloadTheme(Application app)
    {
        var merged = app.Resources.MergedDictionaries;
        for (var i = 0; i < merged.Count; i++)
            if (merged[i].Source is { } source && source.ToString().Contains("Wpf.Ui;component/Resources/Theme/", StringComparison.OrdinalIgnoreCase))
                merged[i] = new ResourceDictionary { Source = source };
    }

    /// <summary>WPF-UIs tertiäre Schrift ist im Hellen zu blass (#72000000 ≈ 3,3:1); hier mindestens 4,5:1.</summary>
    private static Color TertiaryText(bool light) => light ? (Warm ? C("#6F5D4A") : Color.FromArgb(0xAC, 0, 0, 0)) : Color.FromArgb(0x96, 0xFF, 0xFF, 0xFF);

    /// <summary>
    /// Bessert WPF-UI nach: tertiäre Schrift lesbarer, im Hellen weiße Schrift auf Akzentknöpfen mindestens 4,5:1.
    /// WPF-UI schreibt diese Schlüssel bei jedem Designwechsel neu; diese Methode läuft danach.
    /// </summary>
    private static void AdjustResources(Application app, bool light)
    {
        var tertiary = new SolidColorBrush(TertiaryText(light));
        tertiary.Freeze();
        app.Resources["TextFillColorTertiaryBrush"] = tertiary;

        // WPF-UI legt im Hellen fast weiße Karten (#B3FFFFFF, Rahmen #0F000000) auf Mica (≈1,05:1): alles verschwimmt.
        // Dagegen fester Grauton als Grund, deckend weiße Karten, sichtbare Rahmen und kräftigere Schrift.
        foreach (var (key, brush) in LightOverrides)
            if (ReferenceEquals(app.Resources[key], brush)) app.Resources.Remove(key);
        LightOverrides.Clear();
        void Put(string key, Brush b)
        {
            b.Freeze();
            app.Resources[key] = b;
            LightOverrides.Add((key, b));
        }
        void Solid(string key, Color c) => Put(key, new SolidColorBrush(c));
        if (!light)
        {
            Solid("ApplicationBackgroundBrush", DarkGround);
            Solid("CardBackgroundFillColorDefaultBrush", DarkCard);
            Solid("CardBackgroundFillColorSecondaryBrush", Color.FromRgb(0x1C, 0x1F, 0x29));
            Solid("CardStrokeColorDefaultBrush", Color.FromRgb(0x24, 0x28, 0x33));
            Solid("CardStrokeColorDefaultSolidBrush", Color.FromRgb(0x24, 0x28, 0x33));
            Solid("DividerStrokeColorDefaultBrush", Color.FromArgb(0x16, 0xFF, 0xFF, 0xFF));
            Solid("SolidBackgroundFillColorBaseBrush", DarkGround);
            Solid("SolidBackgroundFillColorSecondaryBrush", Color.FromRgb(0x14, 0x16, 0x1E));
            Solid("SolidBackgroundFillColorTertiaryBrush", Color.FromRgb(0x1A, 0x1D, 0x26));
            Solid("SolidBackgroundFillColorQuarternaryBrush", Color.FromRgb(0x20, 0x23, 0x2D));
            Solid("ControlFillColorDefaultBrush", Color.FromRgb(0x1F, 0x23, 0x2D));
            Solid("ControlFillColorSecondaryBrush", Color.FromRgb(0x26, 0x2A, 0x35));
            Solid("ControlFillColorTertiaryBrush", Color.FromRgb(0x1B, 0x1E, 0x27));
            Solid("ControlFillColorInputActiveBrush", Color.FromRgb(0x13, 0x15, 0x1C));
        }
        if (light)
        {
            Color Pick(string hell, string warm) => C(Warm ? warm : hell);
            Color Ink(byte alpha) => Warm ? Color.FromArgb(alpha, 0x2A, 0x23, 0x1C) : Color.FromArgb(alpha, 0, 0, 0);
            Solid("ApplicationBackgroundBrush", Ground);
            Solid("CardBackgroundFillColorDefaultBrush", Pick("#FFFFFF", "#FFFCF6"));
            Solid("CardBackgroundFillColorSecondaryBrush", Pick("#F6F7F9", "#FAF3E9"));
            Solid("CardStrokeColorDefaultBrush", Pick("#CFD4DB", "#E0CFB5"));
            Solid("CardStrokeColorDefaultSolidBrush", Pick("#CFD4DB", "#E0CFB5"));
            Solid("DividerStrokeColorDefaultBrush", Pick("#D9DDE2", "#E8D9C3"));
            Solid("ControlStrokeColorDefaultBrush", Ink(0x2C));
            Solid("ControlStrokeColorSecondaryBrush", Ink(0x50));
            Solid("SurfaceStrokeColorDefaultBrush", Ink(0x30));
            Solid("TextFillColorPrimaryBrush", Pick("#F5000000", "#2C2219"));
            Solid("TextFillColorSecondaryBrush", Pick("#CC000000", "#5A4A3A"));
            // Eingabefelder und Knöpfe heben sich vom Weiß der Karte ab (WPF-UI: #B3FFFFFF, auf Weiß unsichtbar).
            Solid("ControlFillColorDefaultBrush", Pick("#F7F8FA", "#F9F1E5"));
            Solid("ControlFillColorSecondaryBrush", Pick("#EEF0F3", "#F1E4D0"));
            Solid("ControlFillColorInputActiveBrush", Pick("#FFFFFF", "#FFFCF6"));
            Solid("SubtleFillColorSecondaryBrush", Ink(0x10));
            Solid("SubtleFillColorTertiaryBrush", Ink(0x0A));
            if (Warm)
                foreach (var (hex, keys) in WarmParts)
                    foreach (var key in keys.Split(' ')) Solid(key, C(hex));
            // Knopf- und Feldumriss: Verlauf von WPF-UI behalten (unten dunkler), nur doppelt so kräftig.
            foreach (var key in new[] { "ControlElevationBorderBrush", "TextControlElevationBorderBrush" })
                if (app.TryFindResource(key) is LinearGradientBrush g)
                {
                    var copy = g.Clone();
                    foreach (var stop in copy.GradientStops) stop.Color = Color.FromArgb((byte)Math.Min(255, stop.Color.A * 2), stop.Color.R, stop.Color.G, stop.Color.B);
                    Put(key, copy);
                }
        }

        // Eigene Akzentflächen vom letzten Mal entfernen, falls WPF-UI sie nicht selbst ersetzt hat (sonst blieben sie im Dunklen stehen).
        foreach (var (key, brush) in AccentOverrides)
            if (ReferenceEquals(app.Resources[key], brush)) app.Resources.Remove(key);
        AccentOverrides.Clear();
        if (!light) return;
        if (app.TryFindResource("AccentFillColorDefaultBrush") is not SolidColorBrush fill) return;
        var onAccent = (app.TryFindResource("TextOnAccentFillColorPrimaryBrush") as SolidColorBrush)?.Color ?? Colors.White;
        if (Contrast.Ratio(onAccent, fill.Color) >= TextMin) return;
        var dark = Contrast.Readable(fill.Color, onAccent, TextMin);
        void Set(string key, double opacity)
        {
            var b = new SolidColorBrush(Contrast.WithAlpha(dark, opacity));
            b.Freeze();
            app.Resources[key] = b;
            AccentOverrides.Add((key, b));
        }
        Set("AccentFillColorDefaultBrush", 1);
        Set("AccentFillColorSecondaryBrush", 0.9);
        Set("AccentFillColorTertiaryBrush", 0.8);
        // Akzentknöpfe (Appearance="Primary") haben eigene Schlüssel.
        Set("AccentButtonBackground", 1);
        Set("AccentButtonBackgroundPointerOver", 0.9);
        Set("AccentButtonBackgroundPressed", 0.8);
    }

    // Teile, für die WPF-UI im Hellen eigene Grautöne statt der Schlüssel oben nimmt.
    private static readonly (string Hex, string Keys)[] WarmParts =
    [
        ("#FFFCF6", "ContextMenuBackground ComboBoxDropDownBackground FlyoutBackground ToolTipBackground SnackBarBackground MessageBoxTopOverlay ContentDialogTopOverlay TextControlBackgroundFocused SolidBackgroundFillColorTertiaryBrush SolidBackgroundFillColorQuarternaryBrush"),
        ("#FAF3E9", "MessageBoxBackground ContentDialogBackground WindowBackground SolidBackgroundFillColorBaseBrush SolidBackgroundFillColorSecondaryBrush ScrollBarTrackFillPointerOver"),
        ("#F9F1E5", "ButtonBackground ToggleButtonBackground ComboBoxBackground ComboBoxBackgroundFocused TextControlBackground"),
        ("#F1E4D0", "ButtonBackgroundPointerOver ToggleButtonBackgroundPointerOver ComboBoxBackgroundPointerOver TextControlBackgroundPointerOver"),
        ("#2C2219", "ButtonForeground ButtonForegroundPointerOver ToggleButtonForeground ToggleButtonForegroundPointerOver ComboBoxForeground ComboBoxItemForeground ComboBoxItemForegroundSelected TextControlForeground CheckBoxForeground RadioButtonForeground ToggleSwitchContentForeground ListBoxItemForeground ListViewItemForeground ContextMenuForeground ToolTipForeground MessageBoxForeground ContentDialogForeground SnackBarForeground WindowForeground"),
        ("#5A4A3A", "ButtonForegroundPressed ToggleButtonForegroundPressed LabelForeground ComboBoxDropDownGlyphForeground TextControlButtonForeground ToggleSwitchKnobFillOff ToggleSwitchKnobFillOffPointerOver ToggleSwitchKnobFillOffPressed"),
        ("#6F5D4A", "TextControlPlaceholderForeground TextPlaceholderColorBrush"),
    ];

    private static readonly List<(string Key, Brush Brush)> AccentOverrides = [];
    private static readonly List<(string Key, Brush Brush)> LightOverrides = [];
}
