using Svg;
using Svg.Pathing;
using System.Drawing;

namespace SpaceEngineersMap.DrawingOps;

public record class Ellipse(ColourAndSize Stroke, float CX, float CY, float RX, float RY) : IDrawingOp, IStrokedDrawingOp
{
    public SvgElement ToSvg()
        => new SvgEllipse
        {
            CenterX = CX,
            CenterY = CY,
            RadiusX = RX,
            RadiusY = RY,
            Stroke = new SvgColourServer(Stroke.Colour),
            StrokeWidth = Stroke.Size,
            Fill = SvgPaintServer.None,
            StrokeLineCap = SvgStrokeLineCap.Round,
            StrokeLineJoin = SvgStrokeLineJoin.Round,
        };

    public SvgPath ToSvgPath() => new()
    {
        Stroke = new SvgColourServer(Stroke.Colour),
        StrokeWidth = Stroke.Size,
        Fill = SvgPaintServer.None,
        StrokeLineCap = SvgStrokeLineCap.Round,
        StrokeLineJoin = SvgStrokeLineJoin.Round,
        PathData =
        [
            new SvgMoveToSegment(false, new PointF(CX - RX, CY)),
            new SvgArcSegment(RX, RY, 0, SvgArcSize.Large, SvgArcSweep.Positive, false, new(CX + RX, CY)),
            new SvgArcSegment(RX, RY, 0, SvgArcSize.Large, SvgArcSweep.Positive, false, new(CX - RX, CY)),
        ]
    };

    public bool IsCompatibleWith(SvgPath previous)
    {
        return previous.Stroke is SvgColourServer stroke
            && stroke.Colour == Stroke.Colour
            && previous.StrokeWidth == Stroke.Size
            && previous.Fill == SvgPaintServer.None;
    }

    public void AppendToSvgPath(SvgPath path)
    {
        path.PathData.Add(new SvgMoveToSegment(false, new PointF(CX - RX, CY)));
        path.PathData.Add(new SvgArcSegment(RX, RY, 0, SvgArcSize.Large, SvgArcSweep.Positive, false, new(CX + RX, CY)));
        path.PathData.Add(new SvgArcSegment(RX, RY, 0, SvgArcSize.Large, SvgArcSweep.Positive, false, new(CX - RX, CY)));
    }

    public IDrawingOp Translate(PointF offset)
    {
        return new Ellipse(Stroke, CX + offset.X, CY + offset.Y, RX, RY);
    }

    public RectangleF GetBounds()
        => new(
            CX - RX - Stroke.Size / 2,
            CY - RY - Stroke.Size / 2,
            RX * 2 + Stroke.Size,
            RY * 2 + Stroke.Size
        );
}
