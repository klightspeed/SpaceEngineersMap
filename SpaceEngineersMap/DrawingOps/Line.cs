using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing;
using SixLabors.ImageSharp.Drawing.Processing;

namespace SpaceEngineersMap.DrawingOps
{
    public class Line(Pen pen, float x1, float y1, float x2, float y2) : IDrawingOp
    {
        public float X1 { get; } = x1;
        public float Y1 { get; } = y1;
        public float X2 { get; } = x2;
        public float Y2 { get; } = y2;
        public Pen Pen { get; } = pen;
        
        public IPathCollection Paths { get; } = new PathCollection(new Path(new LinearLineSegment(new PointF(x1, y1), new PointF(x2, y2))));
        public IPathCollection BoundsPaths { get; } = new PathCollection(new Path(new LinearLineSegment(new PointF(x1, y1), new PointF(x2, y2))).GenerateOutline(pen.StrokeWidth, pen.StrokeOptions));

        public void Draw(DrawingCanvas canvas) => canvas.Draw(Pen, Paths);
    }
}
