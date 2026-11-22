using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Drawing;

namespace SpaceEngineersMap.DrawingOps
{
    public class Rectangle(Pen pen, float x, float y, float width, float height) : IDrawingOp
    {
        public float X { get; } = x;
        public float Y { get; } = y;
        public float Width { get; } = width;
        public float Height { get; } = height;
        public Pen Pen { get; } = pen;

        public IPathCollection Paths { get; } = new PathCollection(new RectanglePolygon(x, y, width, height));
        public IPathCollection BoundsPaths { get; } = new PathCollection(new RectanglePolygon(x, y, width, height).GenerateOutline(pen.StrokeWidth, pen.StrokeOptions));

        public void Draw(DrawingCanvas canvas) => canvas.Draw(Pen, Paths);
    }
}
