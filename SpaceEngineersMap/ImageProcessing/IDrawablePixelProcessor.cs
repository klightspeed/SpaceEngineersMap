using System;

namespace SpaceEngineersMap.ImageProcessing;

public interface IDrawablePixelProcessor
{
    int Width { get; }
    int Height { get; }
    void ProcessRow<TState>(int rowIndex, PixelRowProcessor<TState> processor, TState state);
}
