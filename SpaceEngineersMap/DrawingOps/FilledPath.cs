using SixLabors.ImageSharp.Drawing;
using SixLabors.ImageSharp.Drawing.Processing;

namespace SpaceEngineersMap.DrawingOps
{
    public class FilledPath(Brush brush, IPathCollection path) : IDrawingOp
    {
        public Brush Brush { get; } = brush;
        public IPathCollection Paths { get; } = path;
        public IPathCollection BoundsPaths => Paths;

        public void Draw(DrawingCanvas canvas) => canvas.Fill(Brush, Paths);
    }
}
