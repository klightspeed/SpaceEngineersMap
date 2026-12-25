using ImageMagick;
using SkiaSharp;
using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace SpaceEngineersMap.ImageProcessing.SkiaSharp;

public class DrawableFactory : IDrawableFactory
{
    public IDrawable CreateImage(int width, int height)
        => new Drawable(width, height);

    public float GetLineHeight(string fontFamily, float fontSize, StringAttach attach)
    {
        using var typeface = SKTypeface.FromFamilyName(fontFamily, SKFontStyleWeight.Normal, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright);
        using var font = new SKFont(typeface, fontSize);
        return font.Spacing;
    }

    public float GetSpaceWidth(string fontFamily, float fontSize, StringAttach attach)
    {
        using var typeface = SKTypeface.FromFamilyName(fontFamily, SKFontStyleWeight.Normal, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright);
        using var font = new SKFont(typeface, fontSize);
        return font.MeasureText(" ");
    }

    public ushort[][] LoadHeightMap(string path)
    {
        using var hmap = new MagickImage(path);

        if (hmap.ChannelCount != 1)
        {
            throw new ArgumentException($"Heightmap image must be grayscale (1 channel), but has {hmap.ChannelCount} channels.");
        }

        using var pixels = hmap.GetPixels();

        var hmaprows = new ushort[hmap.Height + 2][];
        hmaprows[0] = new ushort[hmap.Width + 2];
        hmaprows[hmap.Height + 1] = new ushort[hmap.Width + 2];

        for (int y = 0; y < hmap.Height; y++)
        {
            hmaprows[y + 1] = new ushort[hmap.Width + 2];
            pixels.GetReadOnlyArea(0, y, hmap.Width, 1).CopyTo(hmaprows[y + 1].AsSpan(1));
        }

        return hmaprows;
    }

    public MapMaterial[][] LoadMaterialMap(string path)
    {
        using var mmap = SKBitmap.Decode(path, new SKImageInfo { ColorType = SKColorType.Rgba8888 });
        var mmaprows = new MapMaterial[mmap.Height + 2][];
        mmaprows[0] = new MapMaterial[mmap.Width + 2];
        mmaprows[mmap.Height + 1] = new MapMaterial[mmap.Width + 2];

        for (int y = 0; y < mmap.Height; y++)
        {
            var mmaprow = mmaprows[y + 1] = new MapMaterial[mmap.Width + 2];
            var row = MemoryMarshal.Cast<byte, PixelRgba32>(mmap.GetPixelSpan(0, y))[..mmap.Width];

            for (int x = 0; x < mmap.Width; x++)
            {
                var pixel = row[x];
                mmaprow[x + 1] = MapMaterial.FromRGBA(pixel);
            }
        }

        return mmaprows;
    }

    public RectangleF MeasureBounds(string text, string fontFamily, float fontSize, StringAttach attach)
    {
        using var typeface = SKTypeface.FromFamilyName(fontFamily, SKFontStyleWeight.Normal, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright);
        using var font = new SKFont(typeface, fontSize);
        using var paint = new SKPaint { Color = SKColors.Black };

        font.MeasureText(text, out var bounds, paint);
        var width = bounds.Width;
        var height = bounds.Height;

        var top = -height * attach.AlignPoint.Height;
        var left = -width * attach.AlignPoint.Width;

        return new RectangleF(left, top, width, height);
    }
}
