using System.Windows;
using System.Windows.Media;

namespace GuiForIPBan.App.Services;

public static class ScreenArea
{
    /// <summary>
    /// Arbeitsbereich des Hauptbildschirms in den Einheiten des Fensters. SystemParameters.WorkArea rechnet mit der
    /// Skalierung beim Programmstart und liegt falsch, wenn sie sich danach ändert (RDP, anderer Bildschirm).
    /// </summary>
    public static Rect WorkArea(Visual window)
    {
        if (System.Windows.Forms.Screen.PrimaryScreen is not { } screen) return SystemParameters.WorkArea;
        var px = screen.WorkingArea;
        var dpi = VisualTreeHelper.GetDpi(window);
        return new Rect(px.Left / dpi.DpiScaleX, px.Top / dpi.DpiScaleY, px.Width / dpi.DpiScaleX, px.Height / dpi.DpiScaleY);
    }
}
