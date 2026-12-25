using Svg;
using Svg.Pathing;
using System.Drawing;
using System.Linq;

namespace SpaceEngineersMap.DrawingOps;

public record class FilledPolygon(Color Fill, params PointF[] Points) : IDrawingOp, IFilledDrawingOp
{
    public SvgElement ToSvg()
        => new SvgPolygon
        {
            Fill = new SvgColourServer(Fill),
            Stroke = SvgPaintServer.None,
            Points = [.. Points.SelectMany(e => new[] { new SvgUnit(SvgUnitType.Pixel, e.X), new SvgUnit(SvgUnitType.Pixel, e.Y) })],
        };

    public SvgPath ToSvgPath() => new()
    {
        Fill = new SvgColourServer(Fill),
        Stroke = SvgPaintServer.None,
        PathData =
        [
            new SvgMoveToSegment(false, Points[0]),
            .. Points.Skip(1).Select(e => new SvgLineSegment(false, e)),
            new SvgClosePathSegment(false)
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
        path.PathData.Add(new SvgMoveToSegment(false, Points[0]));

        foreach (var point in Points.Skip(1))
        {
            path.PathData.Add(new SvgLineSegment(false, point));
        }

        path.PathData.Add(new SvgClosePathSegment(false));
    }

    public IDrawingOp Translate(PointF offset)
    {
        return new FilledPolygon(Fill, [.. Points.Select(e => new PointF(e.X + offset.X, e.Y + offset.Y))]);
    }

    public RectangleF GetBounds()
        => new(
            Points.Min(e => e.X),
            Points.Min(e => e.Y),
            Points.Max(e => e.X) - Points.Min(e => e.X),
            Points.Max(e => e.Y) - Points.Min(e => e.Y)
        );
}
