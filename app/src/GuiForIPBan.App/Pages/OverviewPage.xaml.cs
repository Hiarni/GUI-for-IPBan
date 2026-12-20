using System.Windows;
using System.Windows.Controls;

namespace GuiForIPBan.App.Pages;

public partial class OverviewPage : Page
{
    public OverviewPage()
    {
        InitializeComponent();
        Language = App.Lang; // Frame gibt die Sprache des Fensters nicht weiter
        DataContext = App.Vm;
    }

    private void OnAllAddresses(object sender, RoutedEventArgs e)
    {
        App.Vm.AddressFilter = "Banned";
        App.Vm.GoTo(typeof(AddressesPage));
    }

    private void OnLog(object sender, RoutedEventArgs e)
    {
        App.Vm.LogFilter = "Events";
        App.Vm.GoTo(typeof(LogPage));
    }
}
