using Microsoft.Data.Sqlite;

namespace GuiForIPBan.Core;

/// <summary>Zustände wie in IPBanDB.IPAddressState.</summary>
public enum IpState
{
    Banned = 0,
    BanPending = 1,
    UnbanPending = 2,
    Watched = 3,
    UnbanPendingKeepWatching = 4,
}

public sealed record IpEntry(
    string Ip,
    IpState State,
    int FailedCount,
    DateTime? LastFailed,
    DateTime? BanStart,
    DateTime? BanEnd,
    string UserName)
{
    public bool IsBanned => State is IpState.Banned or IpState.BanPending;
}

/// <summary>Liest ipban.sqlite nur lesend. Geschrieben wird nie direkt: Sperren und Entsperren gehen über ban.txt/unban.txt (<see cref="Commands"/>).</summary>
public static class BanDb
{
    public static List<IpEntry> Read(string dbFile)
    {
        var list = new List<IpEntry>();
        if (!File.Exists(dbFile)) return list;
        // Pooling aus: sonst bliebe die Datei offen und IPBan ließe sich nicht deinstallieren oder verschieben
        var cs = new SqliteConnectionStringBuilder { DataSource = dbFile, Mode = SqliteOpenMode.ReadOnly, Cache = SqliteCacheMode.Private, DefaultTimeout = 5, Pooling = false }.ToString();
        using var conn = new SqliteConnection(cs);
        conn.Open();
        using var cmd = conn.CreateCommand();
        // UserName und BanEndDate kamen in neueren IPBan-Versionen dazu: Spalten erst nachsehen
        var cols = Columns(conn);
        var user = cols.Contains("UserName") ? "UserName" : "''";
        var end = cols.Contains("BanEndDate") ? "BanEndDate" : "NULL";
        var state = cols.Contains("State") ? "State" : "CASE WHEN BanDate IS NULL THEN 3 ELSE 0 END";
        cmd.CommandText = $"SELECT IPAddressText, {state}, FailedLoginCount, LastFailedLogin, BanDate, {end}, {user} FROM IPAddresses";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new IpEntry(
                r.GetString(0),
                r.IsDBNull(1) ? IpState.Watched : (IpState)r.GetInt32(1),
                r.IsDBNull(2) ? 0 : (int)Math.Min(int.MaxValue, r.GetInt64(2)),
                Time(r, 3),
                Time(r, 4),
                Time(r, 5),
                r.IsDBNull(6) ? "" : r.GetString(6)));
        }
        return list;
    }

    private static HashSet<string> Columns(SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "PRAGMA table_info(IPAddresses)";
        using var r = cmd.ExecuteReader();
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (r.Read()) set.Add(r.GetString(1));
        return set;
    }

    // IPBan speichert Unix-Millisekunden in UTC
    private static DateTime? Time(SqliteDataReader r, int i)
    {
        if (r.IsDBNull(i)) return null;
        var ms = r.GetInt64(i);
        if (ms <= 0) return null;
        try { return DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime; }
        catch (ArgumentOutOfRangeException) { return null; }
    }
}
