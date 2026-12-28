using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GuiForIPBan.Core;
using Wpf.Ui.Controls;

namespace GuiForIPBan.App.ViewModels;

public sealed record ListEntry(string Text)
{
    private string Address => Commands.WithoutNote(Text);

    /// <summary>Von Hand in die Config geschrieben: über die Oberfläche kommt so ein Eintrag nicht auf die Liste.</summary>
    private bool IsBad => Commands.IsBadRange(Address);

    public string Tone => IsBad ? "Warn" : "";

    public string? Hint => IsBad ? L.T("Zuerst die kleinere, dann die größere Adresse, z. B. 1.2.3.4-1.2.3.9. Bitte den Eintrag entfernen und richtig neu anlegen.",
        "The lower address comes first, then the higher one, e.g. 1.2.3.4-1.2.3.9. Please remove the entry and add it again correctly.") : null;

    public string Kind =>
        Commands.IsIp(Address) ? "IP" :
        Commands.IsCidr(Address) ? L.T("Netz", "Network") :
        Commands.IsRange(Address) ? L.T("Bereich", "Range") :
        IsBad ? L.T("Ungültiger Bereich", "Invalid range") :
        Text.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? L.T("Liste (URL)", "List (URL)") :
        L.T("Name (DNS)", "Name (DNS)");

    public SymbolRegular Icon =>
        Commands.IsIp(Address) ? SymbolRegular.Desktop24 :
        Commands.IsCidr(Address) || Commands.IsRange(Address) ? SymbolRegular.Organization24 :
        IsBad ? SymbolRegular.Warning24 :
        Text.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? SymbolRegular.Link24 :
        SymbolRegular.Globe24;
}

public sealed partial class MainViewModel
{
    public ObservableCollection<ListEntry> Whitelist { get; } = [];
    public ObservableCollection<ListEntry> Blacklist { get; } = [];

    [ObservableProperty] private string _newWhite = "";
    [ObservableProperty] private string _newBlack = "";

    public string PublicIp => _stats.PublicIp;
    public string LocalNet => Commands.IsIp(_stats.LocalIp) && !_stats.LocalIp.Contains(':')
        ? string.Join('.', _stats.LocalIp.Split('.')[..3]) + ".0/24" : "";

    /// <summary>Läuft der Dienst länger, als Archive bleiben, fehlen die eigenen Adressen im Log: dann die gemerkten nehmen.</summary>
    private void RememberOwnIps()
    {
        var changed = false;
        if (_stats.PublicIp.Length > 0) changed |= Remember(_stats.PublicIp, Settings.KnownPublicIp, v => Settings.KnownPublicIp = v);
        else _stats.PublicIp = Settings.KnownPublicIp;
        if (_stats.LocalIp.Length > 0) changed |= Remember(_stats.LocalIp, Settings.KnownLocalIp, v => Settings.KnownLocalIp = v);
        else _stats.LocalIp = Settings.KnownLocalIp;
        if (changed) SaveSettings();

        static bool Remember(string seen, string known, Action<string> set)
        {
            if (seen == known || !Commands.IsIp(seen)) return false;
            set(seen);
            return true;
        }
    }

    private void ApplyConfig()
    {
        Fill(Whitelist, Config?.GetList("Whitelist") ?? []);
        Fill(Blacklist, Config?.GetList("Blacklist") ?? []);
        OnPropertyChanged(nameof(PublicIp));
        OnPropertyChanged(nameof(LocalNet));
        LoadRules();
        LoadSources();
    }

    private static void Fill(ObservableCollection<ListEntry> target, List<string> items)
    {
        if (target.Select(e => e.Text).SequenceEqual(items)) return;
        target.Clear();
        foreach (var i in items) target.Add(new ListEntry(i));
    }

    [RelayCommand]
    private async Task AddWhite()
    {
        if (await AddFromInputAsync("Whitelist", NewWhite)) NewWhite = "";
    }

    [RelayCommand]
    private async Task AddBlack()
    {
        if (await AddFromInputAsync("Blacklist", NewBlack)) NewBlack = "";
    }

    [RelayCommand]
    private Task AddPublicIp() => AddToListAsync("Whitelist", [PublicIp]);

