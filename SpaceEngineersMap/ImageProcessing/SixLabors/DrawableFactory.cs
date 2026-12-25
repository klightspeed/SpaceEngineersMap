using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using System;
using System.Linq;
using System.Runtime.InteropServices;

namespace SpaceEngineersMap.ImageProcessing.SixLabors;

public class DrawableFactory : IDrawableFactory
{
    public IDrawable CreateImage(int width, int height)
    {
        return new Drawable(width, height);
    }

    public ushort[][] LoadHeightMap(string path)
    {
        using var hmap = Image.Load<L16>(path);

        var hmaprows = new ushort[hmap.Height + 2][];
        hmaprows[0] = new ushort[hmap.Width + 2];
        hmaprows[hmap.Height + 1] = new ushort[hmap.Width + 2];

        hmap.ProcessPixelRows(p =>
        {
            for (int i = 0; i < hmap.Height; i++)
            {
                var prow = p.GetRowSpan(i);
                var row = hmaprows[i + 1] = new ushort[prow.Length + 2];
                MemoryMarshal.Cast<L16, ushort>(prow).CopyTo(row.AsSpan()[1..]);
            }
        });

        return hmaprows;
    }

    public MapMaterial[][] LoadMaterialMap(string path)
    {
        using var mmap = Image.Load<Argb32>(path);
        var mmaprows = new MapMaterial[mmap.Height + 2][];
        mmaprows[0] = new MapMaterial[mmap.Width + 2];
        mmaprows[mmap.Height + 1] = new MapMaterial[mmap.Width + 2];

        mmap.ProcessPixelRows(p =>
        {
            for (int i = 0; i < mmap.Height; i++)
            {
                var prow = p.GetRowSpan(i);
                var row = mmaprows[i + 1] = new MapMaterial[mmap.Width + 2];

                for (int j = 0; j < mmap.Width; j++)
                {
                    row[j + 1] = MapMaterial.FromARGB(prow[j]);
                }
            }
        });

        return mmaprows;
    }

    public float GetSpaceWidth(string fontFamily, float fontSize, StringAttach attach)
    {
        var format = new TextOptions(new Font(DrawingExtensions.Fonts.Get(fontFamily), fontSize))
        {
            TextAlignment = attach.SixLaborsTextAlignment,
            HorizontalAlignment = attach.SixLaborsHorizontalAlignment,
            VerticalAlignment = attach.SixLaborsVerticalAlignment
        };

        return (TextMeasurer.MeasureBounds("|" + new string(' ', 100) + "|", format).Width - TextMeasurer.MeasureBounds("||", format).Width) / 100;
    }

    public float GetLineHeight(string fontFamily, float fontSize, StringAttach attach)
    {
        var format = new TextOptions(new Font(DrawingExtensions.Fonts.Get(fontFamily), fontSize))
        {
            TextAlignment = attach.SixLaborsTextAlignment,
            HorizontalAlignment = attach.SixLaborsHorizontalAlignment,
            VerticalAlignment = attach.SixLaborsVerticalAlignment
        };

        return (TextMeasurer.MeasureAdvance(string.Join('\n', Enumerable.Repeat('|', 101)), format).Height - TextMeasurer.MeasureBounds("|", format).Height) / 100;
    }

    public System.Drawing.RectangleF MeasureBounds(string text, string fontFamily, float fontSize, StringAttach attach)
    {
        var format = new TextOptions(new Font(DrawingExtensions.Fonts.Get(fontFamily), fontSize))
        {
            TextAlignment = attach.SixLaborsTextAlignment,
            HorizontalAlignment = attach.SixLaborsHorizontalAlignment,
            VerticalAlignment = attach.SixLaborsVerticalAlignment
        };

        var bounds = TextMeasurer.MeasureBounds(text, format);
        return new System.Drawing.RectangleF(bounds.X, bounds.Y, bounds.Width, bounds.Height);
    }
}
