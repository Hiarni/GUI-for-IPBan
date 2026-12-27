using System.Text.RegularExpressions;

namespace GuiForIPBan.Core.Tests;

/// <summary>Fehler in XAML, die weder der Compiler noch eine Bindungswarnung meldet.</summary>
public class XamlTests
{
    private static List<(string File, string Text)> Files()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "src", "GuiForIPBan.App", "Pages"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Directory.GetFiles(Path.Combine(dir.FullName, "src", "GuiForIPBan.App", "Pages"), "*.xaml").Select(f => (Path.GetFileName(f), File.ReadAllText(f))).ToList();
    }

    [Fact]
    public void Password_boxes_bind_both_ways()
    {
        // ui:PasswordBox bindet von sich aus nur zum Feld hin: Getipptes ginge verloren
        var bindings = Files().SelectMany(f => Regex.Matches(f.Text, @"\bPassword=""\{Binding[^""]*""").Select(m => m.Value)).ToList();
        Assert.NotEmpty(bindings);
        Assert.All(bindings, b => Assert.Contains("Mode=TwoWay", b));
    }

    [Fact]
    public void Key_names_in_menus_are_translated()
    {
        var keys = Files().SelectMany(f => Regex.Matches(f.Text, @"InputGestureText=""[^""]*""").Select(m => m.Value)).ToList();
        Assert.NotEmpty(keys);
        Assert.All(keys, k => Assert.Contains("{l:T ", k));
    }
}
