using SpaceEngineersMap.DrawingOps;
using System;
using System.Collections.Generic;

namespace SpaceEngineersMap.ImageProcessing;

public interface IDrawable : IDisposable
{
    int Width { get; }
    int Height { get; }
    IDrawable Clone();
    void ProcessPixelRows(Action<IDrawablePixelProcessor> process);
    void SavePng(string filename);
    void Mutate(Action<IDrawableMutator> mutator);
    IDrawable Clone(Action<IDrawableMutator> mutator);
    void Draw(IEnumerable<IDrawingOp> ops);
}
