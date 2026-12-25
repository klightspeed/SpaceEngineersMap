using SixLabors.Fonts;
using System.Drawing;

namespace SpaceEngineersMap;

public record struct StringAttach(PointF AttachPoint, SizeF AlignPoint)
{
    public readonly HorizontalAlignment SixLaborsHorizontalAlignment
        => AlignPoint switch
        {
            { Width: <= 0.25f } => HorizontalAlignment.Left,
            { Width: >= 0.75f } => HorizontalAlignment.Right,
            _ => HorizontalAlignment.Center
        };

    public readonly TextAlignment SixLaborsTextAlignment
        => AlignPoint switch
        {
            { Width: <= 0.25f } => TextAlignment.Start,
            { Width: >= 0.75f } => TextAlignment.End,
            _ => TextAlignment.Center
        };

    public readonly VerticalAlignment SixLaborsVerticalAlignment
        => AlignPoint switch
        {
            { Height: <= 0.25f } => VerticalAlignment.Top,
            { Height: >= 0.75f } => VerticalAlignment.Bottom,
            _ => VerticalAlignment.Center
        };

    public readonly ExCSS.HorizontalAlignment CSSHorizontalAlignment
        => AlignPoint switch
        {
            { Width: <= 0.25f } => ExCSS.HorizontalAlignment.Left,
            { Width: >= 0.75f } => ExCSS.HorizontalAlignment.Right,
            _ => ExCSS.HorizontalAlignment.Center
        };

    public readonly ExCSS.VerticalAlignment CSSVerticalAlignment
        => AlignPoint switch
        {
            { Height: <= 0.25f } => ExCSS.VerticalAlignment.Top,
            { Height: >= 0.75f } => ExCSS.VerticalAlignment.Bottom,
            _ => ExCSS.VerticalAlignment.Middle
        };

    public readonly Svg.SvgTextAnchor SvgTextAnchor
        => AlignPoint switch
        {
            { Width: <= 0.25f } => Svg.SvgTextAnchor.Start,
            { Width: >= 0.75f } => Svg.SvgTextAnchor.End,
            _ => Svg.SvgTextAnchor.Middle
        };

    public readonly Svg.SvgDominantBaseline SvgDominantBaseline
        => AlignPoint switch
        {
            { Height: <= 0.25f } => Svg.SvgDominantBaseline.TextBeforeEdge,
            { Height: >= 0.75f } => Svg.SvgDominantBaseline.TextAfterEdge,
            _ => Svg.SvgDominantBaseline.Middle
        };
}

