using System.Globalization;

namespace GuiForIPBan.Core;

/// <summary>Zeitangaben von IPBan: „TT:HH:MM:SS“, 00:00:00:00 heißt beim Sperren „so lange wie möglich“ (9999 Tage).</summary>
public static class Duration
{
    public static bool TryParse(string? text, out TimeSpan value)
    {
        value = TimeSpan.Zero;
        var parts = (text ?? "").Trim().Split(':');
        if (parts.Length != 4) return false;
        var n = new int[4];
        for (var i = 0; i < 4; i++)
            if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out n[i])) return false;
        if (n[0] > 10675198) return false; // mehr fasst TimeSpan nicht
        if (n[1] > 23 || n[2] > 59 || n[3] > 59) return false;
        value = new TimeSpan(n[0], n[1], n[2], n[3]);
        return true;
    }

    public static string Format(TimeSpan t) =>
        string.Create(CultureInfo.InvariantCulture, $"{(int)t.TotalDays:00}:{t.Hours:00}:{t.Minutes:00}:{t.Seconds:00}");

    /// <summary>Mehrere Sperrstufen, durch Komma getrennt. null, wenn ein Teil keine gültige Zeit ist.</summary>
    public static List<TimeSpan>? ParseList(string? text)
    {
        var list = new List<TimeSpan>();
        foreach (var part in (text ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!TryParse(part, out var t)) return null;
            list.Add(t);
        }
        return list;
    }

    public static string FormatList(IEnumerable<TimeSpan> list) => string.Join(",", list.Select(Format));

    /// <summary>Lesbar für Menschen: „1 Tag“, „2 Std. 30 Min.“, „dauerhaft“ für 0.</summary>
    public static string Human(TimeSpan t, bool zeroIsForever = true)
    {
        if (t <= TimeSpan.Zero) return zeroIsForever ? L.T("dauerhaft", "permanent") : L.T("0 Sek.", "0 s");
        var parts = new List<string>();
        if (t.Days > 0) parts.Add(t.Days == 1 ? L.T("1 Tag", "1 day") : L.T($"{t.Days} Tage", $"{t.Days} days"));
        if (t.Hours > 0) parts.Add(L.T($"{t.Hours} Std.", $"{t.Hours} h"));
        if (t.Minutes > 0) parts.Add(L.T($"{t.Minutes} Min.", $"{t.Minutes} min"));
        if (t.Seconds > 0) parts.Add(L.T($"{t.Seconds} Sek.", $"{t.Seconds} s"));
        return string.Join(" ", parts);
    }

    /// <summary>Wie lange etwas her ist bzw. noch dauert, kurz: „vor 5 Min.“, „noch 3 Std.“.</summary>
    public static string Short(TimeSpan t)
    {
        t = t.Duration();
        if (t.TotalMinutes < 1) return L.T("< 1 Min.", "< 1 min");
        if (t.TotalHours < 1) return L.T($"{(int)t.TotalMinutes} Min.", $"{(int)t.TotalMinutes} min");
        if (t.TotalDays < 2) return L.T($"{(int)t.TotalHours} Std.", $"{(int)t.TotalHours} h");
        return L.T($"{(int)t.TotalDays} Tage", $"{(int)t.TotalDays} days");
    }
}
