using SixLabors.ImageSharp.Drawing;
using SixLabors.ImageSharp.Drawing.Processing;

namespace SpaceEngineersMap.DrawingOps
{
    public class FilledEllipse(Brush brush, float cx, float cy, float rx, float ry) : IDrawingOp
    {
        public float CX { get; } = cx;
        public float CY { get; } = cy;
        public float RX { get; } = rx;
        public float RY { get; } = ry;
        public Brush Brush { get; } = brush;
        
        public IPathCollection Paths { get; } = new PathCollection(new EllipsePolygon(cx, cy, rx, ry));
        public IPathCollection BoundsPaths => Paths;

        public void Draw(DrawingCanvas canvas) => canvas.Fill(Brush, Paths);
    }
}
