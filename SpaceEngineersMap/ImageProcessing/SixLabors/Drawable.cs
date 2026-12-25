using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using System;
using System.Collections.Generic;

namespace SpaceEngineersMap.ImageProcessing.SixLabors;

public class Drawable : IDrawable
{
    private static readonly IImageEncoder PngEncoder = new PngEncoder
    {
        ColorType = PngColorType.RgbWithAlpha,
        CompressionLevel = PngCompressionLevel.BestCompression,
        FilterMethod = PngFilterMethod.Adaptive
    };

    public Image<Rgba32> Image { get; }

    public Drawable(int width, int height)
    {
        Image = new Image<Rgba32>(width, height);
    }

    public Drawable(Drawable other)
    {
        Image = other.Image.Clone();
    }

    public Drawable(Image<Rgba32> image)
    {
        Image = image;
    }

    public int Width => Image.Width;
    public int Height => Image.Height;

    public IDrawable Clone() => new Drawable(this);

    public void ProcessPixelRows(Action<IDrawablePixelProcessor> processor)
    {
        var pixbuf = Image.Frames.RootFrame.PixelBuffer;
        processor(new DrawablePixelProcessor(pixbuf));
    }

    public void Draw(IEnumerable<DrawingOps.IDrawingOp> ops)
    {
        Image.Mutate(
            g => g.Paint(
                c =>
                {
                    foreach (var op in ops)
                    {
                        op.Draw(c);
                    }
                }
            )
        );
    }

    public void Mutate(Action<IDrawableMutator> mutator)
    {
        Image.Mutate(
            g =>
            {
                var mut = new DrawableMutator(g);
                mutator(mut);
            }
        );
    }

    public IDrawable Clone(Action<IDrawableMutator> mutator)
    {
        return new Drawable(
            Image.Clone(
                g =>
                {
                    var mut = new DrawableMutator(g);
                    mutator(mut);
                }
            )
        );
    }

    public void SavePng(string filename)
    {
        Image.Save(filename, PngEncoder);
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);
        Image.Dispose();
    }
}