    [RelayCommand]
    private Task AddLocalNet() => AddToListAsync("Whitelist", [LocalNet]);

    private async Task<bool> AddFromInputAsync(string key, string input)
    {
        var parts = input.Split([',', ';', ' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        if (parts.Count == 0) return false;
        var bad = parts.Where(p => !Commands.IsListEntry(p)).ToList();
        if (bad.Count > 0)
        {
            Show(L.T($"Nicht erkannt: {string.Join(", ", bad)}. Erlaubt sind IP, Netz (1.2.3.0/24), Bereich (1.2.3.4-1.2.3.9), http(s)-Adresse einer Liste oder Rechnername.",
                     $"Not recognised: {string.Join(", ", bad)}. Allowed are IP, network (1.2.3.0/24), range (1.2.3.4-1.2.3.9), http(s) address of a list or host name."), InfoBarSeverity.Warning);
            return false;
        }
        if (key == "Blacklist")
        {
            var own = parts.Where(p => Commands.HitsOwn(p, [_stats.PublicIp, _stats.LocalIp])).ToList();
            if (own.Count > 0)
            {
                Show(L.T($"{string.Join(", ", own)} enthält die eigene Adresse dieses PCs und kommt nicht auf die Blacklist.", $"{string.Join(", ", own)} contains this PC's own address and does not go on the blacklist."), InfoBarSeverity.Warning);
                return false;
            }
        }
        return await AddToListAsync(key, parts);
    }

    /// <summary>Hängt Einträge an Whitelist/Blacklist an und speichert sofort in ipban.override.config.</summary>
    public async Task<bool> AddToListAsync(string key, IReadOnlyList<string> items)
    {
        if (!NeedWrite() || !ReloadConfig()) return false;
        var list = Config!.GetList(key);
        var added = items.Where(i => i.Length > 0 && !list.Contains(i, StringComparer.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (added.Count == 0)
        {
            Show(L.T("Steht schon auf der Liste.", "Already on the list."));
            return true;
        }
        if (!SaveConfig(new Dictionary<string, string> { [key] = string.Join(",", list.Concat(added)) })) return false;
        Show(L.T($"{string.Join(", ", added)} steht jetzt auf der {ListName(key)}.", $"{string.Join(", ", added)} is now on the {ListName(key)}."), InfoBarSeverity.Success);
        await RefreshAsync();
        return true;
    }

    public async Task RemoveFromListAsync(string key, ListEntry entry)
    {
        if (!NeedWrite()) return;
        if (!await Ask.YesAsync(L.T("Entfernen?", "Remove?"),
                L.T($"{entry.Text} von der {ListName(key)} nehmen.", $"Take {entry.Text} off the {ListName(key)}."),
                L.T("Entfernen", "Remove"))) return;
        if (!ReloadConfig()) return;
        var list = Config!.GetList(key).Where(i => !i.Equals(entry.Text, StringComparison.OrdinalIgnoreCase));
        if (!SaveConfig(new Dictionary<string, string> { [key] = string.Join(",", list) })) return;
        Show(L.T($"{entry.Text} entfernt.", $"{entry.Text} removed."), InfoBarSeverity.Success);
        await RefreshAsync();
    }

    /// <summary>Vor dem Ändern frisch einlesen: jemand könnte die Datei inzwischen im Editor geändert haben.</summary>
    private bool ReloadConfig()
    {
        try
        {
            Config = IpbanConfig.Load(Install.ConfigFile, Install.OverrideFile);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Xml.XmlException)
        {
            Show(L.T("Konfiguration nicht lesbar: ", "Configuration not readable: ") + ex.Message, InfoBarSeverity.Error);
            return false;
        }
    }

    private static string ListName(string key) => key == "Whitelist" ? "Whitelist" : "Blacklist";

    /// <summary>Schreibt in ipban.override.config; der Dienst liest die Datei selbst neu ein (kein Neustart nötig).</summary>
    private bool SaveConfig(IReadOnlyDictionary<string, string> changes)
    {
        if (Config is null) return false;
        try
        {
            Config.Save(changes);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Xml.XmlException or InvalidDataException)
        {
            Show(L.T("Konfiguration nicht gespeichert: ", "Configuration not saved: ") + ex.Message, InfoBarSeverity.Error);
            return false;
        }
    }
}
