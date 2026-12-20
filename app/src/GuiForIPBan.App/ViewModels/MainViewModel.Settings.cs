using CommunityToolkit.Mvvm.Input;
using GuiForIPBan.Core;
using Wpf.Ui.Controls;

namespace GuiForIPBan.App.ViewModels;

public sealed partial class MainViewModel
{
    public List<Choice> LanguageChoices { get; } =
    [
        new(L.T("Wie Windows", "Like Windows"), UiLanguage.Auto),
        new("Deutsch", UiLanguage.German),
        new("English", UiLanguage.English),
    ];

    public List<Choice> ThemeChoices { get; } =
    [
        new(L.T("Wie Windows", "Like Windows"), ThemeMode.System),
        new(L.T("Hell", "Light"), ThemeMode.Light),
        new(L.T("Dunkel", "Dark"), ThemeMode.Dark),
    ];

    public List<Choice> StatsChoices { get; } =
    [
        new(L.T("7 Tage", "7 days"), 7),
        new(L.T("14 Tage", "14 days"), 14),
        new(L.T("30 Tage", "30 days"), 30),
    ];

    public UiLanguage LanguageValue
    {
        get => Settings.Language;
        set
        {
            if (Settings.Language == value) return;
            Settings.Language = value;
            SaveSettings();
            Show(L.T("Die Sprache wechselt beim nächsten Start.", "The language changes on the next start."));
        }
    }

    public ThemeMode ThemeValue
    {
        get => Settings.Theme;
        set
        {
            if (Settings.Theme == value) return;
            Settings.Theme = value;
            ThemeHelper.Apply(value);
            SaveSettings();
        }
    }

    public int StatsValue
    {
        get => Settings.StatsDays;
        set
        {
            if (Settings.StatsDays == value) return;
            Settings.StatsDays = value;
            SaveSettings();
            _ = RefreshAsync();
        }
    }

    public string FolderText => Install.Exists ? Install.Folder : L.T($"nicht gefunden ({Install.Folder})", $"not found ({Install.Folder})");
    public string AboutText => L.T($"Version {App.VersionText} · Oberfläche für IPBan. Liest und schreibt nur, was IPBan selbst dafür vorsieht.", $"Version {App.VersionText} · A front end for IPBan. Reads and writes only what IPBan itself provides for.");

    private void InitSettings()
    {
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Install)) OnPropertyChanged(nameof(FolderText));
        };
    }

    [RelayCommand]
    private async Task PickFolder()
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog { Title = L.T("IPBan-Ordner wählen (mit ipban.config)", "Choose the IPBan folder (with ipban.config)") };
        if (Directory.Exists(Install.Folder)) dlg.InitialDirectory = Install.Folder;
        if (dlg.ShowDialog() != true) return;
        if (!File.Exists(Path.Combine(dlg.FolderName, "ipban.config")))
        {
            Show(L.T("In diesem Ordner liegt keine ipban.config.", "There is no ipban.config in this folder."), InfoBarSeverity.Warning);
            return;
        }
        Settings.IpbanFolder = dlg.FolderName;
        SaveSettings();
        Install = Install.Find(Settings.IpbanFolder);
        Rows.Clear();
        await RefreshAsync();
    }

    [RelayCommand]
    private async Task AutoFolder()
    {
        Settings.IpbanFolder = "";
        SaveSettings();
        Install = Install.Find();
        Rows.Clear();
        await RefreshAsync();
    }

    [RelayCommand]
    private static void ResetWindow() => (System.Windows.Application.Current.MainWindow as MainWindow)?.ResetPlace();
}
