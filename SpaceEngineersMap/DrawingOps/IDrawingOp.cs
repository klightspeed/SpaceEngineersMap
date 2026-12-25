using SixLabors.ImageSharp.Drawing;
using SixLabors.ImageSharp.Drawing.Processing;
using Svg;
using System.Drawing;

namespace SpaceEngineersMap.DrawingOps;

public interface IDrawingOp
{
    SvgElement ToSvg();
    bool IsCompatibleWith(SvgPath previous);
    void AppendToSvgPath(SvgPath path);

    public bool TryAppendToSvgPath(SvgElement previous)
    {
        if (previous is not SvgPath path)
        {
            return false;
        }

        if (!IsCompatibleWith(path))
        {
            return false;
        }

        AppendToSvgPath(path);
        return true;
    }

    IDrawingOp Translate(PointF offset);
    RectangleF GetBounds();
}
