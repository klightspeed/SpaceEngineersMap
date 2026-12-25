using SixLabors.ImageSharp.Memory;
using SixLabors.ImageSharp.PixelFormats;
using System;
using System.Runtime.InteropServices;

namespace SpaceEngineersMap.ImageProcessing.SixLabors;

public class DrawablePixelProcessor(Buffer2D<Rgba32> buffer) : IDrawablePixelProcessor
{
    private readonly Buffer2D<Rgba32> _buffer = buffer;

    public int Width => _buffer.Width;
    public int Height => _buffer.Height;

    public void ProcessRow<TState>(int rowIndex, PixelRowProcessor<TState> processor, TState state)
    {
        Span<PixelRgba32> rowPixels = MemoryMarshal.Cast<Rgba32, PixelRgba32>(_buffer.DangerousGetRowSpan(rowIndex));
        processor(rowIndex, rowPixels, state);
    }
}
