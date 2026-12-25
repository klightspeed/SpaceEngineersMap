using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace SpaceEngineersMap.ImageProcessing.SkiaSharp;

public class Drawable : IDrawable, IDrawablePixelProcessor, IDrawableMutator
{
    public int Width => Image.Width;

    public int Height => Image.Height;

    public SKBitmap Image { get; }

    public Drawable(int width, int height)
    {
        Image = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
    }

    public Drawable(SKBitmap image)
    {
        Image = image;
    }

    public Drawable(Drawable other)
    {
        Image = other.Image.Copy();
    }

    public IDrawable Clone()
        => new Drawable(this);

    public IDrawable Clone(Action<IDrawableMutator> mutator)
    {
        var img = new Drawable(this);
        img.Mutate(mutator);
        return img;
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);
        Image.Dispose();
    }

    public void Draw(IEnumerable<DrawingOps.IDrawingOp> ops)
    {
        using var canvas = new SKCanvas(Image);
        using var pathBuilder = new SKPathBuilder();
        SKPaint? paint = null;
        SKPoint? lastPoint = null;

        try
        {
            foreach (var op in ops)
            {
                Draw(canvas, op, pathBuilder, ref paint, ref lastPoint);
            }

            if (paint != null)
            {
                canvas.DrawPath(pathBuilder.Detach(), paint);
            }
        }
        finally
        {
            paint?.Dispose();
        }
    }

    private static SKColor ToSkiaColour(Color color)
    {
        return new SKColor(color.R, color.G, color.B, color.A);
    }

    private static void Draw(SKCanvas canvas, DrawingOps.IDrawingOp op, SKPathBuilder pathBuilder, ref SKPaint? paint, ref SKPoint? lastPoint)
    {
        SKPaintStyle paintStyle;
        SKColor paintColor;
        float strokeWidth;

        if (op is DrawingOps.IStrokedDrawingOp stroked)
        {
            paintStyle = SKPaintStyle.Stroke;
            paintColor = ToSkiaColour(stroked.Stroke.Colour);
            strokeWidth = stroked.Stroke.Size;
        }
        else if (op is DrawingOps.IFilledDrawingOp filled)
        {
            paintStyle = SKPaintStyle.Fill;
            paintColor = ToSkiaColour(filled.Fill);
            strokeWidth = 0;
        }
        else
        {
            throw new ArgumentException($"Drawing operation {op.GetType().Name} is not supported.", nameof(op));
        }

        if (paint is null || paint.Style != paintStyle || paint.Color != paintColor || paint.StrokeWidth != strokeWidth)
        {
            if (paint is not null)
            {
                canvas.DrawPath(pathBuilder.Detach(), paint);
            }

            paint?.Dispose();

            paint = new SKPaint
            {
                Style = paintStyle,
                Color = paintColor,
                StrokeWidth = strokeWidth,
                StrokeCap = SKStrokeCap.Round,
                StrokeJoin = SKStrokeJoin.Round
            };
        }

        switch (op)
        {
            case DrawingOps.CubicBezier cubic:
                if (lastPoint is null || lastPoint.Value != new SKPoint(cubic.Start.X, cubic.Start.Y))
                {
                    pathBuilder.MoveTo(cubic.Start.X, cubic.Start.Y);
                }

                pathBuilder.CubicTo(cubic.Control1.X, cubic.Control1.Y, cubic.Control2.X, cubic.Control2.Y, cubic.End.X, cubic.End.Y);
                lastPoint = new SKPoint(cubic.End.X, cubic.End.Y);
                break;
            case DrawingOps.Line line:
                if (lastPoint is null || lastPoint.Value != new SKPoint(line.X1, line.Y1))
                {
                    pathBuilder.MoveTo(line.X1, line.Y1);
                }
                
                pathBuilder.LineTo(line.X2, line.Y2);
                lastPoint = new SKPoint(line.X2, line.Y2);
                break;
            case DrawingOps.Ellipse ellipse:
                lastPoint = null;
                pathBuilder.AddOval(new SKRect(ellipse.CX - ellipse.RX, ellipse.CY - ellipse.RY, ellipse.CX + ellipse.RX, ellipse.CY + ellipse.RY));
                break;
            case DrawingOps.FilledEllipse ellipse:
                lastPoint = null;
                pathBuilder.AddOval(new SKRect(ellipse.CX - ellipse.RX, ellipse.CY - ellipse.RY, ellipse.CX + ellipse.RX, ellipse.CY + ellipse.RY));
                break;
            case DrawingOps.FilledPolygon poly:
                lastPoint = null;
                pathBuilder.AddPoly([.. poly.Points.Select(p => new SKPoint(p.X, p.Y))], true);
                break;
            case DrawingOps.Rectangle rect:
                lastPoint = null;
                pathBuilder.AddRect(new SKRect(rect.X, rect.Y, rect.X + rect.Width, rect.Y + rect.Height));
                break;
            case DrawingOps.ITextElement text:
                AddTextPath(text, pathBuilder);
                break;
            default:
                throw new NotImplementedException($"Drawing operation {op.GetType().Name} is not implemented.");
        }
    }

    private static void AddTextPath(DrawingOps.ITextElement text, SKPathBuilder pathBuilder)
    {
        using var typeface = SKTypeface.FromFamilyName(text.FontFamily);
        using var font = new SKFont(typeface, text.FontSize);

        for (int i = 0; i < text.Lines.Length; i++)
        {
            var line = text.Lines[i];
            var lineWidth = font.MeasureText(line);
            var xOffset = -lineWidth * text.StringAttach.AlignPoint.Width;
            var yOffset = (text.LineHeight * i) - (text.LineHeight * text.StringAttach.AlignPoint.Height) - font.Metrics.Ascent;
            using var linePath = font.GetTextPath(line, new SKPoint(xOffset, yOffset));
            pathBuilder.AddPath(linePath);
        }
    }

    public void Mutate(Action<IDrawableMutator> mutator)
    {
        mutator(this);
    }

    public void ProcessPixelRows(Action<IDrawablePixelProcessor> process)
    {
        process(this);
    }

    public void ProcessRow<TState>(int rowIndex, PixelRowProcessor<TState> processor, TState state)
    {
        var row = MemoryMarshal.Cast<byte, PixelRgba32>(Image.GetPixelSpan(0, rowIndex))[..Image.Width];
        processor(rowIndex, row, state);
    }

    public void DrawImage(IDrawable foreground, Rectangle foregroundRectangle, Point location = default, float opacity = 1)
    {
        if (foreground is not Drawable drawable)
        {
            throw new ArgumentException("Foreground must be a Drawable", nameof(foreground));
        }

        using var canvas = new SKCanvas(Image);
        var sourceRect = new SKRect(foregroundRectangle.X, foregroundRectangle.Y, foregroundRectangle.X + foregroundRectangle.Width, foregroundRectangle.Y + foregroundRectangle.Height);
        var descRect = new SKRect(location.X, location.Y, location.X + foregroundRectangle.Width, location.Y + foregroundRectangle.Height);
        canvas.DrawBitmap(drawable.Image, sourceRect, descRect, new SKSamplingOptions());
    }

    public void DrawImage(IDrawable foreground, Point location = default, float opacity = 1)
    {
        if (foreground is not Drawable drawable)
        {
            throw new ArgumentException("Foreground must be a Drawable", nameof(foreground));
        }

        using var canvas = new SKCanvas(Image);

        var p = new SKPoint(location.X, location.Y);

        canvas.DrawBitmap(drawable.Image, p, new SKSamplingOptions());
    }

    public void SavePng(string filename)
    {
        using var stream = File.Open(filename, FileMode.Create, FileAccess.Write, FileShare.Read);
        Image.Encode(stream, SKEncodedImageFormat.Png, 100);
    }
}
