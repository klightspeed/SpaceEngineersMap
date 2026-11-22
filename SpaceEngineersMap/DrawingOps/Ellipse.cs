using SixLabors.ImageSharp.Drawing;
using SixLabors.ImageSharp.Drawing.Processing;

namespace SpaceEngineersMap.DrawingOps
{
    public class Ellipse(Pen pen, float cx, float cy, float rx, float ry) : IDrawingOp
    {
        public float CX { get; } = cx;
        public float CY { get; } = cy;
        public float RX { get; } = rx;
        public float RY { get; } = ry;
        public Pen Pen { get; } = pen;

        public IPathCollection Paths { get; } = new PathCollection(new EllipsePolygon(cx, cy, rx, ry));
        public IPathCollection BoundsPaths { get; } = new PathCollection(new EllipsePolygon(cx, cy, rx, ry).GenerateOutline(pen.StrokeWidth, pen.StrokeOptions));

        public void Draw(DrawingCanvas canvas) => canvas.Draw(Pen, Paths);
    }
}
