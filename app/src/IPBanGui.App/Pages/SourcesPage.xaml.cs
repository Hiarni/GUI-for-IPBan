using System.Windows.Controls;

namespace IPBanGui.App.Pages;

public partial class SourcesPage : Page
{
    public SourcesPage()
    {
        InitializeComponent();
        DataContext = App.Vm;
    }
}
