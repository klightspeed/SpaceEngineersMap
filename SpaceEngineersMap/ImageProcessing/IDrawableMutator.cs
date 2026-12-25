using System.Drawing;

namespace SpaceEngineersMap.ImageProcessing;

public interface IDrawableMutator
{
    void DrawImage(IDrawable foreground, Rectangle foregroundRectangle, Point location = default, float opacity = 1.0f);
    void DrawImage(IDrawable foreground, Point location = default, float opacity = 1.0f);
}
