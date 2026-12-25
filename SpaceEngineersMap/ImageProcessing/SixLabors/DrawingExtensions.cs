using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Drawing.Text;
using SixLabors.ImageSharp.PixelFormats;
using System;
using System.Linq;

namespace SpaceEngineersMap.ImageProcessing.SixLabors;

public static class DrawingExtensions
{
    public static readonly FontCollection Fonts = new FontCollection().AddSystemFonts();

    public static IPathCollection TextToPath(DrawingOps.ITextElement textElement)
    {
        ArgumentNullException.ThrowIfNull(textElement);
        ArgumentNullException.ThrowIfNull(textElement.Lines);
        ArgumentNullException.ThrowIfNull(textElement.FontFamily);

        var textOptions = new TextOptions(new Font(Fonts.Get(textElement.FontFamily), textElement.FontSize))
        {
            TextAlignment = textElement.StringAttach.SixLaborsTextAlignment,
            HorizontalAlignment = textElement.StringAttach.SixLaborsHorizontalAlignment,
            VerticalAlignment = textElement.StringAttach.SixLaborsVerticalAlignment
        };

        var glyphs = TextBuilder.GenerateGlyphs(string.Join("\r\n", textElement.Lines), textOptions);
        var paths = glyphs.SelectMany(e => e.PathList).ToList();
        return new PathCollection(paths).Translate(textElement.AttachPoint.ToImageSharp());
    }

    public static Color ToImageSharp(this System.Drawing.Color colour)
        => Color.FromPixel(new Rgba32(colour.R, colour.G, colour.B, colour.A));

    public static PointF ToImageSharp(this System.Drawing.PointF point)
        => new(point.X, point.Y);

    public static Point ToImageSharp(this System.Drawing.Point point)
        => new(point.X, point.Y);

    public static RectangleF ToImageSharp(this System.Drawing.RectangleF rect)
        => new(rect.X, rect.Y, rect.Width, rect.Height);

    public static Rectangle ToImageSharp(this System.Drawing.Rectangle rect)
        => new(rect.X, rect.Y, rect.Width, rect.Height);

    public static void Draw(this DrawingOps.IDrawingOp op, DrawingCanvas canvas)
    {
        switch (op)
        {
            case DrawingOps.CubicBezier curve:
                curve.Draw(canvas);
                break;
            case DrawingOps.Line line:
                line.Draw(canvas);
                break;
            case DrawingOps.Ellipse ellipse:
                ellipse.Draw(canvas);
                break;
            case DrawingOps.Rectangle rectangle:
                rectangle.Draw(canvas);
                break;
            case DrawingOps.FilledEllipse filledEllipse:
                filledEllipse.Draw(canvas);
                break;
            case DrawingOps.FilledPolygon filledPolygon:
                filledPolygon.Draw(canvas);
                break;
            case DrawingOps.TextElement text:
                text.Draw(canvas);
                break;
            case DrawingOps.TextOutline textOutline:
                textOutline.Draw(canvas);
                break;
            default:
                throw new NotSupportedException($"Drawing operation of type {op.GetType().Name} is not supported.");
        }
    }

    public static void Draw(this DrawingOps.CubicBezier curve, DrawingCanvas canvas)
        => canvas.Draw(
            curve.Stroke.ToImageSharpPen(),
            new PathCollection(
                new Path(
                    new CubicBezierLineSegment(
                        curve.Start.ToImageSharp(),
                        curve.Control1.ToImageSharp(),
                        curve.Control2.ToImageSharp(),
                        curve.End.ToImageSharp()
                    )
                )
            )
        );

    public static void Draw(this DrawingOps.Line line, DrawingCanvas canvas)
        => canvas.Draw(
            line.Stroke.ToImageSharpPen(),
            new PathCollection(
                new Path(
                    new LinearLineSegment(
                        new PointF(line.X1, line.Y1),
                        new PointF(line.X2, line.Y2)
                    )
                )
            )
        );

    public static void Draw(this DrawingOps.Ellipse ellipse, DrawingCanvas canvas)
        => canvas.Draw(
            ellipse.Stroke.ToImageSharpPen(),
            new PathCollection(
                new EllipsePolygon(
                    ellipse.CX,
                    ellipse.CY,
                    ellipse.RX,
                    ellipse.RY
                )
            )
        );

    public static void Draw(this DrawingOps.Rectangle rectangle, DrawingCanvas canvas)
        => canvas.Draw(
            rectangle.Stroke.ToImageSharpPen(),
            new PathCollection(
                new RectanglePolygon(
                    rectangle.X,
                    rectangle.Y,
                    rectangle.Width,
                    rectangle.Height
                )
            )
        );

    public static void Draw(this DrawingOps.FilledEllipse ellipse, DrawingCanvas canvas)
        => canvas.Fill(
            new SolidBrush(ellipse.Fill.ToImageSharp()),
            new PathCollection(
                new EllipsePolygon(
                    ellipse.CX,
                    ellipse.CY,
                    ellipse.RX,
                    ellipse.RY
                )
            )
        );

    public static void Draw(this DrawingOps.FilledPolygon polygon, DrawingCanvas canvas)
        => canvas.Fill(
            new SolidBrush(polygon.Fill.ToImageSharp()),
            new PathCollection(
                new Polygon([.. polygon.Points.Select(e => e.ToImageSharp())])
            )
        );

    public static void Draw(this DrawingOps.TextElement text, DrawingCanvas canvas)
        => canvas.Fill(
            new SolidBrush(text.Fill.ToImageSharp()),
            TextToPath(text)
        );

    public static void Draw(this DrawingOps.TextOutline textOutline, DrawingCanvas canvas)
        => canvas.Draw(
            textOutline.Stroke.ToImageSharpPen(),
            TextToPath(textOutline)
        );
}
