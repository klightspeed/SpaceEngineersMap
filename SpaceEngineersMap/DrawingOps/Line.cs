using Svg;
using Svg.Pathing;
using System;
using System.Drawing;
using System.Linq;

namespace SpaceEngineersMap.DrawingOps;

public record class Line(ColourAndSize Stroke, float X1, float Y1, float X2, float Y2) : IDrawingOp, IStrokedDrawingOp
{
    public SvgElement ToSvg()
        => new SvgPath()
        {
            Stroke = new SvgColourServer(Stroke.Colour),
            StrokeWidth = Stroke.Size,
            Fill = SvgPaintServer.None,
            StrokeLineCap = SvgStrokeLineCap.Round,
            StrokeLineJoin = SvgStrokeLineJoin.Round,
            PathData =
            [
                new SvgMoveToSegment(false, new PointF(X1, Y1)),
                new SvgLineSegment(false, new PointF(X2, Y2))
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
        if (path.PathData.LastOrDefault() is not SvgPathSegment lastSeg
            || lastSeg is SvgClosePathSegment
            || lastSeg.End != new PointF(X1, Y1))
        {
            path.PathData.Add(new SvgMoveToSegment(false, new PointF(X1, Y1)));
        }

        path.PathData.Add(new SvgLineSegment(false, new PointF(X2, Y2)));
    }

    public IDrawingOp Translate(PointF offset)
        => new Line(Stroke, X1 + offset.X, Y1 + offset.Y, X2 + offset.X, Y2 + offset.Y);

    public RectangleF GetBounds()
        => new(
            Math.Min(X1, X2) - (Stroke.Size / 2),
            Math.Min(Y1, Y2) - (Stroke.Size / 2),
            Math.Abs(X2 - X1) + Stroke.Size,
            Math.Abs(Y2 - Y1) + Stroke.Size
        );
}
