using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;

namespace LocalSwim.App;

/// <summary>
/// The LocalSwim mark, stretched into the edge between the two halves of the window: a pointer, half in the water.
/// What LocalSwim is doing is above the water. What it has done is below.
/// </summary>
public sealed class Waterline : Control
{
    private const double Wave = 68, Rise = 6;
    private static readonly IBrush Water = new SolidColorBrush(Color.Parse("#0B3B47"));
    private static readonly IBrush Dry = new SolidColorBrush(Color.Parse("#E5432D"));
    private static readonly Geometry Pointer = Geometry.Parse("M40 20V94L57.5 78.5 69 105 82 99.5 70.5 73.5H94Z");

    public Waterline()
    {
        Height = 52;
        ClipToBounds = true;
        AutomationProperties.SetAccessibilityView(this, AccessibilityView.Raw); // Decoration, so screen readers skip it.
    }

    public override void Render(DrawingContext context)
    {
        var level = Bounds.Height * 0.55;
        var water = new StreamGeometry();
        using (var line = water.Open())
        {
            line.BeginFigure(new(-Wave / 2, level), true);
            var up = true;
            for (var x = -Wave / 2; x < Bounds.Width + Wave; x += Wave / 2, up = !up)
                line.QuadraticBezierTo(new(x + Wave / 4, level + (up ? -Rise * 2 : Rise * 2)), new(x + Wave / 2, level));
            line.LineTo(new(Bounds.Width + Wave, Bounds.Height));
            line.LineTo(new(-Wave / 2, Bounds.Height));
            line.EndFigure(true);
        }
        // The pointer is 85 units high in the mark. It stands on the right, clear of the text.
        var place = Matrix.CreateTranslation(-40, -20) * Matrix.CreateScale(0.56, 0.56) * Matrix.CreateTranslation(Bounds.Width - 62, 2);
        using (context.PushTransform(place)) context.DrawGeometry(Dry, null, Pointer);
        context.DrawGeometry(Water, null, water);
        using (context.PushGeometryClip(water))
        using (context.PushTransform(place)) context.DrawGeometry(Brushes.White, null, Pointer);
    }
}
