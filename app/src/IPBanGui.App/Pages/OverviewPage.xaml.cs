using System.Windows;
using System.Windows.Controls;

namespace IPBanGui.App.Pages;

public partial class OverviewPage : Page
{
    public OverviewPage()
    {
        InitializeComponent();
        DataContext = App.Vm;
    }

    private void OnAllAddresses(object sender, RoutedEventArgs e)
    {
        App.Vm.AddressFilter = "Banned";
        App.Vm.GoTo(typeof(AddressesPage));
    }
}
