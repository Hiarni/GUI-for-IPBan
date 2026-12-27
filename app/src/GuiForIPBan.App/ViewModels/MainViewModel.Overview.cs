using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GuiForIPBan.App.Pages;
using GuiForIPBan.Core;
using Wpf.Ui.Controls;

namespace GuiForIPBan.App.ViewModels;

public sealed record TopRow(string Name, int Count, double Share);

/// <summary>Höhe in Pixeln.</summary>
public sealed record SparkBar(double Height, bool IsToday, string Tip);

public sealed record FeedRow(DateTime Time, string Ip, string Text, string Chip, string Tone, string Source)
{
    public string TimeText => Time.Date == DateTime.Today ? Time.ToString("t", L.Culture)
        : Time.Date == DateTime.Today.AddDays(-1) ? L.T("gestern", "yesterday")
        : Time.ToString("dd.MM.", L.Culture);

    public string TimeTip => Time.ToString("g", L.Culture);
}

public sealed record CheckRow(string Title, string Text, string Tone, SymbolRegular Icon, string Action = "", IAsyncRelayCommand? Command = null)
{
    public bool HasAction => Command is not null;
}

public sealed partial class MainViewModel
{
    private const double SparkMax = 34;

    [ObservableProperty] private string _ipbanVersion = "";
    [ObservableProperty] private StartMode _startup;
    [ObservableProperty] private bool? _auditOk;

    [ObservableProperty] private int _bannedCount;
    [ObservableProperty] private int _watchedCount;
    [ObservableProperty] private int _bansRange;
    [ObservableProperty] private int _failuresRange;
    [ObservableProperty] private string _bansToday = "";
    [ObservableProperty] private List<TopRow> _topSources = [];
    [ObservableProperty] private List<TopRow> _topUsers = [];
    [ObservableProperty] private List<TopRow> _topAttackers = [];
    [ObservableProperty] private List<CheckRow> _checks = [];
    [ObservableProperty] private string _sinceText = "";
    [ObservableProperty] private bool _hasHistory;
    [ObservableProperty] private List<SparkBar> _banSpark = [];
    [ObservableProperty] private List<SparkBar> _failSpark = [];
    [ObservableProperty] private List<FeedRow> _feed = [];
    [ObservableProperty] private int _ringBanned;
    [ObservableProperty] private int _ringWatched;
    [ObservableProperty] private int _ringForgotten;

    public string HeroCaps => ServiceState switch
    {
        ServiceState.Running => L.T("SCHUTZ AKTIV", "PROTECTION ON"),
        ServiceState.Starting => L.T("STARTET", "STARTING"),
        ServiceState.Stopping => L.T("HÄLT AN", "STOPPING"),
        ServiceState.Stopped => L.T("ANGEHALTEN", "STOPPED"),
        ServiceState.Unknown => L.T("WIRD GELESEN", "READING"),
        _ => L.T("NICHT BEREIT", "NOT READY"),
    };

    public string HeroLine => string.Join(" · ", new[] { IpbanVersion.Length > 0 ? "IPBan " + IpbanVersion : "", StartupText, SinceText }.Where(x => x.Length > 0));

    partial void OnIpbanVersionChanged(string value) => OnPropertyChanged(nameof(HeroLine));

    partial void OnSinceTextChanged(string value) => OnPropertyChanged(nameof(HeroLine));

    partial void OnServiceStateChanged(ServiceState value) => OnPropertyChanged(nameof(HeroCaps));

    public string RangeText => L.T($"letzte {Settings.StatsDays} Tage", $"last {Settings.StatsDays} days");

    public string StartupText => Startup switch
    {
        StartMode.Automatic => L.T("startet mit Windows", "starts with Windows"),
        StartMode.Delayed => L.T("startet mit Windows (verzögert)", "starts with Windows (delayed)"),
        StartMode.Manual => L.T("startet nur von Hand", "starts manually only"),
        StartMode.Disabled => L.T("deaktiviert", "disabled"),
        _ => "",
    };

    partial void OnStartupChanged(StartMode value)
    {
        OnPropertyChanged(nameof(StartupText));
        OnPropertyChanged(nameof(StartupValue));
        OnPropertyChanged(nameof(HeroLine));
    }

