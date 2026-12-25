using SixLabors.ImageSharp.Processing;
using System;
using System.Drawing;

namespace SpaceEngineersMap.ImageProcessing.SixLabors;

public class DrawableMutator(IImageProcessingContext context) : IDrawableMutator
{
    private readonly IImageProcessingContext _context = context;

    public void DrawImage(IDrawable bmp, Rectangle foregroundRectangle, Point location = default, float opacity = 1.0f)
    {
        if (bmp is not Drawable sixlaborsBmp)
        {
            throw new ArgumentException("bmp must be a SixLaborsImage", nameof(bmp));
        }

        _context.DrawImage(sixlaborsBmp.Image, location.ToImageSharp(), foregroundRectangle.ToImageSharp(), opacity);
    }

    public void DrawImage(IDrawable bmp, Point location = default, float opacity = 1.0f)
    {
        if (bmp is not Drawable sixlaborsBmp)
        {
            throw new ArgumentException("bmp must be a SixLaborsImage", nameof(bmp));
        }

        _context.DrawImage(sixlaborsBmp.Image, location.ToImageSharp(), opacity);
    }
}
