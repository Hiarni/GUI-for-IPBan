using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using IPBanGui.App.ViewModels;

namespace IPBanGui.App.Pages;

public partial class ListsPage : Page
{
    public ListsPage()
    {
        InitializeComponent();
        DataContext = App.Vm;
    }

    private async void OnRemove(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: ListEntry entry } el) return;
        // Welche Liste? Das ItemsControl darüber trägt den Schlüssel im Tag.
        DependencyObject? d = el;
        while (d is not null && d is not ItemsControl { Tag: string }) d = VisualTreeHelper.GetParent(d);
        if (d is ItemsControl { Tag: string key }) await App.Vm.RemoveFromListAsync(key, entry);
    }

    private void OnWhiteKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        App.Vm.AddWhiteCommand.Execute(null);
    }

    private void OnBlackKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        App.Vm.AddBlackCommand.Execute(null);
    }
}
