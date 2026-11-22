using SixLabors.ImageSharp.Drawing;
using SixLabors.ImageSharp.Drawing.Processing;

namespace SpaceEngineersMap.DrawingOps
{
    public class StrokedPath(Pen pen, IPathCollection path) : IDrawingOp
    {
        public Pen Pen { get; } = pen;
        public IPathCollection Paths { get; } = path;
        public IPathCollection BoundsPaths => Paths;

        public void Draw(DrawingCanvas canvas) => canvas.Draw(Pen, Paths);
    }
}
