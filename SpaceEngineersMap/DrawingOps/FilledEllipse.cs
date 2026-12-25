using System.Drawing;
using Svg;
using Svg.Pathing;

namespace SpaceEngineersMap.DrawingOps;

public record class FilledEllipse(Color Fill, float CX, float CY, float RX, float RY) : IDrawingOp, IFilledDrawingOp
{
    public SvgElement ToSvg()
        => new SvgEllipse
        {
            CenterX = CX,
            CenterY = CY,
            RadiusX = RX,
            RadiusY = RY,
            Fill = new SvgColourServer(Fill),
            Stroke = SvgPaintServer.None,
        };

    public SvgPath ToSvgPath() => new()
    {
        Fill = new SvgColourServer(Fill),
        Stroke = SvgPaintServer.None,
        PathData =
        [
            new SvgMoveToSegment(false, new PointF(CX - RX, CY)),
            new SvgArcSegment(RX, RY, 0, SvgArcSize.Large, SvgArcSweep.Positive, false, new(CX + RX, CY)),
            new SvgArcSegment(RX, RY, 0, SvgArcSize.Large, SvgArcSweep.Positive, false, new(CX - RX, CY)),
        ]
    };

    public bool IsCompatibleWith(SvgPath previous)
    {
        return previous.Fill is SvgColourServer fill
            && fill.Colour == Fill
            && previous.Stroke == SvgPaintServer.None;
    }

    public void AppendToSvgPath(SvgPath path)
    {
        path.PathData.Add(new SvgMoveToSegment(false, new PointF(CX - RX, CY)));
        path.PathData.Add(new SvgArcSegment(RX, RY, 0, SvgArcSize.Large, SvgArcSweep.Positive, false, new(CX + RX, CY)));
        path.PathData.Add(new SvgArcSegment(RX, RY, 0, SvgArcSize.Large, SvgArcSweep.Positive, false, new(CX - RX, CY)));
    }

    public IDrawingOp Translate(PointF offset)
    {
        return new FilledEllipse(Fill, CX + offset.X, CY + offset.Y, RX, RY);
    }

    public RectangleF GetBounds()
        => new(
            CX - RX,
            CY - RY,
            RX * 2,
            RY * 2
        );
}
