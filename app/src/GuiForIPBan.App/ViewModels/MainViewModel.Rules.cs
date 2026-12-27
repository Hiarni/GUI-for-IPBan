using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GuiForIPBan.Core;
using Wpf.Ui.Controls;

namespace GuiForIPBan.App.ViewModels;

public enum TimeUnit
{
    Seconds,
    Minutes,
    Hours,
    Days,
    Forever,
}

/// <summary>Eine Zeitangabe als Zahl und Einheit (statt „TT:HH:MM:SS“ zu tippen).</summary>
public sealed partial class DurationEdit(bool allowForever, bool allowZero = false) : ObservableObject
{
    public bool AllowForever { get; } = allowForever;
    public event Action? Changed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsForever), nameof(Max))]
    private TimeUnit _unit = TimeUnit.Days;

    [ObservableProperty] private double? _amount = 1;

    public bool IsForever => Unit == TimeUnit.Forever;

    /// <summary>Grenzen des Zahlenfelds. Es schreibt Werte außerhalb selbst um, darum muss jeder Wert aus der Config hineinpassen.</summary>
    public double Min => allowZero ? 0 : 1;

    public double Max => MaxDays * (Unit switch { TimeUnit.Seconds => 86400, TimeUnit.Minutes => 1440, TimeUnit.Hours => 24, _ => 1 });

    private const double MaxDays = 99999;

    public bool IsValid => IsForever || (Amount >= Min && Amount <= Max);

    partial void OnUnitChanged(TimeUnit value)
    {
        if (Amount > Max) Amount = Max;
        Changed?.Invoke();
    }

    partial void OnAmountChanged(double? value) => Changed?.Invoke();

    public List<Choice> Units => AllowForever ? AllUnits : AllUnits[..4];

    private static readonly List<Choice> AllUnits =
    [
        new(L.T("Sekunden", "seconds"), TimeUnit.Seconds),
        new(L.T("Minuten", "minutes"), TimeUnit.Minutes),
        new(L.T("Stunden", "hours"), TimeUnit.Hours),
        new(L.T("Tage", "days"), TimeUnit.Days),
        new(L.T("dauerhaft", "permanent"), TimeUnit.Forever),
    ];

    public TimeSpan Value => Unit switch
    {
        TimeUnit.Forever => TimeSpan.Zero,
        TimeUnit.Seconds => TimeSpan.FromSeconds(Math.Clamp(Amount ?? 0, 0, Max)),
        TimeUnit.Minutes => TimeSpan.FromMinutes(Math.Clamp(Amount ?? 0, 0, Max)),
        TimeUnit.Hours => TimeSpan.FromHours(Math.Clamp(Amount ?? 0, 0, Max)),
        _ => TimeSpan.FromDays(Math.Clamp(Amount ?? 0, 0, Max)),
    };

    public void Set(TimeSpan t)
    {
        (Unit, Amount) = t <= TimeSpan.Zero && AllowForever ? (TimeUnit.Forever, 1) :
            t <= TimeSpan.Zero ? (TimeUnit.Seconds, 0) :
            t.Ticks % TimeSpan.TicksPerDay == 0 ? (TimeUnit.Days, t.TotalDays) :
            t.Ticks % TimeSpan.TicksPerHour == 0 ? (TimeUnit.Hours, t.TotalHours) :
            t.Ticks % TimeSpan.TicksPerMinute == 0 ? (TimeUnit.Minutes, t.TotalMinutes) :
            (TimeUnit.Seconds, Math.Round(t.TotalSeconds));
    }
}

/// <summary>Ein Eintrag aus appSettings, wie das Formular ihn bearbeitet; merkt sich den geladenen Wert.</summary>
public sealed partial class RuleField : ObservableObject
{
    public RuleField(string key, bool isBool = false, DurationEdit? duration = null)
    {
        Key = key;
        IsBool = isBool;
        Dur = duration;
        if (Dur is not null) Dur.Changed += () => { if (!_loading) Text = Duration.Format(Dur.Value); };
    }

    public string Key { get; }
    public bool IsBool { get; }
    public DurationEdit? Dur { get; }
    public string Original { get; private set; } = "";
    public event Action? Changed;
    private bool _loading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Bool), nameof(Number), nameof(IsChanged))]
    private string _text = "";

    partial void OnTextChanged(string value) => Changed?.Invoke();

    public bool Bool
    {
        get => bool.TryParse(Text, out var b) && b;
        set => Text = value ? "true" : "false";
    }

    public double? Number
    {
        get => int.TryParse(Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) ? i : null;
        set => Text = value is { } v ? ((int)Math.Round(v)).ToString(CultureInfo.InvariantCulture) : "";
    }

    public bool IsChanged => IsBool ? Bool != (bool.TryParse(Original, out var b) && b) : Norm(Text) != Norm(Original);

    private static string Norm(string s) => s.Replace("\r\n", "\n").Trim();

    public void Load(string value)
    {
        _loading = true;
        Original = value;
        Text = value;
        // auch ohne gültigen Wert setzen, sonst bliebe die Zeit des vorigen IPBan-Ordners stehen
        Dur?.Set(Core.Duration.TryParse(value, out var t) ? t : TimeSpan.FromDays(1));
        _loading = false;
        OnPropertyChanged(nameof(IsChanged));
    }
}

