using System.Diagnostics;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GuiForIPBan.App.Services;
using GuiForIPBan.Core;
using Wpf.Ui.Controls;

namespace GuiForIPBan.App.ViewModels;

public sealed record Choice(string Label, object Value);

/// <summary>Ein Ansichtsmodell für alle Seiten. Liest IPBan im Hintergrund und frischt alle 5 Sekunden auf.</summary>
public sealed partial class MainViewModel : ObservableObject
{
    public SettingsStore Store { get; }
    public AppSettings Settings { get; }

    [ObservableProperty] private Install _install;
    public IpbanConfig? Config { get; private set; }
    private List<IpEntry> _entries = [];
    private LogStats _stats = new();

    public bool IsAdmin { get; } = new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent())
        .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);

    [ObservableProperty] private string _notice = "";
    [ObservableProperty] private InfoBarSeverity _noticeSeverity = InfoBarSeverity.Informational;
    [ObservableProperty] private bool _noticeOpen;
    private readonly DispatcherTimer _noticeTimer = new();

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(5) };
    private DateTime _lastStats = DateTime.MinValue;
    private bool _refreshing;
    private bool _again, _againFull;

    public event Action<Type>? Navigate;

    public MainViewModel(SettingsStore store, AppSettings settings)
    {
        Store = store;
        Settings = settings;
        _install = Install.Find(settings.IpbanFolder);
        _noticeTimer.Tick += (_, _) =>
        {
            _noticeTimer.Stop();
            NoticeOpen = false;
        };
        _timer.Tick += async (_, _) => { if (!_refreshing) await RefreshAsync(full: false); };
        InitAddresses();
        InitLog();
        InitSettings();
        InitApp();
    }

    /// <summary>Schließt sich nach 10 s, Fehler nach 20 s.</summary>
    public void Show(string text, InfoBarSeverity severity = InfoBarSeverity.Informational)
    {
        Notice = text;
        NoticeSeverity = severity;
        NoticeOpen = true;
        _noticeTimer.Stop();
        _noticeTimer.Interval = TimeSpan.FromSeconds(severity == InfoBarSeverity.Error ? 20 : 10);
        _noticeTimer.Start();
    }

    public void SaveSettings()
    {
        if (!Store.TrySave(Settings)) Show(L.T("Einstellungen nicht gespeichert: ", "Settings not saved: ") + Store.LastSaveError, InfoBarSeverity.Error);
    }

    public void GoTo(Type page) => Navigate?.Invoke(page);

    public async Task StartAsync()
    {
        await RefreshAsync(full: true);
        DropPortableAutostart();
        _timer.Start();
    }

    /// <summary>Kurz: Dienst, Datenbank, offene Aufträge. Voll (oder jede Minute): dazu Config, Log-Auswertung und Prüfungen.</summary>
    [RelayCommand]
    private Task Reload() => RefreshAsync(full: true);

    public async Task RefreshAsync(bool full = true)
    {
        if (_refreshing)
        {
            // die laufende Runde hat womöglich schon den alten Stand gelesen: danach noch einmal
            _again = true;
            _againFull |= full;
            return;
        }
        _refreshing = true;
        try
        {
            var discarded = 0;
            while (true)
            {
                _again = _againFull = false;
                // höchstens dreimal nacheinander verwerfen, damit die Anzeige auch bei Dauerbetrieb ankommt
                var applied = await RefreshOnceAsync(full, mayDiscard: discarded < 3);
                if (!_again) break;
                discarded = applied ? 0 : discarded + 1;
                full = _againFull || (full && !applied);
            }
        }
        finally
        {
            _refreshing = false;
        }
    }

    /// <summary>false: verworfen, weil sich während des Lesens etwas geändert hat.</summary>
    private async Task<bool> RefreshOnceAsync(bool full, bool mayDiscard)
    {
        try
        {
            full |= DateTime.Now - _lastStats > TimeSpan.FromMinutes(1);
            var install = Install;
            var days = Settings.StatsDays;
            var snap = await Task.Run(() => Snapshot.Take(install, full, days));
            // Inzwischen gespeichert, gesperrt, angehalten oder den Ordner gewechselt: der gelesene Stand ist womöglich älter
            // und setzte Formular, Vormerkungen und Dienstzustand zurück. Die nächste Runde ist schon vorgemerkt.
            if (_again && (mayDiscard || install != Install || days != Settings.StatsDays)) return false;
            ServiceState = snap.State;
            if (snap.Entries is not null) _entries = snap.Entries;
            DbError = snap.DbError;
            PendingFiles = snap.Pending;
            if (full)
            {
                _lastStats = DateTime.Now;
                if (snap.Config is not null) Config = snap.Config;
                _readyPlaces = snap.ReadyPlaces;
                ConfigError = snap.ConfigError;
                if (snap.Stats is not null)
                {
                    _stats = snap.Stats;
                    RememberOwnIps();
                }
                Startup = snap.Startup;
                AuditOk = snap.Audit;
                IpbanVersion = snap.Version;
                ApplyConfig();
            }
            ApplyEntries();
            WatchChanges(install.Folder);
            UpdateOverview(full);
            if (LogActive) await RefreshLogAsync();
            LastRefresh = DateTime.Now;
        }
        catch (Exception ex)
        {
            // nie still scheitern: sonst stünde die Übersicht ohne Hinweis auf dem Startzustand
            Show(L.T("Einlesen fehlgeschlagen: ", "Reading failed: ") + ex.Message, InfoBarSeverity.Error);
            App.LogError(ex);
        }
        return true;
    }

    [ObservableProperty] private DateTime _lastRefresh;
    [ObservableProperty] private string _dbError = "";
    [ObservableProperty] private string _configError = "";
    [ObservableProperty] private int _pendingFiles;

    /// <summary>Alles, was im Hintergrund gelesen wird, auf einmal (die Oberfläche übernimmt es danach im UI-Thread).</summary>
    private sealed class Snapshot
    {
        public ServiceState State;
        public List<IpEntry>? Entries;
        public string DbError = "";
        public int Pending;
        public IpbanConfig? Config;
        public HashSet<string> ReadyPlaces = [];
        public string ConfigError = "";
        public LogStats? Stats;
        public StartMode Startup;
        public bool? Audit;
        public string Version = "";

        public static Snapshot Take(Install install, bool full, int days)
        {
            var s = new Snapshot { State = Install.State(), Pending = Commands.Pending(install.Folder) };
            try { s.Entries = BanDb.Read(install.DbFile); }
            catch (Exception ex) when (ex is Microsoft.Data.Sqlite.SqliteException or IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                s.DbError = ex.Message;
            }
            if (!full) return s;
            if (install.Exists)
            {
                try
                {
                    s.Config = IpbanConfig.Load(install.ConfigFile, install.OverrideFile);
                    s.ReadyPlaces = FindReadyPlaces(s.Config);
                }
                catch (Exception ex) when (ex is System.Xml.XmlException or IOException or UnauthorizedAccessException or InvalidDataException)
                {
                    s.ConfigError = ex.Message;
                }
            }
            s.Stats = LogParser.Stats(install.Folder, DateTime.Today.AddDays(-(days - 1)));
            // läuft der Dienst, zählt die Startzeit seines Prozesses (das Log nennt sie nur beim Start)
            if (s.State == ServiceState.Running && install.ProcessStarted() is { } started) s.Stats.ServiceStarted = started;
            s.Startup = Install.Startup();
            s.Audit = AuditPolicy.LogonFailureAudited();
            s.Version = install.Version;
            return s;
        }
    }


    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRunning), nameof(StatusTitle), nameof(StatusText), nameof(StatusTone), nameof(StatusIcon), nameof(CanStart), nameof(CanStop))]
    private ServiceState _serviceState = ServiceState.Unknown;

    [ObservableProperty] private bool _serviceBusy;

    public bool IsRunning => ServiceState == ServiceState.Running;
    public bool CanStart => !ServiceBusy && ServiceState is ServiceState.Stopped;
    public bool CanStop => !ServiceBusy && ServiceState is ServiceState.Running;

    partial void OnServiceBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(CanStart));
        OnPropertyChanged(nameof(CanStop));
    }

    public string StatusTitle => ServiceState switch
    {
        ServiceState.Running => L.T("IPBan schützt diesen PC", "IPBan is protecting this PC"),
        ServiceState.Starting => L.T("IPBan startet …", "IPBan is starting …"),
        ServiceState.Stopping => L.T("IPBan hält an …", "IPBan is stopping …"),
        ServiceState.Stopped => L.T("IPBan ist angehalten", "IPBan is stopped"),
        ServiceState.Unknown => L.T("IPBan wird gelesen …", "Reading IPBan …"),
        _ => Install.Exists ? L.T("IPBan-Dienst fehlt", "IPBan service missing") : L.T("IPBan ist nicht installiert", "IPBan is not installed"),
    };

    public string StatusText => ServiceState switch
    {
        ServiceState.Running => L.T("Fehlgeschlagene Anmeldungen werden gezählt, Angreifer nach den Regeln gesperrt.", "Failed logins are counted, attackers are banned according to the rules."),
        ServiceState.Stopped => L.T("Ohne den Dienst wird niemand neu gesperrt. Bestehende Firewall-Regeln bleiben.", "Without the service nobody new gets banned. Existing firewall rules stay."),
        ServiceState.Missing when Install.Exists => L.T("Die Dateien sind da, der Windows-Dienst „IPBAN“ aber nicht. Das Installationsskript von IPBan richtet ihn ein.", "The files are there, but the Windows service “IPBAN” is not. IPBan's install script sets it up."),
        ServiceState.Missing => L.T("IPBan wird nicht gefunden. Über „IPBan herunterladen“ kommst du zur offiziellen Seite, oder in den Einstellungen den Ordner angeben.", "IPBan was not found. “Download IPBan” leads to the official page, or set the folder in the settings."),
        _ => L.T("Einen Moment …", "One moment …"),
    };

    public string StatusTone => ServiceState switch
    {
        ServiceState.Running => "Ok",
        ServiceState.Starting or ServiceState.Stopping or ServiceState.Unknown => "Info",
        ServiceState.Stopped => "Warn",
        _ => "Error",
    };

    public SymbolRegular StatusIcon => ServiceState switch
    {
        ServiceState.Running => SymbolRegular.ShieldCheckmark24,
        ServiceState.Stopped => SymbolRegular.ShieldDismiss24,
        ServiceState.Missing => SymbolRegular.ShieldError24,
        _ => SymbolRegular.Shield24,
    };

    [RelayCommand]
    private Task StartService() => ControlAsync(start: true, stop: false, L.T("IPBan läuft.", "IPBan is running."));

    [RelayCommand]
    private async Task StopService()
    {
        if (!await Ask.YesAsync(L.T("IPBan anhalten?", "Stop IPBan?"),
                L.T("Solange der Dienst steht, sperrt IPBan niemanden neu und hebt keine Sperren auf. Schon gesperrte Adressen bleiben in der Firewall gesperrt.",
                    "While the service is stopped, IPBan bans nobody new and lifts no bans. Already banned addresses stay blocked in the firewall."),
                L.T("Anhalten", "Stop"))) return;
        await ControlAsync(start: false, stop: true, L.T("IPBan ist angehalten.", "IPBan is stopped."));
    }

    [RelayCommand]
    private Task RestartService() => ControlAsync(start: true, stop: true, L.T("IPBan wurde neu gestartet.", "IPBan was restarted."));

    private async Task ControlAsync(bool start, bool stop, string done)
    {
        if (!NeedAdmin()) return;
        ServiceBusy = true;
        ServiceState = stop ? ServiceState.Stopping : ServiceState.Starting;
        try
        {
            await Install.ControlAsync(start, stop);
            Show(done, InfoBarSeverity.Success);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ServiceProcess.TimeoutException or System.ComponentModel.Win32Exception)
        {
            Show(L.T("Dienst ließ sich nicht steuern: ", "Could not control the service: ") + (ex.InnerException?.Message ?? ex.Message), InfoBarSeverity.Error);
        }
        finally
        {
            // selbst angehalten: das ist kein „IPBan läuft nicht mehr“
            if (stop) MarkOwnStop();
            ServiceBusy = false;
            await RefreshAsync();
        }
    }

    /// <summary>Für alles, was schreibt: ohne Adminrechte gleich sagen, woran es liegt.</summary>
    public bool NeedAdmin()
    {
        if (IsAdmin) return true;
        Show(L.T("Dafür braucht GUI für IPBan Adminrechte. Bitte über „Als Administrator ausführen“ starten.", "GUI for IPBan needs admin rights for this. Please start it with “Run as administrator”."), InfoBarSeverity.Warning);
        return false;
    }

    /// <summary>Für Sperr-Aufträge und Config: reicht, wenn der IPBan-Ordner beschreibbar ist (bei Program Files nur mit Adminrechten).</summary>
    public bool NeedWrite()
    {
        if (IsAdmin) return true;
        try
        {
            var probe = Path.Combine(Install.Folder, $"gui_probe_{Guid.NewGuid():N}.tmp");
            File.WriteAllText(probe, "");
            File.Delete(probe);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return NeedAdmin();
        }
    }

    [RelayCommand]
    private void OpenUrl(string url)
    {
        if (!WebLink.Open(url, IsAdmin)) Show(L.T("Der Browser ließ sich nicht öffnen: ", "The browser could not be opened: ") + url, InfoBarSeverity.Warning);
    }

    [RelayCommand]
    private void OpenFolder()
    {
        if (Directory.Exists(Install.Folder)) Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), $"\"{Install.Folder}\"") { UseShellExecute = true });
    }

    /// <summary>Datei im Editor (Notepad) öffnen, z. B. die Override-Config für Einträge, die diese Oberfläche nicht kennt.</summary>
    [RelayCommand]
    private void OpenInEditor(string file)
    {
        var path = file switch
        {
            "override" => Install.OverrideFile,
            "config" => Install.ConfigFile,
            "log" => Install.LogFile,
            _ => file,
        };
        if (File.Exists(path)) Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "notepad.exe"), $"\"{path}\"") { UseShellExecute = true });
        else Show(L.T("Datei nicht gefunden: ", "File not found: ") + path, InfoBarSeverity.Warning);
    }
}
