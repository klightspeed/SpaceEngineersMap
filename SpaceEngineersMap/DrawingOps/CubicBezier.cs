using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing;
using SixLabors.ImageSharp.Drawing.Processing;

namespace SpaceEngineersMap.DrawingOps
{
    public class CubicBezier(Pen pen, PointF p1, PointF p2, PointF p3, PointF p4) : IDrawingOp
    {
        public PointF P1 { get; } = p1;
        public PointF P2 { get; } = p2;
        public PointF P3 { get; } = p3;
        public PointF P4 { get; } = p4;
        public Pen Pen { get; } = pen;

        public IPathCollection Paths { get; } = new PathCollection(new Path(new CubicBezierLineSegment(p1, p2, p3, p4)));
        public IPathCollection BoundsPaths { get; } = new PathCollection(new Path(new CubicBezierLineSegment(p1, p2, p3, p4)).GenerateOutline(pen.StrokeWidth, pen.StrokeOptions));

        public void Draw(DrawingCanvas canvas) => canvas.Draw(Pen, Paths);
    }
}
