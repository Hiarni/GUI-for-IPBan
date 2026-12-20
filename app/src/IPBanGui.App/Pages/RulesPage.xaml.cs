using System.Windows.Controls;

namespace IPBanGui.App.Pages;

public partial class RulesPage : Page
{
    public RulesPage()
    {
        InitializeComponent();
        DataContext = App.Vm;
    }
}
