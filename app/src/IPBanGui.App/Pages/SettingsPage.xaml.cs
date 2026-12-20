using System.Windows.Controls;

namespace IPBanGui.App.Pages;

public partial class SettingsPage : Page
{
    public SettingsPage()
    {
        InitializeComponent();
        DataContext = App.Vm;
    }
}