    private void UpdateOverview(bool full)
    {
        BannedCount = _entries.Count(e => e.IsBanned);
        WatchedCount = _entries.Count(e => e.State == IpState.Watched);
        SinceText = _stats.ServiceStarted is { } t && IsRunning
            ? L.T($"läuft seit {t:g}", $"running since {t:g}")
            : "";
        if (!full)
        {
            // die Prüfliste darf dem Kopfbereich nicht bis zur nächsten vollen Runde widersprechen
            if (_checkedState != (ServiceState, DbError)) BuildChecks();
            return;
        }

        OnPropertyChanged(nameof(RangeText));
        var events = _stats.Events;
        var failures = events.Where(e => e.Kind == LogKind.Failure).ToList();
        var bans = events.Where(e => e.Kind == LogKind.Ban).ToList();
        FailuresRange = failures.Count;
        BansRange = bans.Count;
        var today = bans.Count(b => b.Time.Date == DateTime.Today);
        BansToday = L.T($"{today:N0} heute", $"{today:N0} today");

        var first = DateTime.Today.AddDays(-(Settings.StatsDays - 1));
        // einmal je Tag zählen statt je Tag alle Ereignisse durchgehen (bei vielen Angriffen im UI-Thread spürbar)
        var failDays = failures.CountBy(e => e.Time.Date).ToDictionary();
        var banDays = bans.CountBy(e => e.Time.Date).ToDictionary();
        var perDay = Enumerable.Range(0, Settings.StatsDays).Select(i => first.AddDays(i))
            .Select(d => (d, f: failDays.GetValueOrDefault(d), b: banDays.GetValueOrDefault(d))).ToList();
        HasHistory = failures.Count + bans.Count > 0;

        // jeder Mini-Verlauf mit eigenem Maßstab
        List<SparkBar> Spark(Func<(DateTime d, int f, int b), int> pick, string de, string en)
        {
            var top = Math.Max(1, perDay.Max(pick));
            return perDay.Select(x =>
            {
                var n = pick(x);
                var tip = $"{x.d.ToString("ddd d. MMM", L.Culture)}: {n:N0} " + L.T(de, en);
                return new SparkBar(n == 0 ? 2 : Math.Max(4, n * SparkMax / top), x.d == DateTime.Today, tip);
            }).ToList();
        }
        BanSpark = Spark(x => x.b, "Sperren", "bans");
        FailSpark = Spark(x => x.f, "Fehlversuche", "failed logins");

        // Ring: wie die Fehlversuche ausgingen. Zur Sperre geführt, wenn die Adresse danach gesperrt wurde;
        // noch beobachtet, wenn IPBan sie weiter zählt; sonst vergessen (Frist abgelaufen oder Whitelist).
        var lastBan = bans.GroupBy(b => b.Ip).ToDictionary(g => g.Key, g => g.Max(b => b.Time));
        var watched = _entries.Where(e => e.State is IpState.Watched or IpState.UnbanPendingKeepWatching).Select(e => e.Ip).ToHashSet();
        int ringBanned = 0, ringWatched = 0, ringForgotten = 0;
        foreach (var f in failures)
        {
            if (lastBan.TryGetValue(f.Ip, out var banTime) && banTime >= f.Time) ringBanned++;
            else if (watched.Contains(f.Ip)) ringWatched++;
            else ringForgotten++;
        }
        (RingBanned, RingWatched, RingForgotten) = (ringBanned, ringWatched, ringForgotten);

        Feed = BuildFeed(events);

        TopSources = Top(failures.Select(f => string.IsNullOrEmpty(f.Source) ? "?" : f.Source), 5);
        TopUsers = Top(failures.Where(f => f.User.Length > 0).Select(f => f.User), 6);
        TopAttackers = Top(failures.Select(f => f.Ip), 6);
        BuildChecks();
    }

    /// <summary>Die letzten Ereignisse, neueste zuerst. Sperren tragen den Dienst der Fehlversuche davor.</summary>
    private static List<FeedRow> BuildFeed(List<LogLine> events)
    {
        var source = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var rows = new List<FeedRow>();
        var firstCount = 0;
        foreach (var e in events)
        {
            if (e.Kind == LogKind.Failure && e.Source.Length > 0) source[e.Ip] = e.Source;
            var src = e.Source.Length > 0 ? e.Source : source.GetValueOrDefault(e.Ip, "");
            var user = e.User.Length > 0 ? " · " + e.User : "";
            FeedRow? row = e.Kind switch
            {
                LogKind.Failure => new(e.Time, e.Ip, L.T($"Fehlversuch {e.Count}", $"Failed login {e.Count}") + user, L.T("Fehlversuch", "Failed"), "Warn", src),
                LogKind.Ban => new(e.Time, e.Ip, L.T("gesperrt", "banned") + user, L.T("Gesperrt", "Banned"), "Error", src),
                LogKind.Unban when e.Forgotten => new(e.Time, e.Ip, L.T("Fehlversuche vergessen", "failed logins forgotten"), L.T("Vergessen", "Forgotten"), "Neutral", src),
                LogKind.Unban => new(e.Time, e.Ip, L.T("Sperre aufgehoben", "ban lifted"), L.T("Entsperrt", "Unbanned"), "Ok", src),
                LogKind.Success => new(e.Time, e.Ip, L.T("Anmeldung erfolgreich", "login succeeded") + user, L.T("Erfolg", "Success"), "Ok", src),
                _ => null,
            };
            if (row is null) continue;
            // Fehlversuche derselben Adresse hintereinander zu einer Zeile zusammenfassen („Fehlversuche 1–5“)
            if (e.Kind == LogKind.Failure && rows.Count > 0 && rows[^1] is { Chip: var chip } last && chip == row.Chip && last.Ip == e.Ip)
            {
                rows[^1] = row with { Text = L.T($"Fehlversuche {firstCount}–{e.Count}", $"Failed logins {firstCount}–{e.Count}") + user };
                continue;
            }
            if (e.Kind == LogKind.Failure) firstCount = e.Count;
            rows.Add(row);
        }
        rows.Reverse();
        return rows.Take(9).ToList();
    }

