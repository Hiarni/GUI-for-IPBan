using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GuiForIPBan.App.Services;
using GuiForIPBan.Core;
using Wpf.Ui.Controls;

namespace GuiForIPBan.App.ViewModels;

/// <summary>Das Programm selbst: Infobereich, Autostart, Installation und Update (wie in den Gimbo-Apps).</summary>
public sealed partial class MainViewModel
{
    // ---------- Infobereich und Fenster ----------

    /// <summary>Für App: Symbol zeigen oder verstecken.</summary>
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

    /// <summary>Neue Sperren seit dem letzten Einlesen (für den Hinweis im Infobereich).</summary>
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

    /// <summary>
    /// Nach jedem Einlesen: neue Sperren und einen weggefallenen Dienst melden. Das erste Einlesen eines IPBan-Ordners gilt als
    /// Ausgangslage (sonst wären nach einem Ordnerwechsel alle Sperren der anderen Datenbank „neu“).
    /// </summary>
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

    // ---------- Autostart und Installation ----------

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
            if (AutostartOn && Environment.ProcessPath is { } exe && Autostart.IsOnForThisExe) Autostart.Enable(exe, value);
        }
    }

    public string AutostartText => AutostartOn
        ? L.T($"Startet beim Anmelden ohne UAC-Abfrage über die Aufgabenplanung ({Autostart.TaskName}).", $"Starts at sign-in without a UAC prompt through Task Scheduler ({Autostart.TaskName}).")
        : L.T("Läuft dann still im Infobereich mit und meldet auf Wunsch neue Sperren. Geht mit der installierten Fassung (Setup).", "Then runs quietly in the notification area and optionally reports new bans. Works with the installed copy (setup).");

    /// <summary>Wo das Programm liegt: installiert (Setup) oder portabel.</summary>
    public string InstallText => Environment.ProcessPath is not { } exe ? ""
        : SecureLocation.IsSecure(exe)
            ? L.T($"Installiert in {Path.GetDirectoryName(exe)}. Entfernen über Windows-Einstellungen → Apps.", $"Installed in {Path.GetDirectoryName(exe)}. Uninstall through Windows Settings → Apps.")
            : L.T($"Portable Fassung aus {Path.GetDirectoryName(exe)}. Für den Autostart das Setup verwenden.", $"Portable copy from {Path.GetDirectoryName(exe)}. Use the setup for autostart.");

    private void InitApp()
    {
        AutostartOn = Autostart.IsOn;
        var last = Settings.LastUpdateCheck;
        UpdateText = last == default ? L.T("Noch nicht geprüft.", "Not checked yet.")
            : last.Date == DateTime.Today ? L.T($"Zuletzt geprüft um {last:HH:mm}.", $"Last checked at {last:HH:mm}.")
            : L.T($"Zuletzt geprüft am {last:dd.MM.yyyy}.", $"Last checked on {last:dd/MM/yyyy}.");
    }

    /// <summary>
    /// Schalter „Mit Windows starten“. Nur für eine EXE an einem Ort, den allein Administratoren ändern können (Setup nach Programme):
    /// sonst könnte jedes Programm die Datei tauschen, die beim Anmelden mit Adminrechten startet.
    /// </summary>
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
            if (InstallInfo.IsDevBuild(exe))
            {
                Show(L.T("Die Entwicklungsfassung kommt nicht in den Autostart.", "The development build is not added to autostart."), InfoBarSeverity.Warning);
                return;
            }
            if (!SecureLocation.IsSecure(exe))
            {
                Show(L.T("Die portable Fassung liegt in einem Ordner, den auch andere Programme ändern dürfen. Mit Adminrechten beim Anmelden zu starten wäre dort unsicher. Bitte GUI für IPBan mit dem Setup installieren.",
                         "The portable copy sits in a folder that other programs may change too. Starting it with admin rights at sign-in would be unsafe there. Please install GUI for IPBan with the setup."), InfoBarSeverity.Warning);
                return;
            }
            if (!Autostart.Enable(exe, Settings.StartMinimized))
                Show(L.T("Windows hat die Aufgabe für den Autostart abgelehnt.", "Windows refused the autostart task."), InfoBarSeverity.Error);
        }
        finally
        {
            AutostartOn = Autostart.IsOn;
            OnPropertyChanged(nameof(AutostartSwitch));
        }
    }

    // ---------- Update ----------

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

    /// <summary>Mit dem Setup installiert (aktualisiert sich über das Setup), sonst portabel (tauscht die EXE).</summary>
    private static bool Installed => Environment.ProcessPath is { } p && AppUpdate.IsInstalled(p);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UpdateNewsTitle), nameof(UpdateNews), nameof(HasUpdateNews))]
    private bool _updateReady;

    /// <summary>Für App: ein Update wurde gefunden (Hinweis im Infobereich).</summary>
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

    /// <summary>
    /// Automatisch: nur einspielen, wenn gerade niemand damit arbeitet (Fenster versteckt oder minimiert, kein Dialog offen),
    /// sonst beim nächsten stündlichen Durchlauf wieder versuchen.
    /// </summary>
    public void InstallIfAutomatic()
    {
        if (Settings.Updates != UpdateMode.Automatic || !UpdateReady || _release?.SignedFor(Installed) != true || UpdateBusy) return;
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
        Settings.LastUpdateCheck = DateTime.Now;
        SaveSettings();
        UpdateText = L.T("Suche nach Updates …", "Checking for updates …");
        UpdateBadge = "";
        UpdateTone = "Neutral";
        try
        {
            using var http = AppUpdate.CreateClient();
            var r = await AppUpdate.CheckAsync(http);
            _release = r is not null && r.Version > AppUpdate.Norm(new Version(App.VersionText)) ? r : null;
            UpdateReady = _release is not null;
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
        if (InstallInfo.IsDevBuild(exe))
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
    private static void OpenProject() => OpenUrl("https://github.com/Hiarni/GUI-for-IPBan");
}
