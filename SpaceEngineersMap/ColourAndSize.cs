using System.Drawing;

namespace SpaceEngineersMap;

public record struct ColourAndSize(Color Colour, float Size)
{
    public SixLabors.ImageSharp.Drawing.Processing.Pen ToImageSharpPen()
        => new SixLabors.ImageSharp.Drawing.Processing.SolidPen(
            new SixLabors.ImageSharp.Drawing.Processing.PenOptions(
                SixLabors.ImageSharp.Color.FromPixel(
                    new SixLabors.ImageSharp.PixelFormats.Rgba32(Colour.R, Colour.G, Colour.B, Colour.A)
                ),
                Size
            )
            {
                StrokeOptions = DefaultStrokeOptions
            }
        );

    public static SixLabors.ImageSharp.Drawing.Processing.StrokeOptions DefaultStrokeOptions { get; }
        = new SixLabors.ImageSharp.Drawing.Processing.StrokeOptions
        {
            LineCap = SixLabors.ImageSharp.Drawing.LineCap.Round,
            LineJoin = SixLabors.ImageSharp.Drawing.LineJoin.Round
        };
}