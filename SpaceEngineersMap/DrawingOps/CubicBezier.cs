using System;
using System.Drawing;
using System.Linq;
using Svg;
using Svg.Pathing;

namespace SpaceEngineersMap.DrawingOps;

public record class CubicBezier(ColourAndSize Stroke, PointF Start, PointF Control1, PointF Control2, PointF End) : IDrawingOp, IStrokedDrawingOp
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
                new SvgMoveToSegment(false, Start),
                new SvgCubicCurveSegment(false, Control1, Control2, End)
            ]
        };

    public SvgPath ToSvgPath() => new()
    {
        PathData =
        [
            new SvgMoveToSegment(false, Start),
            new SvgCubicCurveSegment(false, Control1, Control2, End)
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
            || lastSeg.End != Start)
        {
            path.PathData.Add(new SvgMoveToSegment(false, Start));
        }

        path.PathData.Add(new SvgCubicCurveSegment(false, Control1, Control2, End));
    }

    public IDrawingOp Translate(PointF offset)
    {
        return new CubicBezier(
            Stroke,
            new PointF(Start.X + offset.X, Start.Y + offset.Y),
            new PointF(Control1.X + offset.X, Control1.Y + offset.Y),
            new PointF(Control2.X + offset.X, Control2.Y + offset.Y),
            new PointF(End.X + offset.X, End.Y + offset.Y)
        );
    }

    public RectangleF GetBounds()
    {
        var (minX, maxX) = CoordinateBounds(Start.X, Control1.X, Control2.X, End.X);
        var (minY, maxY) = CoordinateBounds(Start.Y, Control1.Y, Control2.Y, End.Y);
        double radius = Stroke.Size / 2.0;

        return RectangleF.FromLTRB(
            (float)(minX - radius),
            (float)(minY - radius),
            (float)(maxX + radius),
            (float)(maxY + radius));
    }

    private static (double Min, double Max) CoordinateBounds(double p0, double p1, double p2, double p3)
    {
        double min = Math.Min(p0, p3);
        double max = Math.Max(p0, p3);

        // One third of the derivative: a*t² + b*t + c.
        double a = -p0 + (3 * p1) - (3 * p2) + p3;
        double b = 2 * (p0 - (2 * p1) + p2);
        double c = p1 - p0;

        void IncludeAt(double t)
        {
            if (t is <= 0 or >= 1)
                return;

            double u = 1 - t;
            double value = (u * u * u * p0)
                         + (3 * u * u * t * p1)
                         + (3 * u * t * t * p2)
                         + (t * t * t * p3);

            min = Math.Min(min, value);
            max = Math.Max(max, value);
        }

        if (a == 0)
        {
            if (b != 0)
                IncludeAt(-c / b);
        }
        else
        {
            double discriminant = (b * b) - (4 * a * c);
            if (discriminant == 0)
            {
                IncludeAt(-b / (2 * a));
            }
            else if (discriminant > 0)
            {
                double q = -0.5 * (b + Math.CopySign(Math.Sqrt(discriminant), b));
                IncludeAt(q / a);
                IncludeAt(c / q);
            }
        }

        return (min, max);
    }
}
