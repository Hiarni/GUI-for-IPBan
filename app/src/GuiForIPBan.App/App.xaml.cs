using System.Diagnostics;
using System.Reflection;
using System.Windows;
using GuiForIPBan.App.Services;
using GuiForIPBan.App.ViewModels;
using GuiForIPBan.Core;
using ThemeMode = GuiForIPBan.Core.ThemeMode;

namespace GuiForIPBan.App;

public partial class App : Application
{
    public static MainViewModel Vm { get; private set; } = null!;

    /// <summary>Für Zahlen und Zeiten in Bindungen (sonst en-US); jede Seite setzt sie selbst.</summary>
    public static System.Windows.Markup.XmlLanguage Lang { get; private set; } = System.Windows.Markup.XmlLanguage.GetLanguage("en-US");

    public static string VersionText { get; } = (Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0)).ToString(3);

    private SingleInstance? _single;
    private bool _skipSave;
    private bool _started;
    private Tray? _tray;
    private readonly System.Windows.Threading.DispatcherTimer _updateTimer = new() { Interval = TimeSpan.FromHours(1) };

    /// <summary>Sonst versteckt das Schließen-Kreuz nur in den Infobereich.</summary>
    public static bool ReallyClosing { get; private set; }

    private static bool WindowHidden => Current?.MainWindow is not { IsVisible: true };

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // Unerwarteter Fehler in einem Knopf: melden statt das Programm still zu beenden
        DispatcherUnhandledException += (_, ex) =>
        {
            ex.Handled = true;
            LogError(ex.Exception);
            if (!_started)
            {
                // Start abgebrochen: ohne Fenster und Symbol bliebe sonst ein unsichtbarer Prozess übrig
                System.Windows.MessageBox.Show(L.T("GUI für IPBan konnte nicht starten: ", "GUI for IPBan could not start: ") + ex.Exception.Message, L.T("GUI für IPBan", "GUI for IPBan"));
                _skipSave = true;
                ReallyClosing = true;
                Shutdown(1);
                return;
            }
            Vm?.Show(L.T("Unerwarteter Fehler: ", "Unexpected error: ") + ex.Exception.Message, Wpf.Ui.Controls.InfoBarSeverity.Error);
        };
        TaskScheduler.UnobservedTaskException += (_, ex) => ex.SetObserved();

        var args = e.Args;
        var store = new SettingsStore();
        var settings = store.Load();
        L.Set(settings.Language);
        Thread.CurrentThread.CurrentCulture = L.Culture;
        Thread.CurrentThread.CurrentUICulture = L.Culture;

        // Ein zweiter Start holt das laufende Fenster nach vorn; nach Update oder Setup beendet sich die alte gerade: kurz warten.
        _single = new SingleInstance(args.Contains("--nach-update") ? TimeSpan.FromSeconds(15) : default);
        if (!_single.IsFirst)
        {
            // Läuft noch die alte portable Fassung, käme diese hier nie zum Aufräumen: bei jeder Anmeldung startete die alte zuerst.
            if (Autostart.DropPortable() is { } removed)
                System.Windows.MessageBox.Show(removed
                    ? L.T("Eine andere Fassung von GUI für IPBan läuft noch. Ihr Autostart wurde entfernt, weil er für die portable Fassung nicht sicher ist.\n\nBitte die laufende Fassung über Rechtsklick auf das Symbol neben der Uhr beenden und das Programm danach neu starten.",
                          "Another copy of GUI for IPBan is still running. Its autostart was removed because it is not safe for the portable copy.\n\nPlease exit the running copy with a right-click on the icon next to the clock, then start the program again.")
                    : Autostart.NotRemovedText, L.T("GUI für IPBan", "GUI for IPBan"));
            _single.SignalFirst();
            _skipSave = true;
            Shutdown();
            return;
        }
        _single.OnShow(() => Dispatcher.Invoke(ShowMainWindow));
        if (Environment.ProcessPath is { } exe)
        {
            AppUpdate.CleanupOld(exe);
            // nach einem Update über das Setup läuft dessen Datei beim Start noch kurz: später noch einmal aufräumen
            if (args.Contains("--nach-update"))
                _ = Task.Delay(TimeSpan.FromMinutes(1)).ContinueWith(_ => AppUpdate.CleanupOld(exe), TaskScheduler.Default);
        }

        Vm = new MainViewModel(store, settings);
        // Bindungen formatieren Zahlen und Zeiten sonst nach en-US; die Sprache vererbt sich auf alle Seiten
        Lang = System.Windows.Markup.XmlLanguage.GetLanguage(L.Culture.IetfLanguageTag);
        var window = new MainWindow { Language = Lang };
        MainWindow = window;
        Vm.Navigate += window.NavigateTo;
        ThemeHelper.Apply(settings.Theme);
        window.Loaded += (_, _) => ThemeHelper.Apply(Vm.Settings.Theme);

        _tray = new Tray(Vm, ShowMainWindow, OpenPage, Quit) { Visible = settings.ShowTrayIcon };
        Vm.TrayChanged += () =>
        {
            if (_tray is null) return;
            _tray.Visible = Vm.Settings.ShowTrayIcon;
            // ohne Symbol darf das Fenster nicht unauffindbar versteckt bleiben
            if (!_tray.Visible && WindowHidden) ShowMainWindow();
        };
        Vm.PropertyChanged += (_, ev) =>
        {
            if (ev.PropertyName is nameof(Vm.ServiceState) or nameof(Vm.BannedCount)) _tray?.Update();
        };
        Vm.NewBans += ips =>
        {
            if (!Vm.Settings.NotifyBans) return;
            var text = ips.Count == 1 ? L.T($"{ips[0]} wurde gesperrt.", $"{ips[0]} was banned.")
                : string.Join(", ", ips.Take(3)) + (ips.Count > 3 ? L.T($" und {ips.Count - 3} weitere", $" and {ips.Count - 3} more") : "") + L.T(" wurden gesperrt.", " were banned.");
            Views.Toast.Show(ips.Count == 1 ? L.T("Neue Sperre", "New ban") : L.T($"{ips.Count} neue Sperren", $"{ips.Count} new bans"), text,
                Controls.UiTone.Accent, Wpf.Ui.Controls.SymbolRegular.ShieldCheckmark24, () => OpenPage(typeof(Pages.AddressesPage)));
        };
        Vm.ServiceDropped += () =>
        {
            if (!Vm.Settings.NotifyBans) return;
            Views.Toast.Show(L.T("IPBan läuft nicht mehr", "IPBan is no longer running"), L.T("Ohne den Dienst wird niemand neu gesperrt.", "Without the service nobody new gets banned."),
                Controls.UiTone.Warn, Wpf.Ui.Controls.SymbolRegular.ShieldError24, ShowMainWindow,
                Vm.IsAdmin ? L.T("Starten", "Start") : null, Vm.IsAdmin ? () => Vm.StartServiceCommand.Execute(null) : null);
        };
        Vm.UpdateFound += text => Views.Toast.Show(L.T("Update für GUI für IPBan", "Update for GUI for IPBan"), text,
            Controls.UiTone.Info, Wpf.Ui.Controls.SymbolRegular.ArrowDownload24, () => OpenPage(typeof(Pages.SettingsPage)),
            L.T("Anzeigen", "Show"), () => OpenPage(typeof(Pages.SettingsPage)));

        window.HiddenToTray += () =>
        {
            if (Vm.Settings.TrayHintShown) return;
            Vm.Settings.TrayHintShown = true;
            Vm.SaveSettings();
            Views.Toast.Show(L.T("Läuft im Infobereich weiter", "Keeps running in the notification area"),
                L.T("Das Symbol neben der Uhr öffnet das Fenster wieder. Beenden über Rechtsklick auf das Symbol.", "The icon next to the clock opens the window again. Exit with a right-click on the icon."),
                Controls.UiTone.Accent, Wpf.Ui.Controls.SymbolRegular.Pin24, ShowMainWindow);
        };

        // --minimized (Autostart): nur im Infobereich; ohne Symbol minimiert in der Taskleiste
        bool minimized = args.Contains("--minimized");
        if (!minimized || !settings.ShowTrayIcon)
        {
            if (minimized) window.WindowState = WindowState.Minimized;
            window.Show();
        }
        // Abmelden, Neustart oder das Setup beim Update: wirklich beenden statt in den Infobereich
        SessionEnding += (_, _) => ReallyClosing = true;
        _started = true;
        var vorschau = Array.IndexOf(args, "--vorschau");
        if (vorschau >= 0 && vorschau + 1 < args.Length)
        {
            _ = PreviewAsync(args[vorschau + 1]);
            return;
        }
        _ = StartBackgroundAsync();
        _updateTimer.Tick += async (_, _) => await Vm.CheckUpdateAutoAsync();
        _updateTimer.Start();
    }

    /// <summary>„--vorschau &lt;ordner&gt;“: Menü und Hinweis-Karten als PNG für Screenshots; ändert nichts.</summary>
    private async Task PreviewAsync(string dir)
    {
        try
        {
            Directory.CreateDirectory(dir);
            await Vm.StartAsync();
            await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            var menu = _tray!.BuildMenu();
            menu.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            menu.Arrange(new Rect(menu.DesiredSize));
            menu.UpdateLayout();
            SaveVisual(menu, Path.Combine(dir, "tray-menu.png"));
            Views.Toast.Show(L.T("Neue Sperre", "New ban"), L.T("203.0.113.77 wurde gesperrt.", "203.0.113.77 was banned."));
            Views.Toast.Show(L.T("IPBan läuft nicht mehr", "IPBan is no longer running"), L.T("Ohne den Dienst wird niemand neu gesperrt.", "Without the service nobody new gets banned."),
                Controls.UiTone.Warn, Wpf.Ui.Controls.SymbolRegular.ShieldError24, null, L.T("Starten", "Start"), () => { });
            await Task.Delay(1500);
            int i = 0;
            foreach (var w in Windows.OfType<Views.Toast>().ToList())
                SaveVisual(w, Path.Combine(dir, $"toast-{++i}.png"));
        }
        catch (Exception ex)
        {
            await File.WriteAllTextAsync(Path.Combine(dir, "fehler.txt"), ex.ToString());
        }
        finally
        {
            _skipSave = true;
            Quit();
        }
    }

    private static void SaveVisual(FrameworkElement el, string file)
    {
        var dpi = System.Windows.Media.VisualTreeHelper.GetDpi(el);
        var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(el.ActualWidth * dpi.DpiScaleX), (int)Math.Ceiling(el.ActualHeight * dpi.DpiScaleY),
            dpi.PixelsPerInchX, dpi.PixelsPerInchY, System.Windows.Media.PixelFormats.Pbgra32);
        bmp.Render(el);
        var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
        enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
        using var fs = File.Create(file);
        enc.Save(fs);
    }

    private static async Task StartBackgroundAsync()
    {
        await Vm.StartAsync();
        Vm.DropPortableAutostart();
        await Vm.CheckUpdateAutoAsync();
    }

    /// <summary>Unerwartete Fehler mit Stapel nach %APPDATA%\GuiForIPBan\error.log (höchstens etwa 200 KB).</summary>
    public static void LogError(Exception ex)
    {
        try
        {
            var folder = Vm?.Store.Folder ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GuiForIPBan");
            var file = Path.Combine(folder, "error.log");
            Directory.CreateDirectory(folder);
            if (File.Exists(file) && new FileInfo(file).Length > 200_000) File.Delete(file);
            File.AppendAllText(file, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {VersionText}{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    private void OpenPage(Type page)
    {
        ShowMainWindow();
        (MainWindow as MainWindow)?.NavigateTo(page);
    }

    public void ShowMainWindow()
    {
        if (MainWindow is not MainWindow w) return;
        if (!w.IsVisible) w.Show();
        if (w.WindowState == WindowState.Minimized) w.WindowState = w.RestoreState;
        w.Activate();
        w.Topmost = true;
        w.Topmost = false;
        w.Focus();
    }

    /// <summary>Wirklich beenden (Menü im Infobereich, Schließen ohne Infobereich).</summary>
    public static void Quit()
    {
        ReallyClosing = true;
        Views.Toast.CloseAll();
        if (Current is App app)
        {
            app._tray?.Dispose();
            app._tray = null;
        }
        Current?.MainWindow?.Close();
        Current?.Shutdown();
    }

    /// <summary>Aus <c>Closing</c>: kein zweites <c>Close()</c>, sonst wirft WPF und der Prozess läuft ohne Fenster weiter.</summary>
    public static void QuitWhileClosing()
    {
        ReallyClosing = true;
        Views.Toast.CloseAll();
        if (Current is App app)
        {
            app._tray?.Dispose();
            app._tray = null;
        }
        Current?.Shutdown();
    }

    /// <summary>Nach einem Update wieder so starten, wie das Fenster gerade ist: versteckt oder minimiert → „--minimized“.</summary>
    public static bool StartsHidden => WindowHidden || Current?.MainWindow is { IsVisible: false } or { WindowState: WindowState.Minimized };

    /// <summary>Neu starten aus <paramref name="exe"/> (nach einem Update); die neue Fassung wartet auf das Ende dieser.</summary>
    public static void RestartFrom(string exe)
    {
        var args = "--nach-update" + (StartsHidden ? " --minimized" : "");
        Vm.SaveSettings();
        Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe)! });
        Quit();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _updateTimer.Stop();
        _tray?.Dispose();
        _single?.Dispose();
        if (!_skipSave && Vm is not null) Vm.SaveSettings();
        base.OnExit(e);
    }
}