public sealed partial class MainViewModel
{
    public RuleField Attempts { get; } = new("FailedLoginAttemptsBeforeBan");
    public RuleField Expire { get; } = new("ExpireTime", duration: new DurationEdit(allowForever: true));
    public RuleField MinGap { get; } = new("MinimumTimeBetweenFailedLoginAttempts", duration: new DurationEdit(false, allowZero: true));
    public RuleField Cycle { get; } = new("CycleTime", duration: new DurationEdit(false));
    public RuleField ResetFailed { get; } = new("ResetFailedLoginCountForUnbannedIPAddresses", isBool: true);
    public RuleField ClearOnRestart { get; } = new("ClearBannedIPAddressesOnRestart", isBool: true);
    public RuleField ClearOnSuccess { get; } = new("ClearFailedLoginsOnSuccessfulLogin", isBool: true);
    public RuleField ProcessInternal { get; } = new("ProcessInternalIPAddresses", isBool: true);
    public RuleField ShareBans { get; } = new("UseDefaultBannedIPAddressHandler", isBool: true);
    public RuleField UserWhitelist { get; } = new("UserNameWhitelist");
    public RuleField UserWhitelistAttempts { get; } = new("FailedLoginAttemptsBeforeBanUserNameWhitelist");
    public RuleField WhitelistRegex { get; } = new("WhitelistRegex");
    public RuleField BlacklistRegex { get; } = new("BlacklistRegex");
    public RuleField RunOnBan { get; } = new("ProcessToRunOnBan");
    public RuleField RunOnUnban { get; } = new("ProcessToRunOnUnban");
    public RuleField RunOnSuccess { get; } = new("ProcessToRunOnSuccessfulLogin");
    public RuleField IpThreatKey { get; } = new("IPThreatApiKey");
    private RuleField BanTime { get; } = new("BanTime");

    /// <summary>Sperrstufen: die erste Sperre dauert so lange, jede weitere nach Ablauf die nächste Stufe.</summary>
    public ObservableCollection<DurationEdit> Tiers { get; } = [];

