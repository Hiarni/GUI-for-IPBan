using System.Windows;
using System.Windows.Controls;
using GuiForIPBan.App.Pages;
using GuiForIPBan.Core;
using Wpf.Ui.Controls;
using Page = System.Windows.Controls.Page;
using RadioButton = System.Windows.Controls.RadioButton;

namespace GuiForIPBan.App;

public partial class MainWindow : FluentWindow
{
    private const double DefaultWidth = 1320, DefaultHeight = 860;

    private readonly Dictionary<Type, Page> _pages = [];

    public MainWindow()
    {
        InitializeComponent();
        DataContext = App.Vm;
        RestorePlace(App.Vm.Settings.Window);
        RestoreState = WindowState == WindowState.Maximized ? WindowState.Maximized : WindowState.Normal;
        foreach (var tab in AllTabs()) tab.Checked += (_, _) => Show(tab.Tag as string);
        // Kein Zurück per Rücktaste oder Maustaste: die Reiter sind die einzige Navigation
        Host.Navigated += (_, _) => { while (Host.CanGoBack) Host.RemoveBackEntry(); };
        // Startseite nicht speichern: immer die Übersicht (Gimbo-Oberflaeche.md)
        Loaded += (_, _) => NavigateTo(StartPage());
        Closing += (_, e) =>
        {
            if (IsLoaded) App.Vm.Settings.Window = CurrentPlace();
            if (App.ReallyClosing) return;
            var s = App.Vm.Settings;
            if (s.CloseToTray && s.ShowTrayIcon)
            {
                // nur verstecken: IPBan-Zustand und Hinweise laufen im Infobereich weiter
                e.Cancel = true;
                Hide();
                HiddenToTray?.Invoke();
                return;
            }
            App.QuitWhileClosing();
        };
        StateChanged += (_, _) =>
        {
            if (WindowState != WindowState.Minimized) RestoreState = WindowState;
            else if (App.Vm.Settings.MinimizeToTray && App.Vm.Settings.ShowTrayIcon)
            {
                Hide();
                HiddenToTray?.Invoke();
            }
        };
    }

    /// <summary>Zustand vor dem Minimieren, damit ein maximiertes Fenster maximiert zurückkommt.</summary>
    public WindowState RestoreState { get; private set; } = WindowState.Normal;

    /// <summary>Fenster liegt jetzt nur noch im Infobereich.</summary>
    public event Action? HiddenToTray;

    private IEnumerable<RadioButton> AllTabs() => Tabs.Children.OfType<RadioButton>().Append(SettingsTab);

    private static Type? PageType(string? name) =>
        typeof(OverviewPage).Assembly.GetType($"GuiForIPBan.App.Pages.{name}Page") is { } t && t.IsSubclassOf(typeof(Page)) ? t : null;

    /// <summary>Immer die Übersicht; nur für Screenshots und Tests lässt sich mit --page Rules usw. eine andere wählen.</summary>
    private static Type StartPage()
    {
        var args = Environment.GetCommandLineArgs();
        var i = Array.IndexOf(args, "--page");
        return (i > 0 && i + 1 < args.Length ? PageType(args[i + 1]) : null) ?? typeof(OverviewPage);
    }

    private void Show(string? name)
    {
        if (PageType(name) is not { } type) return;
        // Seiten bleiben erhalten (Bildlauf, Eingaben); alle hängen am selben Ansichtsmodell
        if (!_pages.TryGetValue(type, out var page)) _pages[type] = page = (Page)Activator.CreateInstance(type)!;
        if (!ReferenceEquals(Host.Content, page)) Host.Navigate(page);
    }

    /// <summary>Wechselt zur Seite und markiert ihren Reiter (auch wenn die Seite von einem Knopf aus geöffnet wird).</summary>
    public void NavigateTo(Type page)
    {
        var name = page.Name[..^"Page".Length];
        if (AllTabs().FirstOrDefault(t => (t.Tag as string) == name) is { } tab)
        {
            if (tab.IsChecked == true) Show(name);
            else tab.IsChecked = true;
        }
    }

    private WindowPlace CurrentPlace()
    {
        var r = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
        return new WindowPlace { Left = r.Left, Top = r.Top, Width = r.Width, Height = r.Height, Maximized = WindowState == WindowState.Maximized };
    }

    // shortcut: prüft nur gegen die Fläche aller Bildschirme zusammen, nicht je Bildschirm; reicht für abgesteckte Zweitbildschirme.
    private void RestorePlace(WindowPlace? p)
    {
        if (p is null || p.Width < MinWidth || p.Height < MinHeight) return;
        var screen = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        var title = new Rect(p.Left + 40, p.Top, Math.Max(1, p.Width - 80), 32);
        if (!screen.IntersectsWith(title)) return;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = p.Left;
        Top = p.Top;
        Width = p.Width;
        Height = p.Height;
        if (p.Maximized) WindowState = WindowState.Maximized;
    }

    /// <summary>Ursprüngliche Größe, mittig auf dem Arbeitsbereich, nicht maximiert (Karte „Fenstergröße“).</summary>
    public void ResetPlace()
    {
        WindowState = WindowState.Normal;
        var area = SystemParameters.WorkArea;
        Width = Math.Min(DefaultWidth, area.Width);
        Height = Math.Min(DefaultHeight, area.Height);
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + (area.Height - Height) / 2;
    }
}
