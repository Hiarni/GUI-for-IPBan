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

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // Unerwarteter Fehler in einem Knopf: melden statt das Programm still zu beenden
        DispatcherUnhandledException += (_, ex) =>
        {
            ex.Handled = true;
            LogError(ex.Exception);
            Vm?.Show(L.T("Unerwarteter Fehler: ", "Unexpected error: ") + ex.Exception.Message, Wpf.Ui.Controls.InfoBarSeverity.Error);
            if (Vm is null) System.Windows.MessageBox.Show(ex.Exception.Message, L.T("GUI für IPBan", "GUI for IPBan"));
        };
        TaskScheduler.UnobservedTaskException += (_, ex) => ex.SetObserved();

        // Nur eine Oberfläche: ein zweiter Start holt das laufende Fenster nach vorn
        _single = new SingleInstance();
        if (!_single.IsFirst)
        {
            _single.SignalFirst();
            _skipSave = true;
            Shutdown();
            return;
        }
        _single.OnShow(() => Dispatcher.Invoke(ShowMainWindow));

        var store = new SettingsStore();
        var settings = store.Load();
        L.Set(settings.Language);
        Thread.CurrentThread.CurrentCulture = L.Culture;
        Thread.CurrentThread.CurrentUICulture = L.Culture;

        Vm = new MainViewModel(store, settings);
        // Bindungen formatieren Zahlen und Zeiten sonst nach en-US; die Sprache vererbt sich auf alle Seiten
        Lang = System.Windows.Markup.XmlLanguage.GetLanguage(L.Culture.IetfLanguageTag);
        var window = new MainWindow { Language = Lang };
        MainWindow = window;
        Vm.Navigate += window.NavigateTo;
        ThemeHelper.Apply(settings.Theme);
        window.Loaded += (_, _) => ThemeHelper.Apply(Vm.Settings.Theme);
        window.Show();
        _ = Vm.StartAsync();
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

    public void ShowMainWindow()
    {
        if (MainWindow is not { } w) return;
        if (!w.IsVisible) w.Show();
        if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal;
        w.Activate();
        w.Topmost = true;
        w.Topmost = false;
        w.Focus();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _single?.Dispose();
        if (!_skipSave && Vm is not null) Vm.SaveSettings();
        base.OnExit(e);
    }
}

public static class ThemeHelper
{
    public static void Apply(ThemeMode mode)
    {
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
            theme = mode == ThemeMode.Light ? Wpf.Ui.Appearance.ApplicationTheme.Light : Wpf.Ui.Appearance.ApplicationTheme.Dark;
        }
        // Akzent setzt ThemeBrushes beim Wechsel selbst (Korall statt Windows-Akzentfarbe)
        Wpf.Ui.Appearance.ApplicationThemeManager.Apply(theme, Wpf.Ui.Controls.WindowBackdropType.None, updateAccent: false);
    }
}
