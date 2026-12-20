using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GuiForIPBan.Core;

namespace GuiForIPBan.Core.Tests;

public class UpdateTests
{
    private const string Sha = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
    private static readonly ECDsa Key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private static readonly string Pub = Convert.ToBase64String(Key.ExportSubjectPublicKeyInfo());

    private static string Sign(ECDsa key, string name, string sha) =>
        Convert.ToBase64String(key.SignData(Encoding.UTF8.GetBytes($"{name}\n{sha}"), HashAlgorithmName.SHA256));

    /// <summary>Antwort wie /releases/latest: ein ZIP mit Prüfsumme von GitHub, Notizen mit Signaturblock.</summary>
    private static string Release(string asset, string digest, string? signatureLine) => JsonSerializer.Serialize(new
    {
        tag_name = "v1.1.0",
        draft = false,
        prerelease = false,
        body = "Neu: Signatur\n\n" + (signatureLine is null ? "" : $"<!-- gimbo-signature\n{signatureLine}\n-->\n"),
        assets = new[] { new { name = asset, browser_download_url = $"https://github.com/Hiarni/GUI-for-IPBan/releases/download/v1.1.0/{asset}", digest = "sha256:" + digest } },
    });

    [Fact]
    public void Signed_release_is_accepted()
    {
        const string zip = "GUI-for-IPBan-v1.1.0.zip";
        var r = AppUpdate.Parse(Release(zip, Sha, $"{zip} {Sign(Key, zip, Sha)}"), Pub);
        Assert.NotNull(r);
        Assert.True(r.Signed);
        Assert.Equal(Sha, r.Sha256);
    }

    [Fact]
    public void Missing_wrong_foreign_or_old_signature_is_refused()
    {
        const string zip = "GUI-for-IPBan-v1.1.0.zip", old = "GUI-for-IPBan-v1.0.0.zip";
        using var foreign = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var other = new string('f', 64);
        // keine Signatur
        Assert.False(AppUpdate.Parse(Release(zip, Sha, null), Pub)!.Signed);
        // Datei auf GitHub ausgetauscht: Prüfsumme passt nicht mehr zur Signatur
        Assert.False(AppUpdate.Parse(Release(zip, other, $"{zip} {Sign(Key, zip, Sha)}"), Pub)!.Signed);
        // mit einem fremden Schlüssel signiert
        Assert.False(AppUpdate.Parse(Release(zip, Sha, $"{zip} {Sign(foreign, zip, Sha)}"), Pub)!.Signed);
        // altes, echt signiertes Paket unter einem neuen Tag
        Assert.False(AppUpdate.Parse(Release(old, Sha, $"{old} {Sign(Key, old, Sha)}"), Pub)!.Signed);
        // kaputter Signaturtext
        Assert.False(AppUpdate.Parse(Release(zip, Sha, $"{zip} ###"), Pub)!.Signed);
    }

    [Fact]
    public async Task Unsigned_update_is_not_downloaded()
    {
        // die Adresse gibt es nicht: würde geladen, käme ein anderer Fehler als der zur Signatur
        var release = new AppRelease(new Version(1, 1, 0), new Uri("https://invalid.invalid/x.zip"), Sha, Signed: false);
        using var http = new HttpClient();
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => AppUpdate.PrepareAsync(http, release, Path.Combine(Path.GetTempPath(), "x.exe")));
        Assert.Contains("signatur", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(File.Exists(Path.Combine(Path.GetTempPath(), "x.exe.new")));
    }

