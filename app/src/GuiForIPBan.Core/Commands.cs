using System.Net;
using System.Net.Sockets;

namespace GuiForIPBan.Core;

/// <summary>
/// IPBans eigene Schnittstelle: ban*.txt / unban*.txt im Programmordner, eine IP je Zeile. Der Dienst holt sie im
/// nächsten Durchlauf (CycleTime, Standard 15 s) und trägt Datenbank und Firewall gemeinsam nach.
/// </summary>
public static class Commands
{
    public static string Ban(string folder, IEnumerable<string> ips) => Write(folder, "ban", ips);

    public static string Unban(string folder, IEnumerable<string> ips) => Write(folder, "unban", ips);

    private static string Write(string folder, string prefix, IEnumerable<string> ips)
    {
        var lines = ips.Select(i => i.Trim()).Where(IsIp).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (lines.Count == 0) throw new ArgumentException("no ip address");
        // erst unter anderem Namen schreiben, dann umbenennen: der Dienst sieht nie eine halbe Datei
        var name = $"{prefix}_gui_{DateTime.UtcNow:yyyyMMddHHmmssfff}_{Guid.NewGuid().ToString("N")[..6]}";
        var tmp = Path.Combine(folder, name + ".tmp");
        var file = Path.Combine(folder, name + ".txt");
        File.WriteAllLines(tmp, lines);
        File.Move(tmp, file);
        return file;
    }

    public static int Pending(string folder)
    {
        try { return Directory.GetFiles(folder, "*ban_gui_*.txt").Length; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return 0; }
    }

    /// <summary>Einzelne IPv4/IPv6-Adresse, wie IPBan sie in ban.txt annimmt (IPAddress.TryParse, ohne Bereich).</summary>
    public static bool IsIp(string text) =>
        !string.IsNullOrWhiteSpace(text) && !text.Contains('/') && IPAddress.TryParse(text.Trim(), out var ip)
        && ip.AddressFamily is AddressFamily.InterNetwork or AddressFamily.InterNetworkV6
        // „1“ oder „10.1“ nimmt IPAddress.TryParse auch an, gemeint ist das fast nie
        && (ip.AddressFamily == AddressFamily.InterNetworkV6 || text.Trim().Count(c => c == '.') == 3);

    /// <summary>Netz in CIDR-Schreibweise (192.168.0.0/24, 2001:db8::/32).</summary>
    public static bool IsCidr(string text)
    {
        var parts = text.Trim().Split('/');
        if (parts.Length != 2 || !IsIp(parts[0]) || !int.TryParse(parts[1], out var bits) || bits < 0) return false;
        return bits <= (parts[0].Contains(':') ? 128 : 32);
    }

    /// <summary>Bereich von–bis (1.2.3.4-1.2.3.9), beide Enden aus derselben Familie, das kleinere zuerst.</summary>
    public static bool IsRange(string text)
    {
        if (text.Split('-') is not [var a, var b] || !IsIp(a) || !IsIp(b)) return false;
        var from = Plain(IPAddress.Parse(a.Trim())).GetAddressBytes();
        var to = Plain(IPAddress.Parse(b.Trim())).GetAddressBytes();
        return from.Length == to.Length && from.AsSpan().SequenceCompareTo(to) <= 0;
    }

    /// <summary>Zwei Adressen mit Bindestrich, aber kein gültiger Bereich: verdreht oder IPv4 mit IPv6 gemischt.</summary>
    public static bool IsBadRange(string text) => text.Split('-') is [var a, var b] && IsIp(a) && IsIp(b) && !IsRange(text);

    /// <summary>Was IPBan in Whitelist/Blacklist versteht: IP, Netz, Bereich, URL oder Rechnername.</summary>
    public static bool IsListEntry(string text)
    {
        text = text.Trim();
        if (text.Length == 0 || text.Contains(',') || text.Contains('|')) return false;
        if (IsIp(text) || IsCidr(text) || IsRange(text)) return true;
        if (Uri.TryCreate(text, UriKind.Absolute, out var u) && u.Scheme is "http" or "https") return true;
        // letzter Namensteil mit Buchstaben: sonst ginge eine vertippte IP (203.0.113.777) als Rechnername durch
        return Uri.CheckHostName(text) == UriHostNameType.Dns && text.TrimEnd('.').Split('.') is [_, .., var tld] && tld.Any(char.IsAsciiLetter);
    }

    /// <summary>Private, Loopback- und Link-Local-Adressen; IPBan lässt sie ohne ProcessInternalIPAddresses in Ruhe.</summary>
    public static bool IsInternal(string text)
    {
        if (!IPAddress.TryParse(text, out var ip)) return false;
        if (IPAddress.IsLoopback(ip)) return true;
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (ip.AddressFamily == AddressFamily.InterNetworkV6) return ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6UniqueLocal;
        var b = ip.GetAddressBytes();
        return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254) || (b[0] == 100 && b[1] >= 64 && b[1] <= 127);
    }

    /// <summary>Nur die Adresse: IPBan erlaubt je Eintrag „adresse?zeit?notiz“ (früher mit |).</summary>
    public static string WithoutNote(string entry) =>
        entry.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? entry.Trim() : entry.Split('?', '|')[0].Trim();

    private static IPAddress Plain(IPAddress ip) => ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip;

    /// <summary>Liegt die IP in einem Eintrag der Liste (genaue IP, Netz oder Bereich)? URLs und Namen kann nur der Dienst auflösen.</summary>
    public static bool Covers(IEnumerable<string> entries, string ipText)
    {
        if (!IPAddress.TryParse(ipText, out var ip)) return false;
        ip = Plain(ip);
        foreach (var e in entries)
        {
            var t = WithoutNote(e);
            if (IPAddress.TryParse(t, out var other) && Plain(other).Equals(ip)) return true;
            if (IsCidr(t) && InNet(ip, t)) return true;
            if (IsRange(t) && InRange(ip, t)) return true;
        }
        return false;
    }

    /// <summary>Trifft der Eintrag (IP, Netz oder Bereich) eine der eigenen Adressen? Vergleicht Adressen, nicht Schreibweisen (IPv6).</summary>
    public static bool HitsOwn(string entry, IEnumerable<string> own) => own.Any(ip => ip.Length > 0 && Covers([entry], ip));

    private static bool InRange(IPAddress ip, string range)
    {
        var ends = range.Split('-').Select(p => Plain(IPAddress.Parse(p.Trim()))).ToArray();
        if (ends.Any(e => e.AddressFamily != ip.AddressFamily)) return false;
        var a = ip.GetAddressBytes();
        return a.AsSpan().SequenceCompareTo(ends[0].GetAddressBytes()) >= 0 && a.AsSpan().SequenceCompareTo(ends[1].GetAddressBytes()) <= 0;
    }

    // eigener Vergleich statt IPNetwork.TryParse: das lehnt „192.168.1.5/24“ (Hostbits gesetzt) ab, IPBan nimmt es an
    private static bool InNet(IPAddress ip, string cidr)
    {
        var p = cidr.Split('/');
        var net = IPAddress.Parse(p[0]);
        if (net.AddressFamily != ip.AddressFamily) return false;
        var a = ip.GetAddressBytes();
        var b = net.GetAddressBytes();
        var bits = int.Parse(p[1]);
        for (var i = 0; i < a.Length && bits > 0; i++, bits -= 8)
        {
            var mask = bits >= 8 ? 0xFF : (byte)(0xFF << (8 - bits));
            if ((a[i] & mask) != (b[i] & mask)) return false;
        }
        return true;
    }
}
