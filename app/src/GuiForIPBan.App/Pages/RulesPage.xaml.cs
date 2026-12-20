using System.Windows.Controls;

namespace GuiForIPBan.App.Pages;

public partial class RulesPage : Page
{
    public RulesPage()
    {
        InitializeComponent();
        Language = App.Lang; // Frame gibt die Sprache des Fensters nicht weiter
        DataContext = App.Vm;
    }
}
