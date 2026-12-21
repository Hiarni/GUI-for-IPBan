using System.Windows;
using System.Windows.Controls;
using GuiForIPBan.Core;

namespace GuiForIPBan.App;

public static class Ask
{
    public static async Task<bool> YesAsync(string title, string text, string yes)
    {
        var box = new Wpf.Ui.Controls.MessageBox
        {
            Title = title,
            Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 460 },
            PrimaryButtonText = yes,
            CloseButtonText = L.T("Abbrechen", "Cancel"),
            Owner = Application.Current.MainWindow is { IsVisible: true } w ? w : null,
        };
        return await box.ShowDialogAsync() == Wpf.Ui.Controls.MessageBoxResult.Primary;
    }

    public static async Task<bool> FormAsync(string title, UIElement content, string ok, double width = 560)
    {
        var box = new Wpf.Ui.Controls.MessageBox
        {
            Title = title,
            Content = content,
            PrimaryButtonText = ok,
            CloseButtonText = L.T("Abbrechen", "Cancel"),
            MinWidth = width,
            MaxWidth = width + 80,
            Owner = Application.Current.MainWindow is { IsVisible: true } w ? w : null,
        };
        return await box.ShowDialogAsync() == Wpf.Ui.Controls.MessageBoxResult.Primary;
    }
}
