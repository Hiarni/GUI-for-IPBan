using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GuiForIPBan.App.Services;
using GuiForIPBan.Core;
using Wpf.Ui.Controls;

namespace GuiForIPBan.App.ViewModels;

public sealed partial class MainViewModel
{

    public event Action? TrayChanged;

    public bool ShowTrayIcon
    {
        get => Settings.ShowTrayIcon;
        set
        {
            if (Settings.ShowTrayIcon == value) return;
            Settings.ShowTrayIcon = value;
            SaveSettings();
            OnPropertyChanged();
            TrayChanged?.Invoke();
        }
    }

    public bool CloseToTray { get => Settings.CloseToTray; set => SetSetting(() => Settings.CloseToTray = value); }
    public bool MinimizeToTray { get => Settings.MinimizeToTray; set => SetSetting(() => Settings.MinimizeToTray = value); }
    public bool NotifyBans { get => Settings.NotifyBans; set => SetSetting(() => Settings.NotifyBans = value); }

    private void SetSetting(Action change, [System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        change();
        SaveSettings();
        OnPropertyChanged(name);
    }

    public event Action<IReadOnlyList<string>>? NewBans;

    /// <summary>Der Dienst lief und steht jetzt (angehalten oder abgestürzt).</summary>
    public event Action? ServiceDropped;

    private HashSet<string>? _knownBans;
    private string _knownFolder = "";
    private readonly HashSet<string> _ownBans = new(StringComparer.OrdinalIgnoreCase);
    private ServiceState _lastState = ServiceState.Missing;

    /// <summary>Über die Oberfläche gesperrt: dafür keinen Hinweis „Neue Sperre“.</summary>
    private void MarkOwnBans(IEnumerable<string> ips)
    {
        foreach (var ip in ips) _ownBans.Add(ip);
    }

    private void MarkOwnStop() => _lastState = ServiceState.Stopped;

    /// <summary>Das erste Einlesen eines Ordners ist die Ausgangslage, sonst wären nach einem Wechsel alle Sperren „neu“.</summary>
    private void WatchChanges(string folder)
    {
        var banned = new HashSet<string>(_entries.Where(e => e.IsBanned).Select(e => e.Ip), StringComparer.OrdinalIgnoreCase);
        var sameFolder = string.Equals(folder, _knownFolder, StringComparison.OrdinalIgnoreCase) && folder == Install.Folder;
        if (_knownBans is not null && sameFolder && DbError.Length == 0)
        {
            var fresh = banned.Where(ip => !_knownBans.Contains(ip) && !_ownBans.Contains(ip)).ToList();
            if (fresh.Count > 0) NewBans?.Invoke(fresh);
        }
        if (DbError.Length == 0 && folder == Install.Folder)
        {
            _knownBans = banned;
            _knownFolder = folder;
            _ownBans.ExceptWith(banned); // ab jetzt in der Ausgangslage
        }
        // nur ein Wechsel von „läuft“ zu „steht“ zählt, nicht das eigene Anhalten über die Oberfläche
        if (_lastState == ServiceState.Running && ServiceState is ServiceState.Stopped or ServiceState.Missing && !ServiceBusy) ServiceDropped?.Invoke();
        _lastState = ServiceState;
    }


    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AutostartText))]
    private bool _autostartOn;

    /// <summary>Für den Schalter: setzt den Autostart (mit Rückfrage), zeigt danach immer den echten Stand.</summary>
    public bool AutostartSwitch
    {
        get => AutostartOn;
        set => _ = SetAutostartAsync(value);
    }

    public bool StartMinimized
    {
        get => Settings.StartMinimized;
        set
        {
            if (Settings.StartMinimized == value) return;
            Settings.StartMinimized = value;
            SaveSettings();
            OnPropertyChanged();
            // Aufgabe mit dem neuen Startschalter neu schreiben
            if (Environment.ProcessPath is { } exe && Autostart.IsOnForThisExe && !Autostart.Enable(exe, value))
                Show(L.T("Die Aufgabe für den Autostart ließ sich nicht ändern. Bitte den Autostart aus- und wieder einschalten.", "The autostart task could not be changed. Please turn autostart off and on again."), InfoBarSeverity.Warning);
        }
    }

    public string AutostartText => AutostartOn
        ? L.T($"Startet beim Anmelden ohne UAC-Abfrage über die Aufgabenplanung ({Autostart.TaskName}).", $"Starts at sign-in without a UAC prompt through Task Scheduler ({Autostart.TaskName}).")
        : L.T("Läuft dann still im Infobereich mit und meldet auf Wunsch neue Sperren. Geht mit der installierten Fassung (Setup).", "Then runs quietly in the notification area and optionally reports new bans. Works with the installed copy (setup).");

    public string InstallText => Environment.ProcessPath is not { } exe ? ""
        : AppUpdate.IsInstalled(exe)
            ? L.T($"Installiert in {Path.GetDirectoryName(exe)}. Entfernen über Windows-Einstellungen → Apps.", $"Installed in {Path.GetDirectoryName(exe)}. Uninstall through Windows Settings → Apps.")
            : L.T($"Portable Fassung aus {Path.GetDirectoryName(exe)}. Für den Autostart das Setup verwenden.", $"Portable copy from {Path.GetDirectoryName(exe)}. Use the setup for autostart.");

    private void InitApp()
    {
        AutostartOn = Autostart.IsOnForThisExe;
        var last = Settings.LastUpdateCheck;
        UpdateText = last == default ? L.T("Noch nicht geprüft.", "Not checked yet.")
            : last.Date == DateTime.Today ? L.T($"Zuletzt geprüft um {last:HH:mm}.", $"Last checked at {last:HH:mm}.")
            : L.T($"Zuletzt geprüft am {last:dd.MM.yyyy}.", $"Last checked on {last:dd/MM/yyyy}.");
    }

    /// <summary>
    /// Bis 1.1.4 ging der Autostart auch portabel; so eine Aufgabe startet weiter mit Adminrechten und muss weg, auch wenn
    /// inzwischen die installierte Fassung läuft.
    /// </summary>
    private void DropPortableAutostart()
    {
        if (!IsAdmin || Autostart.TaskCommand() is not { } command || AppUpdate.IsInstalled(command)) return;
        Autostart.Disable();
        AutostartOn = Autostart.IsOnForThisExe;
        OnPropertyChanged(nameof(AutostartSwitch));
        if (Autostart.TaskCommand() is not null)
        {
            Tell(L.T("Autostart nicht entfernt", "Autostart not removed"),
                L.T($"Eine portable Fassung startet noch mit Windows, das ist nicht sicher. Bitte die Aufgabe „{Autostart.TaskName}“ in der Aufgabenplanung löschen.",
                    $"A portable copy still starts with Windows, which is not safe. Please delete the task “{Autostart.TaskName}” in Task Scheduler."));
            return;
        }
        Tell(L.T("Autostart ausgeschaltet", "Autostart turned off"), Installed
            ? L.T("Der Autostart gehörte zu einer portablen Fassung, für die er nicht sicher ist. Unter „Einstellungen“ lässt er sich für diese Installation einschalten.",
                  "Autostart belonged to a portable copy, for which it is not safe. It can be turned on for this installation under “Settings”.")
            : L.T("Der Autostart ist aus: Für die portable Fassung ist er nicht sicher. Mit dem Setup installiert geht er wieder.", "Autostart is off: it is not safe for the portable copy. It works again once installed with the setup."));

        void Tell(string title, string text)
        {
            if (App.StartsHidden) Views.Toast.Show(title, text);
            else Show(text, InfoBarSeverity.Warning);
        }
    }

    /// <summary>Nur für eine EXE, die allein Administratoren ändern können: sie startet beim Anmelden mit Adminrechten.</summary>
    public async Task SetAutostartAsync(bool on)
    {
        await Task.Yield();
        try
        {
            if (!on)
            {
                Autostart.Disable();
                return;
            }
            if (!NeedAdmin() || Environment.ProcessPath is not { } exe) return;
            if (AppUpdate.IsDevBuild(exe))
            {
                Show(L.T("Die Entwicklungsfassung kommt nicht in den Autostart.", "The development build is not added to autostart."), InfoBarSeverity.Warning);
                return;
            }
            if (!AppUpdate.IsInstalled(exe) && SecureLocation.IsSecure(exe))
            {
                Show(L.T("Den Autostart gibt es nur mit der installierten Fassung: Die portable EXE entpackt Teile in den Temp-Ordner, den auch andere Programme ändern dürfen. Bitte GUI für IPBan mit dem Setup installieren.",
                         "Autostart works only with the installed copy: the portable EXE unpacks parts of itself to the temp folder, which other programs may change too. Please install GUI for IPBan with the setup."), InfoBarSeverity.Warning);
                return;
            }
            if (!SecureLocation.IsSecure(exe))
            {
                if (AppUpdate.IsInstalled(exe))
                    Show(L.T("Der Installationsordner lässt sich auch von anderen Programmen ändern. Mit Adminrechten beim Anmelden zu starten wäre dort unsicher. Bitte unter C:\\Programme neu installieren.",
                             "Other programs may change the installation folder too. Starting with admin rights at sign-in would be unsafe there. Please reinstall under C:\\Program Files."), InfoBarSeverity.Warning);
                else Show(L.T("Die portable Fassung liegt in einem Ordner, den auch andere Programme ändern dürfen. Mit Adminrechten beim Anmelden zu starten wäre dort unsicher. Bitte GUI für IPBan mit dem Setup installieren.",
                         "The portable copy sits in a folder that other programs may change too. Starting it with admin rights at sign-in would be unsafe there. Please install GUI for IPBan with the setup."), InfoBarSeverity.Warning);
                return;
            }
            if (!Autostart.Enable(exe, Settings.StartMinimized))
                Show(L.T("Windows hat die Aufgabe für den Autostart abgelehnt.", "Windows refused the autostart task."), InfoBarSeverity.Error);
        }
        finally
        {
            AutostartOn = Autostart.IsOnForThisExe;
            OnPropertyChanged(nameof(AutostartSwitch));
        }
    }


    public List<Choice> UpdateChoices { get; } =
    [
        new(L.T("Nur per Knopf", "Only on request"), UpdateMode.Manual),
        new(L.T("Suchen und Bescheid geben", "Check and notify"), UpdateMode.Notify),
        new(L.T("Automatisch installieren", "Install automatically"), UpdateMode.Automatic),
    ];

    public UpdateMode UpdateValue { get => Settings.Updates; set => SetSetting(() => Settings.Updates = value); }

    [ObservableProperty] private string _updateText = "";
    [ObservableProperty] private string _updateBadge = "";
    [ObservableProperty] private string _updateTone = "Neutral";
    [ObservableProperty] private bool _updateBusy;

    private AppRelease? _release;

    // nach einem Fehlschlag nicht jede Stunde alles neu laden; der Knopf geht immer
    private DateTime _autoPausedUntil;

    /// <summary>Mit dem Setup installiert (aktualisiert sich über das Setup), sonst portabel (tauscht die EXE).</summary>
    private static bool Installed => Environment.ProcessPath is { } p && AppUpdate.IsInstalled(p);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UpdateNewsTitle), nameof(UpdateNews), nameof(HasUpdateNews))]
    private bool _updateReady;

    public event Action<string>? UpdateFound;

    public string VersionLine => L.T($"GUI für IPBan {App.VersionText}", $"GUI for IPBan {App.VersionText}");
    public string UpdateNewsTitle => L.T("Das ist neu", "Release highlights") + " · v" + _release?.VersionText;
    public string UpdateNews => string.Join("\n", (_release?.News ?? []).Select(n => "✓  " + n));
    public bool HasUpdateNews => UpdateReady && _release?.News is { Length: > 0 };

    /// <summary>Beim Start und stündlich: alle 6 Stunden suchen, je nach Einstellung.</summary>
    public async Task CheckUpdateAutoAsync()
    {
        if (Settings.Updates == UpdateMode.Manual) return;
        if (DateTime.Now - Settings.LastUpdateCheck >= TimeSpan.FromHours(6)) await CheckUpdate(quiet: true);
        InstallIfAutomatic();
    }

    /// <summary>Nur einspielen, wenn niemand damit arbeitet (Fenster versteckt oder minimiert, kein Dialog offen).</summary>
    public void InstallIfAutomatic()
    {
        if (Settings.Updates != UpdateMode.Automatic || !UpdateReady || DateTime.Now < _autoPausedUntil || _release?.SignedFor(Installed) != true || UpdateBusy) return;
        var app = System.Windows.Application.Current;
        var main = app.MainWindow;
        var idle = main is null || !main.IsVisible || main.WindowState == System.Windows.WindowState.Minimized;
        if (idle && app.Windows.OfType<System.Windows.Window>().All(w => w == main || w is Views.Toast || !w.IsVisible))
            _ = InstallUpdate();
    }

    [RelayCommand]
    private Task CheckUpdateNow() => CheckUpdate(quiet: false);

    private async Task CheckUpdate(bool quiet)
    {
        if (UpdateBusy) return;
        UpdateBusy = true;
        UpdateText = L.T("Suche nach Updates …", "Checking for updates …");
        UpdateBadge = "";
        UpdateTone = "Neutral";
        try
        {
            using var http = AppUpdate.CreateClient();
            var r = await AppUpdate.CheckAsync(http);
            // erst nach Erfolg: ohne Netz beim Anmelden soll der nächste Stundentakt es wieder versuchen
            Settings.LastUpdateCheck = DateTime.Now;
            SaveSettings();
            _release = r is not null && r.Version > AppUpdate.Norm(new Version(App.VersionText)) ? r : null;
            UpdateReady = _release is not null;
            // bleibt UpdateReady true, meldet es ein neueres Release nicht von selbst
            OnPropertyChanged(nameof(UpdateNewsTitle));
            OnPropertyChanged(nameof(UpdateNews));
            OnPropertyChanged(nameof(HasUpdateNews));
            if (_release is null)
            {
                UpdateText = L.T($"Zuletzt geprüft um {DateTime.Now:HH:mm}.", $"Last checked at {DateTime.Now:HH:mm}.");
                UpdateBadge = L.T("Aktuell", "Up to date");
                UpdateTone = "Ok";
            }
            else if (!_release.SignedFor(Installed))
            {
                UpdateText = L.T($"Version {_release.VersionText} ist da, hat aber keine gültige Signatur und wird nicht installiert.", $"Version {_release.VersionText} is out but has no valid signature and is not installed.");
                UpdateBadge = L.T("Signatur ungültig", "Invalid signature");
                UpdateTone = "Error";
                UpdateReady = false;
            }
            else
            {
                UpdateText = L.T($"Version {_release.VersionText} ist da. Zuletzt geprüft um {DateTime.Now:HH:mm}.", $"Version {_release.VersionText} is available. Last checked at {DateTime.Now:HH:mm}.");
                UpdateBadge = L.T($"v{_release.VersionText} verfügbar", $"v{_release.VersionText} available");
                UpdateTone = "Accent";
                // je Version nur einmal melden, nicht bei jeder Prüfung alle 6 Stunden
                if (Settings.Updates != UpdateMode.Automatic && Settings.UpdateNotified != _release.VersionText)
                {
                    Settings.UpdateNotified = _release.VersionText;
                    SaveSettings();
                    UpdateFound?.Invoke(L.T($"Version {_release.VersionText} ist da.", $"Version {_release.VersionText} is available."));
                }
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or System.Text.Json.JsonException)
        {
            UpdateText = ex.Message;
            UpdateBadge = L.T("Prüfung fehlgeschlagen", "Check failed");
            UpdateTone = "Warn";
            if (!quiet) Show(L.T("Update-Prüfung fehlgeschlagen: ", "Update check failed: ") + ex.Message, InfoBarSeverity.Warning);
        }
        finally
        {
            UpdateBusy = false;
        }
    }

    [RelayCommand]
    private async Task InstallUpdate()
    {
        if (_release is null || Environment.ProcessPath is not { } exe || UpdateBusy) return;
        if (AppUpdate.IsDevBuild(exe))
        {
            Show(L.T("Die Entwicklungsfassung aktualisiert sich nicht selbst.", "The development build does not update itself."), InfoBarSeverity.Warning);
            return;
        }
        if (!NeedAdmin()) return;
        UpdateBusy = true;
        try
        {
            UpdateText = L.T("Lädt …", "Downloading …");
            using var http = AppUpdate.CreateClient();
            var progress = new Progress<double>(p => UpdateText = L.T($"Lädt … {p:P0}", $"Downloading … {p:P0}"));
            if (Installed)
            {
                // installierte Fassung: das signierte Setup still einspielen, es schließt dieses Programm und startet die neue Fassung
                var setup = await AppUpdate.PrepareSetupAsync(http, _release, exe, progress);
                UpdateText = L.T("Installiert …", "Installing …");
                if (AppUpdate.RunSetup(setup, App.StartsHidden) is null)
                    throw new InvalidOperationException(L.T("Das Setup ließ sich nicht starten.", "The setup could not be started."));
                App.Quit();
                return;
            }
            var fresh = await AppUpdate.PrepareAsync(http, _release, exe, progress);
            AppUpdate.Swap(fresh);
            try
            {
                App.RestartFrom(exe);
            }
            catch (Exception ex)
            {
                // die neuen Dateien liegen schon da: nur der Neustart klappte nicht
                _autoPausedUntil = DateTime.MaxValue;
                App.LogError(ex);
                UpdateText = L.T($"Version {_release.VersionText} ist installiert und gilt nach einem Neustart des Programms.", $"Version {_release.VersionText} is installed and takes effect after restarting the app.");
                UpdateBadge = L.T("Neustart nötig", "Restart needed");
                UpdateTone = "Warn";
                UpdateReady = false;
                Show(L.T("Update installiert, aber der Neustart klappte nicht: ", "Update installed, but restarting failed: ") + ex.Message, InfoBarSeverity.Warning);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or IOException or UnauthorizedAccessException or InvalidDataException or System.ComponentModel.Win32Exception)
        {
            _autoPausedUntil = DateTime.Now.AddHours(24);
            UpdateText = ex.Message;
            UpdateBadge = L.T("Update gescheitert", "Update failed");
            UpdateTone = "Error";
            Show(L.T("Update gescheitert: ", "Update failed: ") + ex.Message, InfoBarSeverity.Error);
        }
        finally
        {
            UpdateBusy = false;
        }
    }

    [RelayCommand]
    private void OpenProject() => OpenUrl("https://github.com/Hiarni/GUI-for-IPBan");
}
