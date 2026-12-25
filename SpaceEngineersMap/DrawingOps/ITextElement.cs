using System.Drawing;

namespace SpaceEngineersMap.DrawingOps
{
    public interface ITextElement : IDrawingOp
    {
        PointF AttachPoint { get; }
        string FontFamily { get; }
        float FontSize { get; }
        StringAttach StringAttach { get; }
        string[] Lines { get; }
        float LineHeight { get; }
        SizeF Size { get; }
    }
}