    private static List<TopRow> Top(IEnumerable<string> names, int take)
    {
        var groups = names.GroupBy(n => n, StringComparer.OrdinalIgnoreCase).Select(g => (g.Key, n: g.Count())).OrderByDescending(x => x.n).Take(take).ToList();
        var max = Math.Max(1, groups.Count == 0 ? 1 : groups[0].n);
        return groups.Select(g => new TopRow(g.Key, g.n, (double)g.n / max)).ToList();
    }

    private (ServiceState, string) _checkedState;

    private void BuildChecks()
    {
        _checkedState = (ServiceState, DbError);
        var list = new List<CheckRow>();
        switch (ServiceState)
        {
            case ServiceState.Running:
                list.Add(new CheckRow(L.T("Dienst läuft", "Service is running"), StartupText, "Ok", SymbolRegular.CheckmarkCircle24));
                break;
            case ServiceState.Stopped:
                list.Add(new CheckRow(L.T("Dienst ist angehalten", "Service is stopped"), L.T("Ohne den Dienst wird niemand gesperrt.", "Without the service nobody gets banned."), "Error", SymbolRegular.ErrorCircle24, L.T("Starten", "Start"), StartServiceCommand));
                break;
            case ServiceState.Missing:
                list.Add(new CheckRow(L.T("IPBan nicht gefunden", "IPBan not found"), L.T("Erst IPBan installieren, dann zeigt diese Oberfläche alles an.", "Install IPBan first, then this app shows everything."), "Error", SymbolRegular.ErrorCircle24, L.T("Herunterladen", "Download"), new AsyncRelayCommand(() => { OpenUrl("https://github.com/DigitalRuby/IPBan/releases"); return Task.CompletedTask; })));
                break;
        }
        if (ServiceState is not (ServiceState.Missing or ServiceState.Unknown) && Startup is StartMode.Manual or StartMode.Disabled)
        {
            list.Add(new CheckRow(L.T("Startet nicht mit Windows", "Does not start with Windows"), L.T("Nach einem Neustart wäre der PC ungeschützt, bis jemand IPBan von Hand startet.", "After a restart the PC would be unprotected until someone starts IPBan by hand."), "Warn", SymbolRegular.Warning24, L.T("Automatisch starten", "Start automatically"), new AsyncRelayCommand(() => SetStartupAsync(StartMode.Delayed))));
        }
        switch (AuditOk)
        {
            case false:
                list.Add(new CheckRow(L.T("Windows meldet fehlgeschlagene Anmeldungen nicht", "Windows does not log failed logins"),
                    L.T("Die Überwachungsrichtlinie „Anmelden: Fehler“ ist aus. Ohne Ereignis 4625 sieht IPBan keine RDP-Angriffe.", "The audit policy “Logon: Failure” is off. Without event 4625 IPBan cannot see RDP attacks."),
                    "Error", SymbolRegular.ErrorCircle24, L.T("Einschalten", "Turn on"), new AsyncRelayCommand(EnableAuditAsync)));
                break;
            case true:
                list.Add(new CheckRow(L.T("Fehlgeschlagene Anmeldungen werden protokolliert", "Failed logins are logged"), L.T("Überwachungsrichtlinie „Anmelden: Fehler“ ist an.", "Audit policy “Logon: Failure” is on."), "Ok", SymbolRegular.CheckmarkCircle24));
                break;
        }
        if (ConfigError.Length > 0)
        {
            list.Add(new CheckRow(L.T("Konfiguration nicht lesbar", "Configuration not readable"), ConfigError, "Error", SymbolRegular.ErrorCircle24, L.T("Im Editor öffnen", "Open in editor"), new AsyncRelayCommand(() => { OpenInEditor("override"); return Task.CompletedTask; })));
        }
        if (DbError.Length > 0)
        {
            list.Add(new CheckRow(L.T("Datenbank nicht lesbar", "Database not readable"), DbError, "Error", SymbolRegular.ErrorCircle24));
        }
        if (_stats.PublicIp.Length > 0 && Commands.IsIp(_stats.PublicIp))
        {
            var white = Config?.GetList("Whitelist") ?? [];
            if (Commands.Covers(white, _stats.PublicIp))
            {
                list.Add(new CheckRow(L.T("Eigene öffentliche IP ist geschützt", "Own public IP is protected"), L.T($"{_stats.PublicIp} steht auf der Whitelist.", $"{_stats.PublicIp} is on the whitelist."), "Ok", SymbolRegular.CheckmarkCircle24));
            }
            else
            {
                list.Add(new CheckRow(L.T("Eigene öffentliche IP nicht auf der Whitelist", "Own public IP not on the whitelist"),
                    L.T($"Wer sich von {_stats.PublicIp} aus zu oft vertippt, sperrt sich selbst aus. Wichtig, wenn du dich von außen auf diesen PC verbindest.", $"Mistyping too often from {_stats.PublicIp} locks you out. Matters if you connect to this PC from outside."),
                    "Info", SymbolRegular.Info24, L.T("Auf die Whitelist", "Add to whitelist"), new AsyncRelayCommand(() => AddToListAsync("Whitelist", [_stats.PublicIp]))));
            }
        }
        var errors = _stats.Events.Count(e => e.Kind == LogKind.Error);
        if (errors > 0)
        {
            list.Add(new CheckRow(L.T($"{errors:N0} Fehler im Protokoll", $"{errors:N0} errors in the log"), L.T("IPBan hat in diesem Zeitraum Fehler gemeldet.", "IPBan reported errors in this period."), "Warn", SymbolRegular.Warning24, L.T("Ansehen", "View"), new AsyncRelayCommand(() =>
            {
                LogFilter = "Warn";
                GoTo(typeof(LogPage));
                return Task.CompletedTask;
            })));
        }
        if (Config?.GetBool("UseDefaultBannedIPAddressHandler") == true)
        {
            list.Add(new CheckRow(L.T("Sperren werden an ipban.com gemeldet", "Bans are reported to ipban.com"), L.T("IPBan schickt gesperrte Adressen anonym an seine gemeinsame Sperrliste. Abschaltbar unter Regeln → Erweitert.", "IPBan sends banned addresses anonymously to its shared ban list. Can be turned off under Rules → Advanced."), "Info", SymbolRegular.Info24, L.T("Regeln öffnen", "Open rules"), new AsyncRelayCommand(() =>
            {
                GoTo(typeof(RulesPage));
                return Task.CompletedTask;
            })));
        }
        Checks = list;
    }

