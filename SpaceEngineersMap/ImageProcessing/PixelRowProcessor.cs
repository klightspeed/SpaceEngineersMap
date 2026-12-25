using System;

namespace SpaceEngineersMap.ImageProcessing;

public delegate void PixelRowProcessor<TState>(int rowIndex, Span<PixelRgba32> rowPixels, TState state);