    private IEnumerable<RuleField> Fields =>
    [
        Attempts, Expire, MinGap, Cycle, ResetFailed, ClearOnRestart, ClearOnSuccess, ProcessInternal, ShareBans,
        UserWhitelist, UserWhitelistAttempts, WhitelistRegex, BlacklistRegex, RunOnBan, RunOnUnban, RunOnSuccess, IpThreatKey, BanTime,
    ];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasChanges), nameof(ChangesText))]
    private int _changedCount;

    public bool HasChanges => ChangedCount > 0;
    public string ChangesText => ChangedCount == 1 ? L.T("1 Änderung nicht gespeichert", "1 unsaved change") : L.T($"{ChangedCount} Änderungen nicht gespeichert", $"{ChangedCount} unsaved changes");

    [ObservableProperty] private string _rulesError = "";
    private bool _rulesHooked;

    private void HookRules()
    {
        if (_rulesHooked) return;
        _rulesHooked = true;
        foreach (var f in Fields) f.Changed += Recount;
        Tiers.CollectionChanged += (_, _) => SyncTiers();
    }

    /// <summary>Formular aus der Konfiguration füllen; ungespeicherte Änderungen bleiben beim Auffrischen stehen.</summary>
    private void LoadRules(bool force = false)
    {
        HookRules();
        if (Config is null || (HasChanges && !force)) return;
        foreach (var f in Fields) f.Load(Config.Get(f.Key));
        _tiersLoading = true;
        Tiers.Clear();
        foreach (var t in Core.Duration.ParseList(Config.Get("BanTime")) is { Count: > 0 } list ? list : [TimeSpan.FromDays(1)])
        {
            var d = new DurationEdit(allowForever: true);
            d.Set(t);
            d.Changed += SyncTiers;
            Tiers.Add(d);
        }
        _tiersLoading = false;
        Recount();
    }

    private void ClearRules()
    {
        foreach (var f in Fields) f.Load("");
        _tiersLoading = true;
        Tiers.Clear();
        _tiersLoading = false;
        ChangedCount = 0;
        RulesError = "";
    }

    private bool _tiersLoading;

    private void SyncTiers()
    {
        if (_tiersLoading) return;
        BanTime.Text = Core.Duration.FormatList(Tiers.Select(t => t.Value));
        OnPropertyChanged(nameof(CanAddTier));
    }

    public bool CanAddTier => Tiers.Count < 8;

    [RelayCommand]
    private void AddTier()
    {
        var last = Tiers.LastOrDefault()?.Value ?? TimeSpan.FromDays(1);
        var d = new DurationEdit(allowForever: true);
        // nächste Stufe sinnvoll länger als die letzte (IPBan verlangt aufsteigende Zeiten)
        d.Set(last <= TimeSpan.Zero ? TimeSpan.FromDays(30) : TimeSpan.FromTicks(last.Ticks * 7));
        d.Changed += SyncTiers;
        Tiers.Add(d);
    }

    [RelayCommand]
    private void RemoveTier(DurationEdit tier)
    {
        if (Tiers.Count > 1) Tiers.Remove(tier);
    }

    private void Recount()
    {
        ChangedCount = Fields.Count(f => f.IsChanged);
        RulesError = ValidateRules() ?? "";
    }

    private string? ValidateRules()
    {
        if (Attempts.Number is not ( >= 1)) return L.T("Fehlversuche bis zur Sperre: mindestens 1.", "Failed logins before ban: at least 1.");
        if (Tiers.Any(t => !t.IsForever && (t.Amount is not > 0))) return L.T("Sperrdauer: bitte eine Zahl über 0 eingeben.", "Ban duration: please enter a number above 0.");
        var tiers = Tiers.Select(t => t.Value).ToList();
        for (var i = 0; i < tiers.Count; i++)
        {
            if (tiers[i] == TimeSpan.Zero && i < tiers.Count - 1) return L.T("„Dauerhaft“ geht nur als letzte Stufe.", "“Permanent” only works as the last level.");
            if (i > 0 && tiers[i] != TimeSpan.Zero && tiers[i] <= tiers[i - 1]) return L.T("Jede Sperrstufe muss länger sein als die davor.", "Every ban level must be longer than the one before.");
        }
        if (!Expire.Dur!.IsValid) return L.T("Fehlversuche vergessen: bitte eine Zahl über 0 eingeben oder „dauerhaft“ wählen.", "Forget failed logins: please enter a number above 0 or choose “permanent”.");
        if (!MinGap.Dur!.IsValid) return L.T("Mindestabstand: bitte eine Zahl eingeben (0 = kein Abstand).", "Minimum gap: please enter a number (0 = no gap).");
        if (Cycle.Dur!.Value < TimeSpan.FromSeconds(1)) return L.T("Durchlauf: mindestens 1 Sekunde.", "Cycle: at least 1 second.");
        if (Cycle.Dur.Value > TimeSpan.FromMinutes(10)) return L.T("Durchlauf: höchstens 10 Minuten, sonst reagiert IPBan zu spät.", "Cycle: at most 10 minutes, otherwise IPBan reacts too late.");
        if (UserWhitelistAttempts.Text.Length > 0 && UserWhitelistAttempts.Number is not ( >= 1)) return L.T("Fehlversuche für bekannte Benutzer: mindestens 1.", "Failed logins for known users: at least 1.");
        foreach (var rx in new[] { WhitelistRegex, BlacklistRegex })
        {
            if (rx.Text.Length == 0) continue;
            try { _ = new System.Text.RegularExpressions.Regex(rx.Text); }
            catch (ArgumentException) { return L.T($"Kein gültiger regulärer Ausdruck: {rx.Text}", $"Not a valid regular expression: {rx.Text}"); }
        }
        return null;
    }

    [RelayCommand]
    private async Task SaveRules()
    {
        if (!NeedWrite()) return;
        Recount();
        if (RulesError.Length > 0)
        {
            Show(RulesError, InfoBarSeverity.Warning);
            return;
        }
        var changes = Fields.Where(f => f.IsChanged).ToDictionary(f => f.Key, f => f.Text.Replace("\r\n", "\n"));
        if (changes.Count == 0) return;
        // gegen die aktuelle Datei speichern, nicht gegen die beim Laden
        if (!ReloadConfig() || !SaveConfig(changes)) return;
        Show(L.T("Gespeichert in ipban.override.config. IPBan übernimmt die Änderung beim nächsten Durchlauf, ohne Neustart.", "Saved to ipban.override.config. IPBan picks up the change in its next cycle, no restart needed."), InfoBarSeverity.Success);
        LoadRules(force: true);
        await RefreshAsync();
    }

    [RelayCommand]
    private void DiscardRules()
    {
        // ohne lesbare Config gibt es nichts zu laden; leeren, sonst ließe sich auch der Ordner nicht mehr wechseln
        if (Config is null) ClearRules();
        else LoadRules(force: true);
    }
}
