using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using GuiForIPBan.App.Controls;
using Wpf.Ui.Controls;

namespace GuiForIPBan.App.Views;

/// <summary>Nimmt keinen Fokus, schließt nach 9 s (nicht, solange die Maus darauf ist), höchstens drei übereinander.</summary>
public partial class Toast : Window
{
    private static readonly List<Toast> Open = [];
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(9) };
    private readonly Action? _click;
    private readonly Action? _action;
    private bool _closing;

    private Toast(string title, string text, UiTone tone, SymbolRegular icon, Action? click, string? actionText, Action? action)
    {
        InitializeComponent();
        Language = App.Lang;
        _click = click;
        _action = action;
        AppLbl.Text = L.T("GUI für IPBan", "GUI for IPBan");
        TitleLbl.Text = title;
        TextLbl.Text = text;
        TextLbl.Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
        SymbolIco.Symbol = icon;
        SymbolIco.SetResourceReference(ForegroundProperty, UiTheme.Key(tone));
        Head.SetResourceReference(BackgroundProperty, UiTheme.FillKey(tone));
        CloseBtn.ToolTip = L.T("Schließen", "Close");
        System.Windows.Automation.AutomationProperties.SetName(CloseBtn, L.T("Schließen", "Close"));
        if (actionText is not null && action is not null)
        {
            ActionBtn.Content = actionText;
            ActionBtn.Visibility = Visibility.Visible;
        }

        SourceInitialized += (_, _) =>
        {
            // nie den Fokus nehmen und nicht in Alt+Tab
            var h = new WindowInteropHelper(this).Handle;
            SetWindowLong(h, GwlExStyle, GetWindowLong(h, GwlExStyle) | WsExNoActivate | WsExToolWindow);
        };
        Loaded += (_, _) =>
        {
            Place();
            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)));
        };
        _timer.Tick += (_, _) => FadeOut();
        MouseEnter += (_, _) => _timer.Stop();
        MouseLeave += (_, _) =>
        {
            _timer.Stop();
            if (!_closing) _timer.Start();
        };
        MouseLeftButtonUp += (_, e) =>
        {
            if (e.OriginalSource is DependencyObject d && IsInside<System.Windows.Controls.Button>(d)) return;
            _click?.Invoke();
            FadeOut();
        };
        Closed += (_, _) =>
        {
            _timer.Stop();
            Open.Remove(this);
            Restack();
        };
    }

    /// <summary>Hinweis zeigen; bei drei offenen wird der älteste geschlossen.</summary>
    public static void Show(string title, string text, UiTone tone = UiTone.Accent, SymbolRegular icon = SymbolRegular.ShieldCheckmark24,
        Action? click = null, string? actionText = null, Action? action = null)
    {
        if (Application.Current?.Dispatcher is not { } d) return;
        d.BeginInvoke(() =>
        {
            if (Open.Count >= 3) Open[0].FadeOut();
            var t = new Toast(title, text, tone, icon, click, actionText, action) { Opacity = 0 };
            Open.Add(t);
            t.Show();
            t._timer.Start();
        });
    }

    /// <summary>Alle offenen Hinweise schließen (beim Beenden).</summary>
    public static void CloseAll()
    {
        foreach (var t in Open.ToList()) t.Close();
    }

    private void Place() => Restack();

    private static void Restack()
    {
        if (Open.LastOrDefault(t => t.IsLoaded) is not { } any) return;
        var area = Services.ScreenArea.WorkArea(any);
        double bottom = area.Bottom - 4;
        for (int i = Open.Count - 1; i >= 0; i--)
        {
            var t = Open[i];
            if (!t.IsLoaded) continue;
            t.Left = area.Right - t.ActualWidth - 4;
            t.Top = bottom - t.ActualHeight;
            // der Schattenrand (16 px) darf sich überlappen
            bottom = t.Top + 24;
        }
    }

    private void FadeOut()
    {
        if (_closing) return;
        _closing = true;
        _timer.Stop();
        var fade = new DoubleAnimation(Opacity, 0, TimeSpan.FromMilliseconds(160));
        fade.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, fade);
    }

    private void OnClose(object sender, RoutedEventArgs e) => FadeOut();

    private void OnAction(object sender, RoutedEventArgs e)
    {
        _action?.Invoke();
        FadeOut();
    }

    private static bool IsInside<T>(DependencyObject d) where T : DependencyObject
    {
        for (var x = d; x is not null; x = x is System.Windows.Media.Visual or System.Windows.Media.Media3D.Visual3D ? System.Windows.Media.VisualTreeHelper.GetParent(x) : LogicalTreeHelper.GetParent(x))
            if (x is T) return true;
        return false;
    }

    private const int GwlExStyle = -20, WsExNoActivate = 0x08000000, WsExToolWindow = 0x00000080;
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr h, int index, int value);
}
