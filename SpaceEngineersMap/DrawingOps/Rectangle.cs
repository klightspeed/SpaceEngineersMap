using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Drawing;
using Svg;
using Svg.Pathing;
using System.Drawing;

namespace SpaceEngineersMap.DrawingOps;

public record class Rectangle(ColourAndSize Stroke, float X, float Y, float Width, float Height) : IDrawingOp, IStrokedDrawingOp
{
    public SvgElement ToSvg()
        => new SvgRectangle
        {
            Stroke = new SvgColourServer(Stroke.Colour),
            StrokeWidth = Stroke.Size,
            Fill = SvgPaintServer.None,
            StrokeLineCap = SvgStrokeLineCap.Round,
            StrokeLineJoin = SvgStrokeLineJoin.Round,
            X = X,
            Y = Y,
            Width = Width,
            Height = Height,
        };

    public SvgPath ToSvgPath() => new()
    {
        Stroke = new SvgColourServer(Stroke.Colour),
        StrokeWidth = Stroke.Size,
        Fill = SvgPaintServer.None,
        StrokeLineCap = SvgStrokeLineCap.Round,
        StrokeLineJoin = SvgStrokeLineJoin.Round,
        PathData = [
            new SvgMoveToSegment(false, new PointF(X, Y)),
            new SvgLineSegment(false, new PointF(X + Width, Y)),
            new SvgLineSegment(false, new PointF(X + Width, Y + Height)),
            new SvgLineSegment(false, new PointF(X, Y + Height)),
            new SvgClosePathSegment(false)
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
        path.PathData.Add(new SvgMoveToSegment(false, new PointF(X, Y)));
        path.PathData.Add(new SvgLineSegment(false, new PointF(X + Width, Y)));
        path.PathData.Add(new SvgLineSegment(false, new PointF(X + Width, Y + Height)));
        path.PathData.Add(new SvgLineSegment(false, new PointF(X, Y + Height)));
        path.PathData.Add(new SvgClosePathSegment(false));
    }

    public IDrawingOp Translate(PointF offset)
    {
        return new Rectangle(Stroke, X + offset.X, Y + offset.Y, Width, Height);
    }

    public RectangleF GetBounds()
        => new(
            X - Stroke.Size / 2,
            Y - Stroke.Size / 2,
            Width + Stroke.Size,
            Height + Stroke.Size
        );
}