    private async Task EnableAuditAsync()
    {
        if (!NeedAdmin()) return;
        if (await AuditPolicy.EnableLogonFailureAsync() is { } error)
        {
            Show(L.T("Ließ sich nicht einschalten: ", "Could not turn on: ") + error, InfoBarSeverity.Error);
            return;
        }
        Show(L.T("Fehlgeschlagene Anmeldungen werden jetzt protokolliert.", "Failed logins are now logged."), InfoBarSeverity.Success);
        await RefreshAsync();
    }

    public List<Choice> StartupChoices { get; } =
    [
        new(L.T("Automatisch (verzögert)", "Automatic (delayed)"), StartMode.Delayed),
        new(L.T("Automatisch", "Automatic"), StartMode.Automatic),
        new(L.T("Manuell", "Manual"), StartMode.Manual),
        new(L.T("Deaktiviert", "Disabled"), StartMode.Disabled),
    ];

    public StartMode StartupValue
    {
        get => Startup;
        set
        {
            if (value == Startup || value == StartMode.Unknown) return;
            _ = SetStartupAsync(value);
        }
    }

    private async Task SetStartupAsync(StartMode mode)
    {
        if (!NeedAdmin())
        {
            OnPropertyChanged(nameof(StartupValue));
            return;
        }
        if (await Install.SetStartupAsync(mode) is { } error) Show(L.T("Startart nicht geändert: ", "Startup type not changed: ") + error, InfoBarSeverity.Error);
        else Show(L.T("Startart geändert.", "Startup type changed."), InfoBarSeverity.Success);
        Startup = Install.Startup();
        OnPropertyChanged(nameof(StartupValue));
        BuildChecks();
        // verwirft eine laufende Runde, die noch die alte Startart gelesen hat
        await RefreshAsync();
    }
}
