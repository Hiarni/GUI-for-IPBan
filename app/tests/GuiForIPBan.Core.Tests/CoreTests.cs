using Microsoft.Data.Sqlite;

namespace GuiForIPBan.Core.Tests;

public sealed class CoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "ipbangui-tests-" + Guid.NewGuid().ToString("N")[..8]);

    public CoreTests()
    {
        Directory.CreateDirectory(_dir);
        L.Set(UiLanguage.German);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(_dir, true); } catch (IOException) { }
    }

    [Theory]
    [InlineData("01:00:00:00", 1, 0, 0, 0)]
    [InlineData("00:00:00:15", 0, 0, 0, 15)]
    [InlineData("365:12:30:05", 365, 12, 30, 5)]
    public void Duration_round_trip(string text, int d, int h, int m, int s)
    {
        Assert.True(Duration.TryParse(text, out var t));
        Assert.Equal(new TimeSpan(d, h, m, s), t);
        Assert.Equal(text, Duration.Format(t));
    }

    [Theory]
    [InlineData("")]
    [InlineData("1:00:00")]
    [InlineData("00:24:00:00")]
    [InlineData("00:00:60:00")]
    [InlineData("-1:00:00:00")]
    [InlineData("99999999:00:00:00")]
    public void Duration_rejects_bad_text(string text) => Assert.False(Duration.TryParse(text, out _));

    [Fact]
    public void Duration_list_and_human()
    {
        Assert.Equal([TimeSpan.FromDays(1), TimeSpan.FromDays(7)], Duration.ParseList("01:00:00:00, 07:00:00:00"));
        Assert.Null(Duration.ParseList("01:00:00:00,kaputt"));
        Assert.Equal("dauerhaft", Duration.Human(TimeSpan.Zero));
        Assert.Equal("1 Tag 2 Std.", Duration.Human(new TimeSpan(1, 2, 0, 0)));
    }

    [Theory]
    [InlineData("1.2.3.4", true)]
    [InlineData("2001:db8::1", true)]
    [InlineData("10.1", false)]
    [InlineData("1.2.3.4/24", false)]
    [InlineData("kein", false)]
    public void Ip_check(string text, bool ok) => Assert.Equal(ok, Commands.IsIp(text));

    [Theory]
    [InlineData("192.168.0.0/24", true)]
    [InlineData("2001:db8::/32", true)]
    [InlineData("1.2.3.4/33", false)]
    [InlineData("https://uptimerobot.com/inc/files/ips/IPv4andIPv6.txt", true)]
    [InlineData("mein.server.at", true)]
    [InlineData("a,b", false)]
    [InlineData("localhost", false)]
    public void List_entry_check(string text, bool ok) => Assert.Equal(ok, Commands.IsListEntry(text));

    [Fact]
    public void Covers_ip_and_networks()
    {
        string[] list = ["5.6.7.8", "192.168.50.0/24", "10.0.0.5/8"];
        Assert.True(Commands.Covers(list, "5.6.7.8"));
        Assert.True(Commands.Covers(list, "192.168.50.44"));
        Assert.True(Commands.Covers(list, "10.200.1.1"));
        Assert.False(Commands.Covers(list, "192.168.51.1"));
        Assert.True(Commands.IsInternal("192.168.1.1"));
        Assert.False(Commands.IsInternal("203.0.113.50"));
    }

    [Fact]
    public void Own_ip_is_found_by_address_not_by_spelling()
    {
        string[] own = ["203.0.113.50", "2001:db8::1", ""];
        Assert.True(Commands.HitsOwn("203.0.113.50", own));
        Assert.True(Commands.HitsOwn("203.0.113.0/24", own));
        Assert.True(Commands.HitsOwn("2001:DB8:0::1", own));
        Assert.True(Commands.HitsOwn("2001:db8::/32", own));
        Assert.False(Commands.HitsOwn("203.0.114.0/24", own));
        Assert.False(Commands.HitsOwn("example.com", own));
        Assert.False(Commands.HitsOwn("203.0.113.50", ["", ""]));
    }

    [Theory]
    [InlineData("203.0.113.777", false)] // Tippfehler, kein Rechnername
    [InlineData("1.2.3", false)]
    [InlineData("203.0.113.1-203.0.113.99", true)]
    [InlineData("2001:db8::1-2001:db8::9", true)]
    [InlineData("203.0.113.1-2001:db8::9", false)]
    [InlineData("203.0.113.99-203.0.113.1", false)]
    [InlineData("203.0.113.1-203.0.113.777", false)]
    [InlineData("mein-server.example.com", true)]
    [InlineData("server.xn--p1ai", true)]
    public void Typos_are_no_host_names_and_ranges_are_known(string text, bool ok) => Assert.Equal(ok, Commands.IsListEntry(text));

    [Fact]
    public void Covers_ranges_mapped_addresses_and_notes()
    {
        Assert.True(Commands.HitsOwn("203.0.113.1-203.0.113.99", ["203.0.113.50"]));
        Assert.False(Commands.HitsOwn("203.0.113.1-203.0.113.49", ["203.0.113.50"]));
        Assert.True(Commands.HitsOwn("2001:db8::1-2001:db8::ff", ["2001:db8::a"]));
        // dieselbe Adresse, als IPv6 geschrieben
        Assert.True(Commands.HitsOwn("::ffff:203.0.113.50", ["203.0.113.50"]));
        Assert.True(Commands.Covers(["203.0.113.50"], "::ffff:203.0.113.50"));
        // IPBan erlaubt je Eintrag „adresse?zeit?notiz“
        Assert.True(Commands.Covers(["203.0.113.50?2026-01-01T00:00:00Z?Büro"], "203.0.113.50"));
        Assert.True(Commands.Covers(["203.0.113.0/24?2026-01-01T00:00:00Z?Büro"], "203.0.113.50"));
    }

    [Fact]
    public void Ban_file_has_only_valid_ips_and_no_tmp_left()
    {
        var file = Commands.Ban(_dir, ["1.2.3.4", " 1.2.3.4 ", "quatsch", "2001:db8::7"]);
        Assert.StartsWith("ban_gui_", Path.GetFileName(file));
        Assert.Equal(["1.2.3.4", "2001:db8::7"], File.ReadAllLines(file));
        Assert.Empty(Directory.GetFiles(_dir, "*.tmp"));
        Assert.Equal(1, Commands.Pending(_dir));
        // IPBan sucht mit „ban*.txt“: eine Entsperr-Datei darf darunter nicht fallen
        var unban = Commands.Unban(_dir, ["1.2.3.4"]);
        Assert.Single(Directory.GetFiles(_dir, "ban*.txt"));
        Assert.Contains(unban, Directory.GetFiles(_dir, "unban*.txt"));
        Assert.Throws<ArgumentException>(() => Commands.Ban(_dir, ["nichts"]));
    }

    private const string BaseXml = """
        <?xml version="1.0"?>
        <configuration>
          <ExpressionsToBlock><Groups>
            <Group><Source>RDP</Source><Path>Security</Path><FailedLoginThreshold>0</FailedLoginThreshold></Group>
          </Groups></ExpressionsToBlock>
          <LogFilesToParse><LogFiles>
            <LogFile><Source>SSH</Source><PathAndMask>
              /var/log/auth*.log
              /var/log/secure*
            </PathAndMask><PlatformRegex>Linux</PlatformRegex></LogFile>
          </LogFiles></LogFilesToParse>
          <appSettings>
            <add key="FailedLoginAttemptsBeforeBan" value="5"/>
            <add key="BanTime" value="01:00:00:00"/>
            <add key="Whitelist" value=""/>
          </appSettings>
        </configuration>
        """;

    private const string OverrideXml = """
        <?xml version="1.0"?>
        <configuration>
        	<!-- eigener Kommentar -->
        	<appSettings>
        		<add key="BanTime" value="02:00:00:00"/>
        	</appSettings>
        </configuration>
        """;

    [Fact]
    public void Config_override_wins_and_save_keeps_base_untouched()
    {
        var b = Path.Combine(_dir, "ipban.config");
        var o = Path.Combine(_dir, "ipban.override.config");
        File.WriteAllText(b, BaseXml);
        File.WriteAllText(o, OverrideXml);
        var before = File.ReadAllText(b);

        var c = IpbanConfig.Load(b, o);
        Assert.Equal("02:00:00:00", c.Get("BanTime"));
        Assert.Equal(5, c.GetInt("FailedLoginAttemptsBeforeBan", 0));
        Assert.Equal(2, c.Rules.Count);
        Assert.True(IpbanConfig.ForWindows(c.Rules[0]));
        Assert.False(IpbanConfig.ForWindows(c.Rules[1]));
        Assert.Equal("/var/log/auth*.log\n/var/log/secure*", c.Rules[1].Where);

        c.Save(new Dictionary<string, string>
        {
            ["BanTime"] = "01:00:00:00",                    // gleich wie ipban.config: Eintrag fliegt raus
            ["FailedLoginAttemptsBeforeBan"] = "3",         // neu in der Override-Datei
            ["Whitelist"] = "1.2.3.4,10.0.0.0/8",
            ["ProcessToRunOnBan"] = "a.exe|x\nb.exe|y",     // mehrzeilig
        });

        Assert.Equal(before, File.ReadAllText(b));
        Assert.True(File.Exists(o + ".bak"));
        var text = File.ReadAllText(o);
        Assert.Contains("eigener Kommentar", text);
        Assert.DoesNotContain("BanTime", text);

        var again = IpbanConfig.Load(b, o);
        Assert.Equal("01:00:00:00", again.Get("BanTime"));
        Assert.Equal("3", again.Get("FailedLoginAttemptsBeforeBan"));
        Assert.Equal(["1.2.3.4", "10.0.0.0/8"], again.GetList("Whitelist"));
        Assert.Equal("a.exe|x\nb.exe|y", again.Get("ProcessToRunOnBan"));
        Assert.False(again.IsOverridden("BanTime"));

        // Zurück auf den Standard: Override-Datei bleibt gültig, die Einträge sind weg
        again.Save(new Dictionary<string, string> { ["FailedLoginAttemptsBeforeBan"] = "5", ["Whitelist"] = "", ["ProcessToRunOnBan"] = "" });
        var last = IpbanConfig.Load(b, o);
        Assert.False(last.IsOverridden("FailedLoginAttemptsBeforeBan"));
        Assert.False(last.IsOverridden("ProcessToRunOnBan"));
        Assert.DoesNotContain("<add", File.ReadAllText(o));
    }

    [Theory]
    [InlineData("203.0.113.9-203.0.113.4", true)]
    [InlineData("203.0.113.9-2001:db8::1", true)]
    [InlineData("203.0.113.4-203.0.113.9", false)]
    [InlineData("203.0.113.4", false)]
    [InlineData("mein-server.example", false)]
    public void Reversed_ranges_are_told_apart_from_names(string entry, bool bad) => Assert.Equal(bad, Commands.IsBadRange(entry));

    [Theory]
    [InlineData("\"Warm\"", ThemeMode.Warm)]
    [InlineData("1", ThemeMode.Light)]
    [InlineData("2", ThemeMode.Dark)]
    [InlineData("99", ThemeMode.System)]
    public void Stored_themes_keep_their_meaning(string stored, ThemeMode expected)
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            File.WriteAllText(Path.Combine(dir, "settings.json"), $$"""{"Theme":{{stored}}}""");
            var store = new SettingsStore(dir);
            var settings = store.Load();
            Assert.Equal(expected, settings.Theme);
            store.TrySave(settings);
            Assert.Equal(expected, store.Load().Theme);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Warm_theme_stays_readable_for_older_versions()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var store = new SettingsStore(dir);
            Assert.True(store.TrySave(new AppSettings { Theme = ThemeMode.Warm, IpbanFolder = @"D:\IPBan" }));
            using var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "settings.json")));
            Assert.Equal("Light", json.RootElement.GetProperty("Theme").GetString());

            var loaded = store.Load();
            Assert.Equal(ThemeMode.Warm, loaded.Theme);
            loaded.Theme = ThemeMode.Light;
            store.TrySave(loaded);
            Assert.Equal(ThemeMode.Light, store.Load().Theme);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Config_save_leaves_a_broken_override_file_alone()
    {
        var b = Path.Combine(_dir, "ipban.config");
        var o = Path.Combine(_dir, "ipban.override.config");
        File.WriteAllText(b, BaseXml);
        File.WriteAllText(o, OverrideXml);
        var c = IpbanConfig.Load(b, o);
        File.WriteAllText(o, "<configuration><appSettings>");
        File.WriteAllText(o + ".bak", OverrideXml);

        Assert.Throws<System.Xml.XmlException>(() => c.Save(new Dictionary<string, string> { ["FailedLoginAttemptsBeforeBan"] = "9" }));

        Assert.Equal("<configuration><appSettings>", File.ReadAllText(o));
        Assert.Equal(OverrideXml, File.ReadAllText(o + ".bak"));
    }

    [Fact]
    public void Settings_come_from_the_backup_when_the_file_is_broken()
    {
        var store = new SettingsStore(_dir);
        Assert.True(store.TrySave(new AppSettings { StatsDays = 30, KnownPublicIp = "203.0.113.7" }));
        Assert.True(store.TrySave(new AppSettings { StatsDays = 7, KnownPublicIp = "203.0.113.7" }));
        Assert.Equal(7, store.Load().StatsDays);

        File.WriteAllText(Path.Combine(_dir, "settings.json"), "{ \"StatsDays\": ");

        Assert.Equal(30, store.Load().StatsDays);
        Assert.Equal("203.0.113.7", store.Load().KnownPublicIp);
    }

    [Fact]
    public void Config_save_creates_missing_override_file()
    {
        var b = Path.Combine(_dir, "ipban.config");
        var o = Path.Combine(_dir, "ipban.override.config");
        File.WriteAllText(b, BaseXml);
        IpbanConfig.Load(b, o).Save(new Dictionary<string, string> { ["FailedLoginAttemptsBeforeBan"] = "9" });
        Assert.Equal("9", IpbanConfig.Load(b, o).Get("FailedLoginAttemptsBeforeBan"));
    }

    [Fact]
    public void Log_lines_are_recognised()
    {
        var f = LogParser.Parse("2026-12-18 10:00:01.1234|WARN|IPBan|Login failure: 45.1.2.3, administrator, RDP, 3, , reason: x");
        Assert.NotNull(f);
        Assert.Equal(LogKind.Failure, f.Kind);
        Assert.Equal(("45.1.2.3", "administrator", "RDP", 3), (f.Ip, f.User, f.Source, f.Count));
        Assert.Equal(new DateTime(2026, 12, 18, 10, 0, 1, 123).AddTicks(4000), f.Time);

        var b = LogParser.Parse("2026-12-18 10:00:02.0000|WARN|IPBan|Banning ip address: 45.1.2.3, user name: administrator, config blacklisted: False, count: 5, extra info: , duration: 1.00:00:00");
        Assert.Equal(LogKind.Ban, b!.Kind);
        Assert.Equal("45.1.2.3", b.Ip);

        var u = LogParser.Parse("2026-12-18 10:00:03.0000|WARN|IPBan|Un-banning ip address 45.1.2.3, ban expired")!;
        Assert.Equal((LogKind.Unban, "45.1.2.3", false), (u.Kind, u.Ip, u.Forgotten));
        var g = LogParser.Parse("2026-12-18 10:00:04.0000|INFO|IPBan|Forgetting failed login ip address 45.1.2.4, time expired")!;
        Assert.Equal((LogKind.Unban, "45.1.2.4", true), (g.Kind, g.Ip, g.Forgotten));
        Assert.Equal(LogKind.Error, LogParser.Parse("2026-12-18 10:00:03.0000|ERROR|IPBan|kaputt")!.Kind);
        Assert.Null(LogParser.Parse("   at Irgendwas.Stack()"));

        var log = Path.Combine(_dir, "logfile.txt");
        File.WriteAllLines(log,
        [
            "2026-12-18 09:00:00.0000|WARN|IPBan|IPBan service started and initialized",
            "2026-12-18 09:00:01.0000|INFO|IPBan|Remote ip address: 203.0.113.50",
            "2026-12-18 10:00:00.0000|ERROR|IPBan|System.Exception: kaputt",
            "   at Irgendwas.Stack()",
        ]);
        var lines = LogParser.ReadFile(log);
        Assert.Equal(3, lines.Count);
        Assert.Contains("Stack", lines[^1].Text);
        var stats = LogParser.Stats(_dir, new DateTime(2026, 12, 1));
        Assert.Equal("203.0.113.50", stats.PublicIp);
        Assert.Equal(new DateTime(2026, 12, 18, 9, 0, 0), stats.ServiceStarted);
        Assert.Single(stats.Events);
    }

    /// <summary>Läuft der Dienst länger als der Zeitraum, stehen Start und eigene IP nur in einem älteren Archiv.</summary>
    [Fact]
    public void Log_window_moves_on_instead_of_being_rebuilt()
    {
        var all = Enumerable.Range(0, 20).Select(i => LogParser.Parse($"2026-12-18 10:00:{i:00}.0000|INFO|IPBan|Zeile {i}")!).ToList();
        Assert.Equal(0, LogParser.Scrolled(all[..10], all[..10]));
        Assert.Equal(0, LogParser.Scrolled(all[..10], all[..12]));
        // Fenster voll: vorn fällt weg, was hinten dazukommt
        Assert.Equal(1, LogParser.Scrolled(all[..10], all[1..11]));
        Assert.Equal(9, LogParser.Scrolled(all[..10], all[9..19]));
        Assert.Equal(-1, LogParser.Scrolled(all[..10], all[10..20]));
        Assert.Equal(-1, LogParser.Scrolled([], all));
        Assert.Equal(-1, LogParser.Scrolled(all, []));
    }

    [Fact]
    public void Log_masks_are_checked_against_the_folder_before_the_wildcard()
    {
        var logs = Directory.CreateDirectory(Path.Combine(_dir, "Logs")).FullName;
        Assert.True(IpbanConfig.LogFolderExists(logs + "/app*.log"));
        Assert.True(IpbanConfig.LogFolderExists(logs + "\\*.log"));
        Assert.True(IpbanConfig.LogFolderExists(logs + "/**/*.log"));
        Assert.True(IpbanConfig.LogFolderExists(logs + "/server.log"));
        Assert.False(IpbanConfig.LogFolderExists(_dir + "/fehlt/app*.log"));
        Assert.False(IpbanConfig.LogFolderExists("/var/log/auth*.log"));
    }

    [Fact]
    public void User_names_with_commas_do_not_hide_an_attack()
    {
        var f = LogParser.Parse("2026-12-18 10:00:01.1234|WARN|IPBan|Login failure: 45.1.2.3, a,b, RDP, 3, , reason: x")!;
        Assert.Equal((LogKind.Failure, "a,b", "RDP", 3), (f.Kind, f.User, f.Source, f.Count));
        var b = LogParser.Parse("2026-12-18 10:00:02.0000|WARN|IPBan|Banning ip address: 45.1.2.3, user name: a, b, config blacklisted: False, count: 5, extra info: , duration: 1.00:00:00")!;
        Assert.Equal((LogKind.Ban, "a, b"), (b.Kind, b.User));
        var s = LogParser.Parse("2026-12-18 10:00:03.0000|WARN|IPBan|Login succeeded, address: 45.1.2.3, user name: a, b, source: RDP")!;
        Assert.Equal((LogKind.Success, "a, b", "RDP"), (s.Kind, s.User, s.Source));
    }

    [Fact]
    public void Own_ip_comes_from_an_older_archive_and_events_only_from_the_period()
    {
        var old = Path.Combine(_dir, "logfile1.txt");
        File.WriteAllLines(old,
        [
            "2026-11-01 08:00:00.0000|WARN|IPBan|IPBan service started and initialized",
            "2026-11-01 08:00:01.0000|INFO|IPBan|Local ip address: 192.168.50.10",
            "2026-11-01 08:00:02.0000|INFO|IPBan|Remote ip address: 203.0.113.50",
            "2026-11-01 09:00:00.0000|WARN|IPBan|Login failure: 45.1.2.9, admin, RDP, 1, , reason: x",
        ]);
        File.SetLastWriteTime(old, new DateTime(2026, 11, 1, 9, 0, 0));
        var log = Path.Combine(_dir, "logfile.txt");
        File.WriteAllLines(log, ["2026-12-18 10:00:00.0000|WARN|IPBan|Login failure: 45.1.2.3, admin, RDP, 1, , reason: x"]);
        File.SetLastWriteTime(log, new DateTime(2026, 12, 18, 10, 0, 0));

        var stats = LogParser.Stats(_dir, new DateTime(2026, 12, 1));
        Assert.Equal(("203.0.113.50", "192.168.50.10"), (stats.PublicIp, stats.LocalIp));
        Assert.Equal(new DateTime(2026, 11, 1, 8, 0, 0), stats.ServiceStarted);
        Assert.Equal("45.1.2.3", Assert.Single(stats.Events).Ip);

        // die laufende Datei wächst: das nächste Einlesen sieht die neue Zeile (Archive kommen aus dem Zwischenspeicher)
        File.AppendAllLines(log, ["2026-12-18 10:05:00.0000|WARN|IPBan|Banning ip address: 45.1.2.3, user name: admin, config blacklisted: False, count: 5, extra info: , duration: 1.00:00:00"]);
        File.SetLastWriteTime(log, new DateTime(2026, 12, 18, 10, 5, 0));
        stats = LogParser.Stats(_dir, new DateTime(2026, 12, 1));
        Assert.Equal([LogKind.Failure, LogKind.Ban], stats.Events.Select(e => e.Kind));

        // ein längerer Zeitraum nimmt die Ereignisse des Archivs dazu, auch wenn es vorher ohne sie gelesen wurde
        stats = LogParser.Stats(_dir, new DateTime(2026, 10, 1));
        Assert.Equal(["45.1.2.9", "45.1.2.3", "45.1.2.3"], stats.Events.Select(e => e.Ip));
    }

    [Theory]
    [InlineData(@"C:\Repo\app\src\GuiForIPBan.App\bin\Debug\net10.0-windows\GuiForIPBan.exe", true)]
    [InlineData(@"C:\Repo\app\src\GuiForIPBan.App\bin\Release\net10.0-windows\win-x64\GuiForIPBan.exe", true)]
    [InlineData(@"C:\Program Files\GUI for IPBan\GuiForIPBan.exe", false)]
    public void Dev_build_is_recognised(string exe, bool dev) => Assert.Equal(dev, AppUpdate.IsDevBuild(exe));

    [Fact]
    public void Database_is_read_with_states_and_times()
    {
        var db = Path.Combine(_dir, "ipban.sqlite");
        using (var conn = new SqliteConnection("Data Source=" + db))
        {
            conn.Open();
            using var cmd = conn.CreateCommand();
            // Aufbau wie IPBanDB.cs
            cmd.CommandText = """
                CREATE TABLE IPAddresses (IPAddress VARBINARY(16) NOT NULL, IPAddressText VARCHAR(64) NOT NULL, LastFailedLogin BIGINT NOT NULL, FailedLoginCount BIGINT NOT NULL, BanDate BIGINT NULL, State INT NOT NULL DEFAULT 0, BanEndDate BIGINT NULL, UserName Text NOT NULL DEFAULT '', PRIMARY KEY (IPAddress));
                INSERT INTO IPAddresses VALUES (x'01020304', '1.2.3.4', 1766050000000, 5, 1766050000000, 0, 1766136400000, 'admin');
                INSERT INTO IPAddresses VALUES (x'05060708', '5.6.7.8', 1766050000000, 2, NULL, 3, NULL, '');
                """;
            cmd.ExecuteNonQuery();
        }
        SqliteConnection.ClearAllPools();
        var rows = BanDb.Read(db);
        // nach dem Lesen bleibt die Datei nicht offen: umbenennen muss gehen
        File.Move(db, db + "2");
        File.Move(db + "2", db);
        Assert.Equal(2, rows.Count);
        var banned = rows.Single(r => r.Ip == "1.2.3.4");
        Assert.True(banned.IsBanned);
        Assert.Equal("admin", banned.UserName);
        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(1766136400000).LocalDateTime, banned.BanEnd);
        var watched = rows.Single(r => r.Ip == "5.6.7.8");
        Assert.Equal(IpState.Watched, watched.State);
        Assert.Null(watched.BanStart);
        Assert.Empty(BanDb.Read(Path.Combine(_dir, "fehlt.sqlite")));
    }

    [Fact]
    public void Real_install_config_loads_when_present()
    {
        var install = Install.Find();
        if (!install.Exists) return;
        var c = IpbanConfig.Load(install.ConfigFile, install.OverrideFile);
        Assert.True(c.GetInt("FailedLoginAttemptsBeforeBan", 0) > 0);
        Assert.NotNull(Duration.ParseList(c.Get("BanTime")));
        Assert.Contains(c.Rules, r => r.Source == "RDP");
    }

    [Fact]
    public void AuditQueryNeverThrows()
    {
        // ohne Adminrechte null, sonst true/false (Rückgabe ist BOOLEAN, nicht BOOL)
        var result = AuditPolicy.LogonFailureAudited();
        Assert.Contains(result, new bool?[] { null, true, false });
    }
}