    [Fact]
    public void Built_in_key_is_a_valid_P256_key()
    {
        using var key = ECDsa.Create();
        key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(AppUpdate.ReleasePublicKey), out _);
        Assert.Equal(256, key.KeySize);
    }

    [Fact]
    public void Swap_tauscht_EXE_und_DLLs_und_raeumt_auf()
    {
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "gfi-swap-" + Guid.NewGuid().ToString("N")[..8])).FullName;
        try
        {
            var exe = Path.Combine(dir, AppUpdate.ExeName);
            File.WriteAllText(exe, "alt");
            File.WriteAllText(Path.Combine(dir, "wpfgfx_cor3.dll"), "alt");
            File.WriteAllText(exe + ".new", "neu");
            File.WriteAllText(Path.Combine(dir, "wpfgfx_cor3.dll.new"), "neu");
            File.WriteAllText(Path.Combine(dir, "e_sqlite3.dll.new"), "neu");
            AppUpdate.Swap([exe + ".new", Path.Combine(dir, "wpfgfx_cor3.dll.new"), Path.Combine(dir, "e_sqlite3.dll.new")]);
            Assert.Equal("neu", File.ReadAllText(exe));
            Assert.Equal("neu", File.ReadAllText(Path.Combine(dir, "wpfgfx_cor3.dll")));
            Assert.Equal("neu", File.ReadAllText(Path.Combine(dir, "e_sqlite3.dll")));
            Assert.True(File.Exists(exe + ".old"));
            AppUpdate.CleanupOld(exe);
            Assert.Empty(Directory.GetFiles(dir, "*.old"));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Swap_nimmt_bei_Fehler_alles_zurueck()
    {
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "gfi-swap-" + Guid.NewGuid().ToString("N")[..8])).FullName;
        try
        {
            var exe = Path.Combine(dir, AppUpdate.ExeName);
            File.WriteAllText(exe, "alt");
            File.WriteAllText(exe + ".new", "neu");
            // die zweite neue Datei fehlt: der Tausch scheitert, die EXE muss wieder die alte sein
            Assert.ThrowsAny<IOException>(() => AppUpdate.Swap([exe + ".new", Path.Combine(dir, "fehlt.dll.new")]));
            Assert.Equal("alt", File.ReadAllText(exe));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Theory]
    [InlineData("wpfgfx_cor3.dll", true)]
    [InlineData("e_sqlite3.dll", true)]
    [InlineData("LICENSE.txt", false)]
    [InlineData(".update.dll", false)]
    [InlineData("a/b.dll", false)]
    public void Nur_einfache_DLL_Namen(string name, bool ok) => Assert.Equal(ok, AppUpdate.IsProgramDll(name));

    /// <summary>Wie ein echtes Release: Setup und portable ZIP, beide im Signaturblock.</summary>
    private static string ReleaseBoth(string sha2, bool signSetup) => JsonSerializer.Serialize(new
    {
        tag_name = "v1.1.1",
        draft = false,
        prerelease = false,
        body = "* Neu\n\n<!-- gimbo-signature\n" +
               (signSetup ? $"GUI-for-IPBan-Setup-v1.1.1.exe {Sign(Key, "GUI-for-IPBan-Setup-v1.1.1.exe", sha2)}\n" : "") +
               $"GUI-for-IPBan-v1.1.1.zip {Sign(Key, "GUI-for-IPBan-v1.1.1.zip", Sha)}\n-->\n",
        assets = new[]
        {
            new { name = "GUI-for-IPBan-Setup-v1.1.1.exe", browser_download_url = "https://github.com/Hiarni/GUI-for-IPBan/releases/download/v1.1.1/GUI-for-IPBan-Setup-v1.1.1.exe", digest = "sha256:" + sha2 },
            new { name = "GUI-for-IPBan-v1.1.1.zip", browser_download_url = "https://github.com/Hiarni/GUI-for-IPBan/releases/download/v1.1.1/GUI-for-IPBan-v1.1.1.zip", digest = "sha256:" + Sha },
        },
    });

    [Fact]
    public void Setup_und_ZIP_werden_getrennt_erkannt()
    {
        var sha2 = new string('a', 64);
        var r = AppUpdate.Parse(ReleaseBoth(sha2, signSetup: true), Pub)!;
        Assert.Equal("1.1.1", r.VersionText);
        Assert.EndsWith("GUI-for-IPBan-v1.1.1.zip", r.ZipUrl!.ToString());
        Assert.EndsWith("GUI-for-IPBan-Setup-v1.1.1.exe", r.SetupUrl!.ToString());
        Assert.Equal(sha2, r.SetupSha256);
        Assert.True(r.SignedFor(installed: true));
        Assert.True(r.SignedFor(installed: false));
    }

    [Fact]
    public void Unsigniertes_Setup_gilt_nicht_fuer_die_installierte_Fassung()
    {
        var r = AppUpdate.Parse(ReleaseBoth(new string('b', 64), signSetup: false), Pub)!;
        Assert.False(r.SignedFor(installed: true));
        Assert.True(r.SignedFor(installed: false));
    }

    [Fact]
    public async Task Setup_ohne_Signatur_wird_nicht_geladen()
    {
        using var http = new HttpClient();
        var release = new AppRelease(new Version(1, 1, 1), null, SetupUrl: new Uri("https://invalid.invalid/s.exe"), SetupSha256: Sha, SetupSigned: false);
        await Assert.ThrowsAsync<InvalidOperationException>(() => AppUpdate.PrepareSetupAsync(http, release, Path.Combine(Path.GetTempPath(), "x.exe")));
    }

    [Fact]
    public void Installiert_heisst_Deinstaller_daneben()
    {
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "gfi-inst-" + Guid.NewGuid().ToString("N")[..8])).FullName;
        try
        {
            var exe = Path.Combine(dir, AppUpdate.ExeName);
            Assert.False(AppUpdate.IsInstalled(exe));
            File.WriteAllText(Path.Combine(dir, "unins000.exe"), "");
            Assert.True(AppUpdate.IsInstalled(exe));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }
}
