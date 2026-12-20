using System.Windows;
using IPBanGui.App.Pages;
using IPBanGui.Core;
using Wpf.Ui.Controls;

namespace IPBanGui.App;

public partial class MainWindow : FluentWindow
{
    private const double DefaultWidth = 1320, DefaultHeight = 860;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = App.Vm;
        RestorePlace(App.Vm.Settings.Window);
        // Startseite nicht speichern: immer die Übersicht (Gimbo-Oberflaeche.md)
        Loaded += (_, _) =>
        {
            RootNavigation.Navigate(StartPage());
            RootNavigation.IsPaneOpen = App.Vm.Settings.SidebarOpen;
            RootNavigation.PaneOpened += (_, _) => App.Vm.Settings.SidebarOpen = true;
            RootNavigation.PaneClosed += (_, _) => App.Vm.Settings.SidebarOpen = false;
        };
        Closing += (_, _) =>
        {
            if (IsLoaded) App.Vm.Settings.Window = CurrentPlace();
        };
    }

    private void OnExitClick(object sender, RoutedEventArgs e) => Close();

    /// <summary>Immer die Übersicht; nur für Screenshots und Tests lässt sich mit --page Rules usw. eine andere wählen.</summary>
    private static Type StartPage()
    {
        var args = Environment.GetCommandLineArgs();
        var i = Array.IndexOf(args, "--page");
        var name = i > 0 && i + 1 < args.Length ? args[i + 1] : "";
        return typeof(OverviewPage).Assembly.GetType($"IPBanGui.App.Pages.{name}Page") is { } t && t.IsSubclassOf(typeof(System.Windows.Controls.Page)) ? t : typeof(OverviewPage);
    }

    public void NavigateTo(Type page) => RootNavigation.Navigate(page);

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
