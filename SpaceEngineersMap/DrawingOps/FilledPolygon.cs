using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing;
using SixLabors.ImageSharp.Drawing.Processing;
using System.Collections.Generic;

namespace SpaceEngineersMap.DrawingOps
{
    public class FilledPolygon(Brush brush, params IEnumerable<PointF> points) : IDrawingOp
    {
        public PointF[] Points { get; } = [.. points];
        public Brush Brush { get; } = brush;
        public IPathCollection Paths { get; } = new PathCollection(new Polygon([.. points]));
        public IPathCollection BoundsPaths => Paths;

        public void Draw(DrawingCanvas canvas) => canvas.Fill(Brush, Paths);
    }
}
