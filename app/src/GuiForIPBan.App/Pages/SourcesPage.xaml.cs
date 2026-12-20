using System.Windows.Controls;

namespace GuiForIPBan.App.Pages;

public partial class SourcesPage : Page
{
    public SourcesPage()
    {
        InitializeComponent();
        Language = App.Lang; // Frame gibt die Sprache des Fensters nicht weiter
        DataContext = App.Vm;
    }
}
