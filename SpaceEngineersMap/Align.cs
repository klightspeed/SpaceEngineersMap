using System.Drawing;

namespace SpaceEngineersMap;

public static class Align
{
    public static readonly SizeF TopLeft = new(0, 0);
    public static readonly SizeF TopCentre = new(0.5f, 0);
    public static readonly SizeF TopRight = new(1, 0);
    public static readonly SizeF MiddleLeft = new(0, 0.5f);
    public static readonly SizeF MiddleRight = new(1, 0.5f);
    public static readonly SizeF BottomLeft = new(0, 1);
    public static readonly SizeF BottomCentre = new(0.5f, 1);
    public static readonly SizeF BottomRight = new(1, 1);
    public static readonly SizeF Center = new(0.5f, 0.5f);
}

