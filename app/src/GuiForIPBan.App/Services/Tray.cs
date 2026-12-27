using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using GuiForIPBan.App.Controls;
using GuiForIPBan.App.Pages;
using GuiForIPBan.App.ViewModels;
using Wpf.Ui.Controls;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;
using MenuItem = System.Windows.Controls.MenuItem;

namespace GuiForIPBan.App.Services;

/// <summary>Ein farbiger Punkt am Symbol zeigt, wenn IPBan nicht schützt: gelb angehalten, rot fehlt.</summary>
public sealed class Tray : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly MainViewModel _vm;
    private readonly Action _open;
    private readonly Action<Type> _openPage;
    private readonly Action _exit;
    private readonly Drawing.Icon _plain;
    private Drawing.Icon? _marked;
    private string _markedTone = "";
    private ContextMenu? _menu;

    public Tray(MainViewModel vm, Action open, Action<Type> openPage, Action exit)
    {
        _vm = vm;
        _open = open;
        _openPage = openPage;
        _exit = exit;
        var stream = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/GuiForIPBan.ico"))?.Stream;
        _plain = stream is not null ? new Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize) : Drawing.SystemIcons.Application;
        _icon = new Forms.NotifyIcon { Icon = _plain, Text = Title };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) _open();
            else if (e.Button == Forms.MouseButtons.Right) ShowMenu();
        };
        // Startet der Explorer neu, legt NotifyIcon das Symbol auf diese Nachricht hin neu an. Windows hält sie von
        // Programmen mit Adminrechten fern, solange sie nicht ausdrücklich erlaubt ist (1 = MSGFLT_ADD).
        ChangeWindowMessageFilter(RegisterWindowMessage("TaskbarCreated"), 1);
        Update();
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern uint RegisterWindowMessage(string name);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool ChangeWindowMessageFilter(uint message, uint flag);

    private static string Title => L.T("GUI für IPBan", "GUI for IPBan");

    public bool Visible
    {
        get => _icon.Visible;
        set => _icon.Visible = value;
    }

    public void Update()
    {
        var text = $"{Title} · {_vm.StatusTitle}";
        if (_vm.IsRunning) text += L.T($" · {_vm.BannedCount:N0} gesperrt", $" · {_vm.BannedCount:N0} banned");
        _icon.Text = text.Length > 127 ? text[..127] : text;
        var tone = _vm.StatusTone is "Warn" or "Error" ? _vm.StatusTone : "";
        if (tone == "") _icon.Icon = _plain;
        else
        {
            if (_marked is null || _markedTone != tone)
            {
                _marked?.Dispose();
                _marked = Mark(_plain, tone == "Error" ? Drawing.Color.FromArgb(0xE0, 0x5A, 0x5A) : Drawing.Color.FromArgb(0xE0, 0xB0, 0x50));
                _markedTone = tone;
            }
            _icon.Icon = _marked;
        }
    }

    private static Drawing.Icon Mark(Drawing.Icon icon, Drawing.Color color)
    {
        using var bmp = icon.ToBitmap();
        using (var g = Drawing.Graphics.FromImage(bmp))
        {
            g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
            float d = bmp.Width * 0.5f, x = bmp.Width - d, y = bmp.Height - d;
            using var ring = new Drawing.SolidBrush(Drawing.Color.FromArgb(0x10, 0x12, 0x18));
            using var dot = new Drawing.SolidBrush(color);
            g.FillEllipse(ring, x - 1, y - 1, d + 1, d + 1);
            g.FillEllipse(dot, x + 0.5f, y + 0.5f, d - 2, d - 2);
        }
        var handle = bmp.GetHicon();
        try
        {
            using var temp = Drawing.Icon.FromHandle(handle);
            return (Drawing.Icon)temp.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }


    private void ShowMenu()
    {
        if (_menu?.IsOpen == true) _menu.IsOpen = false;
        var menu = BuildMenu();
        menu.Placement = PlacementMode.MousePoint;
        menu.Closed += (_, _) =>
        {
            if (_menu == menu) _menu = null;
        };
        _menu = menu;
        menu.IsOpen = true;
        // Ohne Vordergrund schließt das Menü nicht, wenn man daneben klickt, und Pfeiltasten und Esc gehen nicht.
        if (PresentationSource.FromVisual(menu) is HwndSource source) SetForegroundWindow(source.Handle);
    }

    internal ContextMenu BuildMenu()
    {
        var menu = new ContextMenu { MinWidth = 260 };
        menu.Items.Add(StatusItem());
        menu.Items.Add(new Separator());

        var open = Item(L.T("Öffnen", "Open"), SymbolRegular.WindowNew24, _open);
        open.FontWeight = FontWeights.SemiBold;
        menu.Items.Add(open);
        menu.Items.Add(Item(L.T("Adressen", "Addresses"), SymbolRegular.ShieldGlobe24, () => _openPage(typeof(AddressesPage))));
        menu.Items.Add(Item(L.T("Protokoll", "Log"), SymbolRegular.DocumentText24, () => _openPage(typeof(LogPage))));
        menu.Items.Add(new Separator());

        if (_vm.ServiceState == Core.ServiceState.Stopped)
            menu.Items.Add(Item(L.T("IPBan starten", "Start IPBan"), SymbolRegular.Play24, () => _vm.StartServiceCommand.Execute(null), _vm.CanStart));
        else if (_vm.ServiceState == Core.ServiceState.Running)
        {
            menu.Items.Add(Item(L.T("IPBan neu starten", "Restart IPBan"), SymbolRegular.ArrowClockwise24, () => _vm.RestartServiceCommand.Execute(null), !_vm.ServiceBusy));
            // Anhalten fragt nach: das Fenster muss dafür offen sein
            menu.Items.Add(Item(L.T("IPBan anhalten …", "Stop IPBan …"), SymbolRegular.Stop24, () =>
            {
                _open();
                _vm.StopServiceCommand.Execute(null);
            }, _vm.CanStop));
        }
        menu.Items.Add(Item(L.T("Einstellungen", "Settings"), SymbolRegular.Settings24, () => _openPage(typeof(SettingsPage))));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item(L.T("Beenden", "Exit"), SymbolRegular.Power24, _exit));
        return menu;
    }

    private static MenuItem Item(string text, SymbolRegular icon, Action click, bool enabled = true)
    {
        var item = new MenuItem
        {
            Header = text.Replace("_", "__"),
            IsEnabled = enabled,
            Icon = new SymbolIcon { Symbol = icon, FontSize = 16 },
        };
        item.Click += (_, _) => click();
        return item;
    }

    /// <summary>Oberste Zeile: Zustand des Dienstes und die Zahlen, nicht anklickbar.</summary>
    private MenuItem StatusItem()
    {
        var panel = new StackPanel { Margin = new Thickness(0, 2, 0, 2) };
        panel.Children.Add(new System.Windows.Controls.TextBlock { Text = _vm.StatusTitle, FontWeight = FontWeights.SemiBold });
        var detail = new System.Windows.Controls.TextBlock
        {
            Text = L.T($"{_vm.BannedCount:N0} gesperrt  ·  {_vm.WatchedCount:N0} beobachtet", $"{_vm.BannedCount:N0} banned  ·  {_vm.WatchedCount:N0} watched"),
            FontSize = 11.5,
            Margin = new Thickness(0, 2, 0, 0),
            Foreground = ThemeBrushes.TextTertiary,
        };
        panel.Children.Add(detail);
        var icon = new SymbolIcon { Symbol = _vm.StatusIcon, FontSize = 16 };
        icon.Foreground = _vm.StatusTone switch
        {
            "Ok" => ThemeBrushes.Ok,
            "Warn" => ThemeBrushes.Warn,
            "Error" => ThemeBrushes.Err,
            _ => ThemeBrushes.Info,
        };
        return new MenuItem
        {
            Header = panel,
            Icon = icon,
            Focusable = false,
            IsHitTestVisible = false,
            StaysOpenOnClick = true,
        };
    }

    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr hIcon);

    public void Dispose()
    {
        _menu?.SetCurrentValue(ContextMenu.IsOpenProperty, false);
        _icon.Visible = false;
        _icon.Dispose();
        _marked?.Dispose();
    }
}
