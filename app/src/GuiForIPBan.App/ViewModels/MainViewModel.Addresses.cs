using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GuiForIPBan.Core;
using Wpf.Ui.Controls;
using TextBox = Wpf.Ui.Controls.TextBox;

namespace GuiForIPBan.App.ViewModels;

/// <summary>Bleibt beim Auffrischen dasselbe Objekt, damit Auswahl und Bildlauf stehen bleiben.</summary>
public sealed partial class IpRow : ObservableObject
{
    public IpRow(string ip) => Ip = ip;

    public string Ip { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(StateTone), nameof(IsBanned), nameof(UntilText), nameof(SortKey))]
    private IpState _state;

    [ObservableProperty] private int _failed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LastText))]
    private DateTime? _lastFailed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SinceText))]
    private DateTime? _banStart;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UntilText))]
    private DateTime? _banEnd;

    [ObservableProperty] private string _user = "";

    /// <summary>Hier gesperrt oder entsperrt, der Dienst hat es aber noch nicht übernommen.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(StateTone))]
    private string _pending = "";

    public bool IsBanned => State is IpState.Banned or IpState.BanPending;

    public string StateText => Pending.Length > 0 ? Pending : State switch
    {
        IpState.Banned => L.T("Gesperrt", "Banned"),
        IpState.BanPending => L.T("Wird gesperrt", "Being banned"),
        IpState.UnbanPending or IpState.UnbanPendingKeepWatching => L.T("Wird entsperrt", "Being unbanned"),
        _ => L.T("Beobachtet", "Watched"),
    };

    public string StateTone => Pending.Length > 0 ? "Info" : State switch
    {
        IpState.Banned => "Error",
        IpState.BanPending => "Warn",
        IpState.Watched => "Neutral",
        _ => "Info",
    };

    public int SortKey => State switch
    {
        IpState.Banned or IpState.BanPending => 0,
        IpState.Watched => 2,
        _ => 1,
    };

    public string LastText => LastFailed is { } t ? Ago(t) : "–";
    public string SinceText => BanStart is { } t ? t.ToString("g", L.Culture) : "–";

    public string UntilText
    {
        get
        {
            if (!IsBanned || BanEnd is not { } end) return "–";
            if (end.Year >= DateTime.Now.Year + 20) return L.T("dauerhaft", "permanent");
            var left = end - DateTime.Now;
            return left <= TimeSpan.Zero ? L.T("läuft ab", "expiring") : L.T($"noch {Duration.Short(left)}", $"{Duration.Short(left)} left");
        }
    }

    public string BanEndText => BanEnd is { } e && IsBanned ? e.ToString("g", L.Culture) : "";

    private static string Ago(DateTime t) => L.T($"vor {Duration.Short(DateTime.Now - t)}", $"{Duration.Short(DateTime.Now - t)} ago");

    public void Update(IpEntry e)
    {
        if (State != e.State && Pending.Length > 0) Pending = "";
        State = e.State;
        Failed = e.FailedCount;
        LastFailed = e.LastFailed;
        BanStart = e.BanStart;
        BanEnd = e.BanEnd;
        User = e.UserName;
        // Restzeit und „vor …“ laufen mit der Uhr
        OnPropertyChanged(nameof(UntilText));
        OnPropertyChanged(nameof(LastText));
    }
}

public sealed partial class MainViewModel
{
    public RowList Rows { get; } = [];

