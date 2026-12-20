using System.Security.AccessControl;
using GuiForIPBan.Core;

namespace GuiForIPBan.Core.Tests;

/// <summary>Entscheidet, ob der Autostart mit höchsten Rechten erlaubt ist (übernommen aus Gimbo Wall).</summary>
public class SecureLocationTests
{
    // Like %ProgramFiles%: administrators, SYSTEM and TrustedInstaller change it, users only read and run.
    private const string ProgramFiles =
        "O:BAG:BAD:(A;;FA;;;BA)(A;OICIIO;GA;;;BA)(A;;FA;;;SY)(A;OICIIO;GA;;;SY)(A;OICIIO;GA;;;CO)" +
        "(A;;0x1200a9;;;BU)(A;OICIIO;GXGR;;;BU)(A;;FA;;;S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464)";

    private static bool IsProtected(string sddl)
    {
        var sec = new DirectorySecurity();
        sec.SetSecurityDescriptorSddlForm(sddl);
        return SecureLocation.IsProtectedFromNonAdmins(sec);
    }

    [Fact]
    public void AFolderOnlyAdministratorsCanChangeIsSafe()
    {
        Assert.True(IsProtected(ProgramFiles));
    }

    // The SDDL above is hand-written; only the real folder proves the TrustedInstaller SID (Gimbo Wall 1.1.0 had a wrong one
    // and removed the autostart task of every installed copy).
    [Fact]
    public void TheRealProgramFilesFolderIsSafe()
    {
        var programFiles = new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));
        Assert.True(SecureLocation.IsProtectedFromNonAdmins(programFiles.GetAccessControl()));
    }

    [Fact]
    public void AFolderOfTheUserLikeDownloadsIsUnsafe()
    {
        Assert.False(IsProtected(ProgramFiles + "(A;OICI;FA;;;S-1-5-21-1000000000-2000000000-3000000000-1001)"));
    }

    [Theory]
    [InlineData("0x1301bf")] // modify
    [InlineData("0x2")]      // write data / create files
    [InlineData("0x4")]      // append data / create folders
    [InlineData("SD")]       // delete
    [InlineData("WD")]       // change permissions
    [InlineData("WO")]       // take ownership
    public void AnyRightToReplaceForNormalUsersMakesItUnsafe(string rights)
    {
        foreach (var who in new[] { "BU", "AU", "WD", "IU" })
            Assert.False(IsProtected(ProgramFiles + $"(A;;{rights};;;{who})"));
    }

    [Fact]
    public void AnInheritOnlyWriteForUsersReachesTheFilesAndIsUnsafe()
    {
        Assert.False(IsProtected(ProgramFiles + "(A;OICIIO;GW;;;BU)"));
    }

    [Fact]
    public void ADenyEntryForUsersDoesNotCountAsWriteAccess()
    {
        Assert.True(IsProtected(ProgramFiles + "(D;;FW;;;BU)"));
    }

    [Fact]
    public void AnOwnerOtherThanAdministratorsOrSystemMakesItUnsafe()
    {
        // The owner may always rewrite the permissions, whatever they say.
        Assert.False(IsProtected("O:S-1-5-21-1000000000-2000000000-3000000000-1001" + ProgramFiles[4..]));
        Assert.True(IsProtected("O:SY" + ProgramFiles[4..]));
    }

    // Like C:\: users may create folders in it and get rights on what they create, but cannot move anything away.
    private const string DriveRoot =
        "O:SYG:SYD:(A;;LC;;;AU)(A;OICIIO;SDGXGWGR;;;AU)(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)(A;OICI;0x1200a9;;;BU)";

    private static bool IsSafeParent(string sddl)
    {
        var sec = new DirectorySecurity();
        sec.SetSecurityDescriptorSddlForm(sddl);
        return SecureLocation.IsSafeParent(sec);
    }

    [Fact]
    public void AParentWhereUsersOnlyCreateFoldersIsSafe()
    {
        Assert.True(IsSafeParent(DriveRoot));
        Assert.True(IsSafeParent(ProgramFiles));
    }

    [Theory]
    [InlineData("0x40")]     // delete child: the folder below can be renamed away
    [InlineData("SD")]       // delete: the parent itself can be renamed away
    [InlineData("WD")]
    [InlineData("WO")]
    [InlineData("GA")]
    public void AParentUsersCanMoveThingsOutOfIsUnsafe(string rights)
    {
        Assert.False(IsSafeParent(DriveRoot + $"(A;;{rights};;;AU)"));
    }

    [Fact]
    public void AParentOwnedByAUserIsUnsafe()
    {
        Assert.False(IsSafeParent("O:S-1-5-21-1000000000-2000000000-3000000000-1001" + DriveRoot[4..]));
    }

    [Fact]
    public void AWindowsProgramIsASafeLocation()
    {
        // The whole real chain: file, folder, C:\Windows and the drive root.
        Assert.True(SecureLocation.IsSecure(Path.Combine(Environment.SystemDirectory, "cmd.exe")));
    }

    [Fact]
    public void AProgramInTheUsersTempFolderIsUnsafe()
    {
        // wie eine portable Kopie in Downloads: der Benutzer kann sie austauschen
        var dir = Directory.CreateTempSubdirectory("guiforipban-");
        try
        {
            var exe = Path.Combine(dir.FullName, "GuiForIPBan.exe");
            File.WriteAllText(exe, "");
            Assert.False(SecureLocation.IsSecure(exe));
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }

    [Fact]
    public void AMissingFileIsNeverASafeLocation()
    {
        Assert.False(SecureLocation.IsSecure(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "GuiForIPBan.exe")));
    }
}
