using System.Drawing;
using static SpaceEngineersMap.TextDrawing;

namespace SpaceEngineersMap.ImageProcessing;

public interface IDrawableFactory
{
    IDrawable CreateImage(int width, int height);

    ushort[][] LoadHeightMap(string path);
    MapMaterial[][] LoadMaterialMap(string path);

    float GetSpaceWidth(string fontFamily, float fontSize, StringAttach attach);
    float GetLineHeight(string fontFamily, float fontSize, StringAttach attach);
    RectangleF MeasureBounds(string text, string fontFamily, float fontSize, StringAttach attach);
}
