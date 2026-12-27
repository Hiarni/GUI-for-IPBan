using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GuiForIPBan.App.ViewModels;

namespace GuiForIPBan.App.Pages;

public partial class AddressesPage : Page
{
    public AddressesPage()
    {
        InitializeComponent();
        Language = App.Lang; // Frame gibt die Sprache des Fensters nicht weiter
        DataContext = App.Vm;
    }

    private List<IpRow> Selected => List.SelectedItems.OfType<IpRow>().ToList();

    private async void OnUnban(object sender, RoutedEventArgs e)
    {
        var rows = Selected.Where(r => r.IsBanned).ToList();
        if (rows.Count == 0)
        {
            App.Vm.Show(L.T("Keine der ausgewählten Adressen ist gesperrt.", "None of the selected addresses is banned."));
            return;
        }
        await App.Vm.UnbanAsync(rows);
    }

    private async void OnBan(object sender, RoutedEventArgs e)
    {
        var ips = Selected.Where(r => !r.IsBanned).Select(r => r.Ip).ToList();
        if (ips.Count == 0)
        {
            App.Vm.Show(L.T("Die ausgewählten Adressen sind schon gesperrt.", "The selected addresses are already banned."));
            return;
        }
        await App.Vm.BanAsync(ips);
    }

    private async void OnAllow(object sender, RoutedEventArgs e) => await App.Vm.AllowAsync(Selected);

    private void OnCopy(object sender, RoutedEventArgs e) => App.Vm.CopyIps(Selected);

    private void OnLookup(object sender, RoutedEventArgs e)
    {
        if (Selected.FirstOrDefault() is { } r) App.Vm.Lookup(r);
    }

    // nur anbieten, was zur Auswahl passt
    private void OnMenuOpened(object sender, RoutedEventArgs e)
    {
        var rows = Selected;
        MenuUnban.Visibility = rows.Any(r => r.IsBanned) ? Visibility.Visible : Visibility.Collapsed;
        MenuBan.Visibility = rows.Any(r => !r.IsBanned) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnDoubleClick(object sender, MouseButtonEventArgs e)
    {
        // das Ereignis kommt auch von Spaltenkopf, Bildlaufleiste und rechter Taste
        if (e.ChangedButton != MouseButton.Left || e.OriginalSource is not DependencyObject hit) return;
        if (ItemsControl.ContainerFromElement(List, hit) is ListViewItem { DataContext: IpRow r }) App.Vm.Lookup(r);
    }

    private void OnListKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete)
        {
            e.Handled = true;
            OnUnban(sender, e);
        }
        else if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            OnCopy(sender, e);
        }
    }
}
