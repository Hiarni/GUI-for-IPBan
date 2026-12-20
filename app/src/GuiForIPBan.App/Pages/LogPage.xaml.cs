using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GuiForIPBan.App.ViewModels;

namespace GuiForIPBan.App.Pages;

public partial class LogPage : Page
{
    public LogPage()
    {
        InitializeComponent();
        Language = App.Lang; // Frame gibt die Sprache des Fensters nicht weiter
        DataContext = App.Vm;
        // Nur solange die Seite offen ist, liest das Auffrischen auch das Log
        Loaded += async (_, _) =>
        {
            App.Vm.LogActive = true;
            App.Vm.LogAppended += ScrollToEnd;
            await App.Vm.RefreshLogAsync(force: true);
            ScrollToEnd();
        };
        Unloaded += (_, _) =>
        {
            App.Vm.LogActive = false;
            App.Vm.LogAppended -= ScrollToEnd;
        };
    }

    private void ScrollToEnd()
    {
        if (!App.Vm.LogFollow || List.Items.Count == 0) return;
        List.ScrollIntoView(List.Items[^1]);
    }

    private void OnCopy(object sender, RoutedEventArgs e)
    {
        var rows = List.SelectedItems.OfType<LogRow>().OrderBy(r => r.Line.Time).ToList();
        if (rows.Count == 0) return;
        try { Clipboard.SetText(string.Join(Environment.NewLine, rows.Select(r => $"{r.Line.Time:yyyy-MM-dd HH:mm:ss}|{r.Level}|{r.Full}"))); }
        catch (System.Runtime.InteropServices.COMException) { }
    }

    private void OnListKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.C || Keyboard.Modifiers != ModifierKeys.Control) return;
        e.Handled = true;
        OnCopy(sender, e);
    }
}
