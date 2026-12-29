using System;
using System.Collections.Generic;
using System.Drawing;

namespace SpaceEngineersMap;

public class DrawingSettings
{
    public ColourAndSize GridMajor { get; set; } = new(Color.FromArgb(64, 64, 64, 64), 1.0f);

    public ColourAndSize GridMinor { get; set; } = new(Color.FromArgb(32, 64, 64, 64), 0.5f);

    public List<ColourAndSize> Travel { get; set; } = [
        new(Color.FromArgb(255, 0, 0, 255), 2.0f),
        new(Color.FromArgb(255, 0, 0, 0), 2.0f)
    ];

    public Dictionary<string, Dictionary<string, List<ColourAndSize>>> TravelByPart { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public ColourAndSize TravelProx { get; set; } = new(Color.FromArgb(255, 32, 32, 64), 1.0f);

    public ColourAndSize AltTravel { get; set; } = new(Color.FromArgb(255, 139, 0, 0), 2.0f);

    public ColourAndSize Missile { get; set; } = new(Color.OrangeRed, 1.0f);

    public ColourAndSize Bot { get; set; } = new(Color.FromArgb(255, 192, 64, 0), 2.0f);

    public ColourAndSize PoiOutline { get; set; } = new(Color.FromArgb(64, 64, 64, 64), 1.0f);

    public Color TravelTick { get; set; } = Color.LightCyan;

    public Color PoiFill { get; set; } = Color.DarkGreen;

    public Color BotPoiFill { get; set; } = Color.DarkRed;

    public Color TextFill { get; set; } = Color.Black;

    public Color BotTextFill { get; set; } = Color.DarkRed;

    public ColourAndSize TextOutline { get; set; } = new(Color.White, 4.0f);

    public string TextFontFamily { get; set; } = "Microsoft Sans Serif";

    public float TextFontSize { get; set; } = 12.0f;

    public string BotTextFontFamily { get; set; } = "Microsoft Sans Serif";

    public float BotTextFontSize { get; set; } = 12.0f;

    public Dictionary<string, ColourAndSize> TravelByOwner { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, ColourAndSize> AltTravelByOwner { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
