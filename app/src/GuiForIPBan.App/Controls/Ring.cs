using System.Windows;
using System.Windows.Media;

namespace GuiForIPBan.App.Controls;

/// <summary>
/// Ring mit bis zu drei Anteilen (im Uhrzeigersinn ab 12 Uhr), Rest als Spur. Erkennungszeichen der Übersicht:
/// wie die Fehlversuche ausgingen (zur Sperre geführt, noch beobachtet, vergessen).
/// </summary>
public sealed class Ring : FrameworkElement
{
    private static FrameworkPropertyMetadata Meta(object value) => new(value, FrameworkPropertyMetadataOptions.AffectsRender);

    public static readonly DependencyProperty FirstProperty = DependencyProperty.Register(nameof(First), typeof(double), typeof(Ring), Meta(0d));
    public static readonly DependencyProperty SecondProperty = DependencyProperty.Register(nameof(Second), typeof(double), typeof(Ring), Meta(0d));
    public static readonly DependencyProperty ThirdProperty = DependencyProperty.Register(nameof(Third), typeof(double), typeof(Ring), Meta(0d));
    public static readonly DependencyProperty FirstBrushProperty = DependencyProperty.Register(nameof(FirstBrush), typeof(Brush), typeof(Ring), Meta(Brushes.Coral));
    public static readonly DependencyProperty SecondBrushProperty = DependencyProperty.Register(nameof(SecondBrush), typeof(Brush), typeof(Ring), Meta(Brushes.SlateBlue));
    public static readonly DependencyProperty TrackBrushProperty = DependencyProperty.Register(nameof(TrackBrush), typeof(Brush), typeof(Ring), Meta(Brushes.DimGray));
    public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(nameof(Thickness), typeof(double), typeof(Ring), Meta(14d));

    /// <summary>Erster Anteil (Akzent).</summary>
    public double First { get => (double)GetValue(FirstProperty); set => SetValue(FirstProperty, value); }

    /// <summary>Zweiter Anteil.</summary>
    public double Second { get => (double)GetValue(SecondProperty); set => SetValue(SecondProperty, value); }

    /// <summary>Dritter Anteil, in der Farbe der Spur (zählt nur für die Aufteilung).</summary>
    public double Third { get => (double)GetValue(ThirdProperty); set => SetValue(ThirdProperty, value); }

    public Brush FirstBrush { get => (Brush)GetValue(FirstBrushProperty); set => SetValue(FirstBrushProperty, value); }
    public Brush SecondBrush { get => (Brush)GetValue(SecondBrushProperty); set => SetValue(SecondBrushProperty, value); }
    public Brush TrackBrush { get => (Brush)GetValue(TrackBrushProperty); set => SetValue(TrackBrushProperty, value); }
    public double Thickness { get => (double)GetValue(ThicknessProperty); set => SetValue(ThicknessProperty, value); }

    protected override void OnRender(DrawingContext dc)
    {
        var size = Math.Min(ActualWidth, ActualHeight);
        if (size <= Thickness * 2) return;
        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        var radius = (size - Thickness) / 2;
        dc.DrawEllipse(null, new Pen(TrackBrush, Thickness), center, radius, radius);

        var total = First + Second + Third;
        if (total <= 0) return;
        // kleine Lücke zwischen den Stücken, damit sie sich ohne Farbverlauf voneinander abheben
        var gap = First > 0 && Second > 0 ? 2.0 : 0;
        var start = 0d;
        foreach (var (value, brush) in new[] { (First, FirstBrush), (Second, SecondBrush) })
        {
            var sweep = value / total * 360;
            if (sweep > 0) Arc(dc, center, radius, start + gap / 2, Math.Max(0.5, sweep - gap), brush);
            start += sweep;
        }
    }

    private void Arc(DrawingContext dc, Point c, double r, double startDeg, double sweepDeg, Brush brush)
    {
        var pen = new Pen(brush, Thickness) { StartLineCap = PenLineCap.Flat, EndLineCap = PenLineCap.Flat };
        if (sweepDeg >= 359.9)
        {
            dc.DrawEllipse(null, pen, c, r, r);
            return;
        }
        Point At(double deg)
        {
            var rad = (deg - 90) * Math.PI / 180;
            return new Point(c.X + r * Math.Cos(rad), c.Y + r * Math.Sin(rad));
        }
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(At(startDeg), false, false);
            ctx.ArcTo(At(startDeg + sweepDeg), new Size(r, r), 0, sweepDeg > 180, SweepDirection.Clockwise, true, false);
        }
        geo.Freeze();
        dc.DrawGeometry(null, pen, geo);
    }
}