    /// <summary>Ersetzt alles in einem Schritt: zehntausende einzelne Änderungen ließen das Fenster einfrieren.</summary>
    public sealed class RowList : ObservableCollection<IpRow>
    {
        public void Replace(IEnumerable<IpRow> rows)
        {
            Items.Clear();
            foreach (var r in rows) Items.Add(r);
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
            OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
            OnCollectionChanged(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Reset));
        }
    }
    public ICollectionView RowsView { get; private set; } = null!;

    [ObservableProperty] private string _addressFilter = "All";
    [ObservableProperty] private string _addressSearch = "";
    [ObservableProperty] private int _shownCount;

    partial void OnAddressFilterChanged(string value) => RefreshView();
    partial void OnAddressSearchChanged(string value) => RefreshView();

    private void InitAddresses()
    {
        RowsView = CollectionViewSource.GetDefaultView(Rows);
        // eigener Vergleich statt SortDescriptions: die lesen jede Eigenschaft per Reflection (bei 50.000 Adressen Sekunden)
        ((ListCollectionView)RowsView).CustomSort = Comparer<IpRow>.Create((a, b) =>
            a.SortKey != b.SortKey ? a.SortKey.CompareTo(b.SortKey) :
            Nullable.Compare(b.BanStart, a.BanStart) is not 0 and var c ? c : Nullable.Compare(b.LastFailed, a.LastFailed));
        RowsView.Filter = o => o is IpRow r && Matches(r);
    }

    private bool Matches(IpRow r)
    {
        var ok = AddressFilter switch
        {
            "Banned" => r.IsBanned,
            "Watched" => r.State == IpState.Watched,
            _ => true,
        };
        var q = AddressSearch.Trim();
        return ok && (q.Length == 0 || r.Ip.Contains(q, StringComparison.OrdinalIgnoreCase) || r.User.Contains(q, StringComparison.OrdinalIgnoreCase));
    }

    private void RefreshView()
    {
        RowsView.Refresh();
        ShownCount = Rows.Count(Matches);
    }

    private void ApplyEntries()
    {
        // Ansicht nur neu ordnen, wenn sich etwas geändert hat: Refresh setzt sonst alle 5 s den Bildlauf zurück
        var sig = _entries.Aggregate(_entries.Count, (h, e) => HashCode.Combine(h, e.Ip, e.State));
        var changed = sig != _entriesSig;
        _entriesSig = sig;
        var byIp = Rows.ToDictionary(r => r.Ip, StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var fresh = new List<IpRow>();
        foreach (var e in _entries)
        {
            if (!seen.Add(e.Ip)) continue;
            if (!byIp.TryGetValue(e.Ip, out var row)) fresh.Add(row = new IpRow(e.Ip));
            row.Update(e);
        }
        // Aus der Datenbank verschwunden (entsperrt und vergessen). War sie nur hier vorgemerkt, noch warten.
        var gone = Rows.Where(r => !seen.Contains(r.Ip) && !(r.Pending.Length > 0 && PendingFiles > 0)).ToHashSet();
        var bulk = fresh.Count + gone.Count > 200;
        if (bulk)
        {
            Rows.Replace(Rows.Where(r => !gone.Contains(r)).Concat(fresh).ToList());
        }
        else
        {
            foreach (var r in gone) Rows.Remove(r);
            foreach (var r in fresh) Rows.Add(r);
        }
        if (PendingFiles == 0)
        {
            foreach (var r in Rows.Where(r => r.Pending.Length > 0)) r.Pending = "";
        }
        OnPropertyChanged(nameof(CountAll));
        OnPropertyChanged(nameof(CountBanned));
        OnPropertyChanged(nameof(CountWatched));
        OnPropertyChanged(nameof(HasRows));
        if (bulk) ShownCount = Rows.Count(Matches); // Replace hat die Ansicht schon neu geordnet
        else if (changed || fresh.Count + gone.Count > 0) RefreshView();
    }

    private int _entriesSig;

    public int CountAll => Rows.Count;
    public int CountBanned => Rows.Count(r => r.IsBanned);
    public int CountWatched => Rows.Count(r => r.State == IpState.Watched);
    public bool HasRows => Rows.Count > 0;

    /// <summary>Wann der Dienst die Datei abholt: „beim nächsten Durchlauf (alle 15 Sek.)“.</summary>
    private string CycleText => Duration.TryParse(Config?.Get("CycleTime"), out var c) && c > TimeSpan.Zero
        ? L.T($"beim nächsten Durchlauf (alle {Duration.Human(c, false)})", $"in the next cycle (every {Duration.Human(c, false)})")
        : L.T("beim nächsten Durchlauf", "in the next cycle");

    public async Task UnbanAsync(IReadOnlyList<IpRow> rows)
    {
        if (rows.Count == 0 || !NeedWrite()) return;
        var text = rows.Count == 1 ? rows[0].Ip : L.T($"{rows.Count} Adressen", $"{rows.Count} addresses");
        if (!await Ask.YesAsync(L.T("Entsperren?", "Unban?"),
                L.T($"{text} wieder zulassen. Versucht es weiter, sperrt IPBan erneut, sobald die Grenze wieder erreicht ist.",
                    $"Allow {text} again. If it keeps trying, IPBan bans again once the limit is reached."),
                L.T("Entsperren", "Unban"))) return;
        try
        {
            Commands.Unban(Install.Folder, rows.Select(r => r.Ip));
            foreach (var r in rows) r.Pending = L.T("Wird entsperrt …", "Unbanning …");
            Show(L.T($"{text} wird {CycleText} entsperrt.", $"{text} gets unbanned {CycleText}."), InfoBarSeverity.Success);
            await RefreshAsync(full: false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Show(L.T("Entsperren ging nicht: ", "Unban failed: ") + ex.Message, InfoBarSeverity.Error);
        }
    }

    /// <summary>Sperrt nach Prüfung: nie die eigene IP, und sagt, was IPBan ohnehin ablehnen würde (Whitelist, intern).</summary>
    public async Task BanAsync(IReadOnlyList<string> ips, bool ask = true, string note = "")
    {
        if (ips.Count == 0 || !NeedWrite()) return;
        var blocked = ips.Where(i => Commands.HitsOwn(i, [_stats.PublicIp, _stats.LocalIp])).ToList();
        if (blocked.Count > 0)
        {
            Show(L.T($"{string.Join(", ", blocked)} ist die eigene Adresse dieses PCs und wird nicht gesperrt.", $"{string.Join(", ", blocked)} is this PC's own address and is not banned."), InfoBarSeverity.Warning);
            ips = ips.Except(blocked).ToList();
            if (ips.Count == 0) return;
        }
        var white = Config?.GetList("Whitelist") ?? [];
        var whitelisted = ips.Where(i => Commands.Covers(white, i)).ToList();
        var internalIps = Config?.GetBool("ProcessInternalIPAddresses") == true ? [] : ips.Where(Commands.IsInternal).ToList();
        var notes = new List<string>();
        if (whitelisted.Count > 0) notes.Add(L.T($"Auf der Whitelist, IPBan sperrt sie nicht: {string.Join(", ", whitelisted)}", $"On the whitelist, IPBan won't ban them: {string.Join(", ", whitelisted)}"));
        if (internalIps.Count > 0) notes.Add(L.T($"Interne Adressen, IPBan lässt sie in Ruhe (Regeln → „Interne Adressen sperren“): {string.Join(", ", internalIps)}", $"Internal addresses, IPBan leaves them alone (Rules → “Ban internal addresses”): {string.Join(", ", internalIps)}"));
        if (ask || notes.Count > 0)
        {
            var text = ips.Count == 1 ? ips[0] : L.T($"{ips.Count} Adressen", $"{ips.Count} addresses");
            var body = L.T($"{text} in der Firewall sperren, so lange wie unter Regeln eingestellt.", $"Block {text} in the firewall for as long as set under Rules.");
            if (notes.Count > 0) body += "\n\n" + string.Join("\n", notes);
            if (!await Ask.YesAsync(L.T("Sperren?", "Ban?"), body, L.T("Sperren", "Ban"))) return;
        }
        try
        {
            Commands.Ban(Install.Folder, ips);
            MarkOwnBans(ips);
            var set = ips.ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var r in Rows.Where(r => set.Contains(r.Ip))) r.Pending = L.T("Wird gesperrt …", "Banning …");
            Show(L.T($"Wird {CycleText} gesperrt.", $"Gets banned {CycleText}.") + note, note.Length > 0 ? InfoBarSeverity.Warning : InfoBarSeverity.Success);
            await RefreshAsync(full: false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Show(L.T("Sperren ging nicht: ", "Ban failed: ") + ex.Message, InfoBarSeverity.Error);
        }
    }

    /// <summary>Dialog „IP sperren“: eine oder mehrere Adressen, je Zeile oder durch Komma/Leerzeichen getrennt.</summary>
    [RelayCommand]
    private async Task BanDialog()
    {
        if (!NeedWrite()) return;
        var input = new TextBox
        {
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            MinHeight = 120,
            MaxHeight = 260,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            PlaceholderText = "203.0.113.7\n2001:db8::1",
            Margin = new Thickness(0, 10, 0, 0),
        };
        var hint = new System.Windows.Controls.TextBlock { Margin = new Thickness(0, 6, 0, 0), FontSize = 12, TextWrapping = TextWrapping.Wrap };
        hint.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "TextFillColorSecondaryBrush");
        input.TextChanged += (_, _) =>
        {
            var (ok, bad) = SplitIps(input.Text);
            hint.Text = bad.Count > 0
                ? L.T($"{ok.Count} gültig · nicht erkannt: {string.Join(", ", bad.Take(5))}", $"{ok.Count} valid · not recognised: {string.Join(", ", bad.Take(5))}")
                : L.T($"{ok.Count} gültige Adressen", $"{ok.Count} valid addresses");
        };
        input.Loaded += (_, _) => input.Focus();
        var panel = new StackPanel();
        panel.Children.Add(new System.Windows.Controls.TextBlock { Text = L.T("Eine Adresse je Zeile (IPv4 oder IPv6). Netze gehören auf die Blacklist unter Listen.", "One address per line (IPv4 or IPv6). Networks belong on the blacklist under Lists."), TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(input);
        panel.Children.Add(hint);
        if (!await Ask.FormAsync(L.T("Adressen sperren", "Ban addresses"), panel, L.T("Weiter", "Next"))) return;
        var (ips, wrong) = SplitIps(input.Text);
        if (ips.Count == 0)
        {
            Show(L.T("Keine gültige Adresse eingegeben.", "No valid address entered."), InfoBarSeverity.Warning);
            return;
        }
        var note = wrong.Count > 0 ? L.T($" Nicht erkannt und übersprungen: {string.Join(", ", wrong.Take(5))}", $" Not recognised and skipped: {string.Join(", ", wrong.Take(5))}") : "";
        await BanAsync(ips, ask: false, note);
    }

    internal static (List<string> Ok, List<string> Bad) SplitIps(string text)
    {
        var parts = text.Split([',', ';', ' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        // in der Schreibweise der Datenbank, sonst gälte 2001:DB8:0::1 nach dem Sperren als fremde Adresse
        return (parts.Where(Commands.IsIp).Select(p => System.Net.IPAddress.Parse(p).ToString()).Distinct().ToList(), parts.Where(p => !Commands.IsIp(p)).ToList());
    }

    /// <summary>„Immer erlauben“: auf die Whitelist und, falls gesperrt, gleich entsperren.</summary>
    public async Task AllowAsync(IReadOnlyList<IpRow> rows)
    {
        if (rows.Count == 0 || !NeedWrite()) return;
        var text = rows.Count == 1 ? rows[0].Ip : L.T($"{rows.Count} Adressen", $"{rows.Count} addresses");
        if (!await Ask.YesAsync(L.T("Immer erlauben?", "Always allow?"),
                L.T($"{text} auf die Whitelist setzen. IPBan sperrt sie dann nie mehr, egal wie oft eine Anmeldung fehlschlägt.",
                    $"Put {text} on the whitelist. IPBan will never ban them again, however often a login fails."),
                L.T("Immer erlauben", "Always allow"))) return;
        if (!await AddToListAsync("Whitelist", rows.Select(r => r.Ip).ToList())) return;
        var banned = rows.Where(r => r.IsBanned).ToList();
        if (banned.Count == 0) return;
        try
        {
            Commands.Unban(Install.Folder, banned.Select(r => r.Ip));
            foreach (var r in banned) r.Pending = L.T("Wird entsperrt …", "Unbanning …");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Show(L.T("Entsperren ging nicht: ", "Unban failed: ") + ex.Message, InfoBarSeverity.Error);
        }
    }

    public void CopyIps(IReadOnlyList<IpRow> rows)
    {
        if (rows.Count == 0) return;
        try { Clipboard.SetText(string.Join(Environment.NewLine, rows.Select(r => r.Ip))); }
        catch (System.Runtime.InteropServices.COMException) { return; }
        Show(rows.Count == 1 ? L.T($"{rows[0].Ip} kopiert.", $"{rows[0].Ip} copied.") : L.T($"{rows.Count} Adressen kopiert.", $"{rows.Count} addresses copied."));
    }

    /// <summary>Nachschlagen bei AbuseIPDB (öffnet nur den Browser; die Adresse geht erst mit dem Klick dorthin).</summary>
    public void Lookup(IpRow row) => OpenUrl("https://www.abuseipdb.com/check/" + Uri.EscapeDataString(row.Ip));
}
