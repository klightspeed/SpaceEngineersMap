using SixLabors.ImageSharp.Drawing;
using SixLabors.ImageSharp.Drawing.Processing;

namespace SpaceEngineersMap.DrawingOps
{
    public interface IDrawingOp
    {
        IPathCollection Paths { get; }
        IPathCollection BoundsPaths { get; }
        void Draw(DrawingCanvas canvas);
    }
}