public static class ThemeHelper
{
    public static void Apply(ThemeMode mode)
    {
        Controls.ThemeBrushes.Warm = mode == ThemeMode.Warm;
        Controls.ThemeBrushes.Ensure();
        // Beobachten geht erst, wenn das Fenster geladen ist; OnStartup ruft Apply dafür nach Loaded noch einmal
        var window = Application.Current?.MainWindow is { IsLoaded: true } w ? w : null;
        Wpf.Ui.Appearance.ApplicationTheme theme;
        if (mode == ThemeMode.System)
        {
            if (window is not null) Wpf.Ui.Appearance.SystemThemeWatcher.Watch(window, Wpf.Ui.Controls.WindowBackdropType.None, updateAccents: false);
            theme = Wpf.Ui.Appearance.ApplicationThemeManager.GetSystemTheme() == Wpf.Ui.Appearance.SystemTheme.Dark
                ? Wpf.Ui.Appearance.ApplicationTheme.Dark : Wpf.Ui.Appearance.ApplicationTheme.Light;
        }
        else
        {
            if (window is not null) Wpf.Ui.Appearance.SystemThemeWatcher.UnWatch(window);
            theme = mode is ThemeMode.Light or ThemeMode.Warm ? Wpf.Ui.Appearance.ApplicationTheme.Light : Wpf.Ui.Appearance.ApplicationTheme.Dark;
        }
        // Akzent setzt ThemeBrushes beim Wechsel selbst (Korall statt Windows-Akzentfarbe)
        Wpf.Ui.Appearance.ApplicationThemeManager.Apply(theme, Wpf.Ui.Controls.WindowBackdropType.None, updateAccent: false);
    }
}
