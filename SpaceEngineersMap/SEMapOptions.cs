using MathNet.Spatial.Euclidean;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace SpaceEngineersMap;

public class SEMapOptions
{
    public string? SaveDirectory { get; set; }

    public string? ContentDirectory { get; set; }

    public string? OutputDirectory { get; set; }

    public string? WorkshopDirectory { get; set; }

    public string PlanetName { get; set; } = "EarthLike";

    public long PlanetEntityId { get; set; }

    public string? PlanetDataDirectory { get; set; }

    public string? PlanetDirectory { get; set; }

    public string[] ChapterParts { get; set; } = [];

    public bool ShowHelp { get; set; }

    public bool CropTileMap { get; set; }

    public bool CropTexture { get; set; }

    public bool CropEnd { get; set; }

    public bool EndMercator { get; set; }

    public bool OnSave { get; set; }

    public bool Rotate45 { get; set; }

    public bool ContourLines { get; set; } = true;

    public bool SlopeShading { get; set; } = false;

    public bool ReliefShading { get; set; } = false;

    public bool IncludeAuxTravels { get; set; } = false;

    public bool SaveSvg { get; set; } = false;

    public int EndTextureSize { get; set; } = 256;

    public int EpisodeTextureSize { get; set; } = 512;

    public int FullMapTextureSize { get; set; } = 1024;

    public double PlanetSeaLevel { get; set; } = 0;

    public double PlanetMinRadius { get; set; } = 59400;

    public double PlanetMaxRadius { get; set; } = 67200;

    public double MinMercatorLongitude { get; set; } = -180;

    public double MaxMercatorLongitude { get; set; } = 180;

    public bool TransverseMercator { get; set; } = false;

    public double TransverseMercatorMeridian { get; set; } = 0;

    public bool NorthIsYMinus { get; set; } = false;

    public bool NoMergedTextures { get; set; } = false;

    public DrawingSettings Drawing { get; set; } = new();

    public CubeFace[][] TileFaces { get; set; } = [];

    public Dictionary<CubeFace, RotateFlipType> FaceRotations { get; set; } = new()
    {
        [CubeFace.Up] = RotateFlipType.Rotate270FlipNone,
        [CubeFace.Down] = RotateFlipType.Rotate270FlipNone,
        [CubeFace.Left] = RotateFlipType.Rotate180FlipNone,
        [CubeFace.Front] = RotateFlipType.Rotate180FlipNone,
        [CubeFace.Right] = RotateFlipType.Rotate180FlipNone,
        [CubeFace.Back] = RotateFlipType.Rotate180FlipNone,
        [CubeFace.Mercator] = RotateFlipType.RotateNoneFlipNone
    };

    public Vector3D PlanetPosition { get; set; } = new Vector3D(0, 0, 0);

    public Quaternion PlanetRotation { get; set; } = new Quaternion(1, 0, 0, 0);

    private static readonly XNamespace _xsi = "http://www.w3.org/2001/XMLSchema-instance";

    private void FillPlanetDetails()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(SaveDirectory, nameof(SaveDirectory));
        ArgumentException.ThrowIfNullOrWhiteSpace(ContentDirectory, nameof(ContentDirectory));
        ArgumentException.ThrowIfNullOrWhiteSpace(WorkshopDirectory, nameof(WorkshopDirectory));
        ArgumentException.ThrowIfNullOrWhiteSpace(PlanetName, nameof(PlanetName));

        PlanetDataDirectory = FindPlanetDir(SaveDirectory, ContentDirectory, WorkshopDirectory, PlanetName);
        PlanetDirectory = Path.Combine(PlanetDataDirectory, "PlanetDataFiles", PlanetName);

        foreach (string savefile in Directory.EnumerateFiles(SaveDirectory, "SANDBOX_*.sbs"))
        {
            var xdoc = XDocument.Load(savefile);
            var objects = xdoc.Root?.Element("SectorObjects")?.Elements("MyObjectBuilder_EntityBase");

            foreach (var obj in objects ?? [])
            {
                if (obj.Attribute(_xsi + "type")?.Value == "MyObjectBuilder_Planet"
                    && string.Equals(obj.Element("PlanetGenerator")?.Value, PlanetName, StringComparison.OrdinalIgnoreCase)
                    && obj.Element("EntityId")?.Value is string entityidval
                    && long.TryParse(entityidval, out long entityid)
                    && obj.Element("PositionAndOrientation") is { } positionAndOrientation
                    && positionAndOrientation.Element("Position") is { } positionElement
                    && positionAndOrientation.Element("Orientation") is { } orientationElement
                    && obj.Element("MaximumHillRadius")?.Value is string maxRadiusValue
                    && double.TryParse(maxRadiusValue, out double maxRadius)
                    && obj.Element("MinimumSurfaceRadius")?.Value is string minRadiusValue
                    && double.TryParse(minRadiusValue, out double minRadius)
                    && positionElement.Attribute("x")?.Value is string xval
                    && double.TryParse(xval, out double x)
                    && positionElement.Attribute("y")?.Value is string yval
                    && double.TryParse(yval, out double y)
                    && positionElement.Attribute("z")?.Value is string zval
                    && double.TryParse(zval, out double z)
                    && orientationElement.Element("W")?.Value is string rwval
                    && double.TryParse(rwval, out double rw)
                    && orientationElement.Element("X")?.Value is string rxval
                    && double.TryParse(rxval, out double rx)
                    && orientationElement.Element("Y")?.Value is string ryval
                    && double.TryParse(ryval, out double ry)
                    && orientationElement.Element("Z")?.Value is string rzval
                    && double.TryParse(rzval, out double rz))
                {
                    double size = 128;
                    while (size < maxRadius) size *= 2;

                    var pos = new Vector3D(x + size + 0.5, y + size + 0.5, z + size + 0.5);
                    var rotation = new Quaternion(rw, rx, ry, rz);

                    PlanetPosition = pos;
                    PlanetRotation = rotation;
                    PlanetMaxRadius = maxRadius;
                    PlanetMinRadius = minRadius;
                    PlanetEntityId = entityid;
                    return;
                }
            }
        }
    }

    private static List<string> GetInstalledModIds(string savedir)
    {
        var modids = new List<string>();
        if (savedir != null)
        {
            string saveconfig = Path.Combine(savedir, "Sandbox_config.sbc");

            if (File.Exists(saveconfig))
            {
                using var file = File.Open(saveconfig, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                var xml = XDocument.Load(file);
                var root = xml.Root;
                var mods = root?.Element("Mods")?.Elements("ModItem") ?? [];

                foreach (var mod in mods)
                {
                    if (mod.Element("PublishedFileId")?.Value is string modid)
                    {
                        modids.Add(modid);
                    }
                    else if (mod.Element("Name")?.Value is string modname && long.TryParse(modname.Replace(".sbm", ""), out _))
                    {
                        modids.Add(modname.Replace(".sbm", ""));
                    }
                }
            }
        }

        return modids;
    }

    private static string FindPlanetDir(string savedir, string contentdir, string workshopdir, string planetname)
    {
        var modids = GetInstalledModIds(savedir);

        foreach (string modid in modids)
        {
            string planetdir = Path.Combine(workshopdir, modid, "Data");

            if (MapUtils.Faces.All(f => File.Exists(Path.Combine(planetdir, "PlanetDataFiles", planetname, $"{f}.png"))))
            {
                return planetdir;
            }
        }

        return Path.Combine(contentdir, "Data");
    }

    private void FillWaterModSeaLevel()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(SaveDirectory, nameof(SaveDirectory));

        var xdoc = XDocument.Load(Path.Combine(SaveDirectory, "Sandbox.sbc"));
        var scriptdata = xdoc.Root?.Element("ScriptManagerData")?.Element("variables")?.Element("dictionary")?.Elements("item").ToArray() ?? [];
        foreach (var item in scriptdata)
        {
            string? key = item.Element("Key")?.Value;
            string? value = item.Element("Value")?.Value;

            if (key == "JWater2" && value != null)
            {
                var jwater2doc = XDocument.Parse(value);
                var waters = jwater2doc.Root?.Elements("Waters") ?? [];

                foreach (var water in waters)
                {
                    if (!long.TryParse(water.Element("EntityId")?.Value, out long entityId)) continue;
                    if (entityId != PlanetEntityId) continue;
                    if (!double.TryParse(water.Element("Settings")?.Element("Radius")?.Value, out double radius)) continue;
                    PlanetSeaLevel = radius * PlanetMinRadius;
                    return;
                }
            }
        }
    }

    public class InvalidArgumentException(string message) : Exception(message);

    private static bool IsHex(ReadOnlySpan<char> str)
    {
        for (int i = 0; i < str.Length; i++)
        {
            if (!char.IsAsciiHexDigit(str[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static Color ColourFromHex(ReadOnlySpan<char> colourStr)
    {
        ReadOnlySpan<char> rgba = colourStr.Length switch
        {
            3 => [colourStr[0], colourStr[0], colourStr[1], colourStr[1], colourStr[2], colourStr[2], 'F', 'F'],
            4 => [colourStr[0], colourStr[0], colourStr[1], colourStr[1], colourStr[2], colourStr[2], colourStr[3], colourStr[3]],
            6 => [colourStr[0], colourStr[1], colourStr[2], colourStr[3], colourStr[4], colourStr[5], 'F', 'F'],
            8 => [colourStr[0], colourStr[1], colourStr[2], colourStr[3], colourStr[4], colourStr[5], colourStr[6], colourStr[7]],
            _ => throw new ArgumentException("Invalid colour string length. Expected 3, 4, 6, or 8 characters after the '#' symbol.", nameof(colourStr))
        };

        Span<byte> bytes = stackalloc byte[4];
        Convert.FromHexString(rgba, bytes, out _, out _);
        return Color.FromArgb(bytes[3], bytes[0], bytes[1], bytes[2]);
    }

    private static bool TryParseColour(string colourStr, out Color colour)
    {
        if (colourStr.StartsWith('#') && colourStr.Length is 4 or 5 or 7 or 9 && IsHex(colourStr.AsSpan(1)))
        {
            colour = ColourFromHex(colourStr.AsSpan(1));
            return true;
        }
        else if (Enum.TryParse<KnownColor>(colourStr, true, out var knownColor))
        {
            colour = Color.FromKnownColor(knownColor);
            return true;
        }
        else if (colourStr.Length is 3 or 4 or 6 or 8 && IsHex(colourStr))
        {
            colour = ColourFromHex(colourStr);
            return true;
        }

        colour = Color.Empty;
        return false;
    }

    public static SEMapOptions FillFromArguments(SEMapOptions opts, ReadOnlySpan<string> args)
    {
        var chapterparts = new List<string>();

        while (args.Length > 0)
        {
            switch (args)
            {
                case ["--savedir" or "--save-dir", var savedir, ..]:
                    opts.SaveDirectory = savedir;
                    args = args[2..];
                    break;
                case ["--contentdir" or "--content-dir", var contentdir, ..]:
                    opts.ContentDirectory = contentdir;
                    args = args[2..];
                    break;
                case ["--workshopdir" or "--workshop-dir", var workshopdir, ..]:
                    opts.WorkshopDirectory = workshopdir;
                    args = args[2..];
                    break;
                case ["--planetname" or "--planet-name", var planetname, ..]:
                    opts.PlanetName = planetname;
                    args = args[2..];
                    break;
                case ["--outdir" or "--out-dir", var outdir, ..]:
                    opts.OutputDirectory = outdir;
                    args = args[2..];
                    break;
                case ["--chapter", var chapterpart, ..]:
                    chapterparts.Add(chapterpart);
                    args = args[2..];
                    break;
                case ["--tile", var tileFacesArg, ..]:
                    var tileFaces = new List<List<CubeFace>>();

                    foreach (string tileFaceRow in tileFacesArg.Split(','))
                    {
                        var faces = new List<CubeFace>();

                        foreach (string faceStr in tileFaceRow.Split(':'))
                        {
                            var face = MapUtils.GetFace(faceStr);

                            if (face is CubeFace.None or CubeFace.Mercator && faceStr is not ("" or "None"))
                            {
                                throw new InvalidArgumentException($"Invalid face: {faceStr}. Expected empty or one of: Up, Down, Left, Right, Front, Back, None");
                            }

                            faces.Add(face);
                        }

                        tileFaces.Add(faces);
                    }

                    opts.TileFaces = [.. tileFaces.Select(e => e.ToArray())];
                    args = args[2..];
                    break;
                case ["--rotate", var rotatefaces, ..]:
                    string[] rots = rotatefaces.Split(',');
                    foreach (string xrot in rots)
                    {
                        string[] rot = xrot.Split(':');
                        var face = MapUtils.GetFace(rot[0]);

                        if (face is CubeFace.None or CubeFace.Mercator)
                        {
                            throw new InvalidArgumentException($"Invalid face for rotation: {rot[0]}. Expected one of: Up, Down, Left, Right, Front, Back");
                        }

                        opts.FaceRotations[face] = rot[1] switch
                        {
                            "0" or "" => RotateFlipType.RotateNoneFlipNone,
                            "cw" or "clockwise" or "90" => RotateFlipType.Rotate90FlipNone,
                            "ccw" or "counterclockwise" or "270" => RotateFlipType.Rotate270FlipNone,
                            "180" => RotateFlipType.Rotate180FlipNone,
                            _ => throw new InvalidArgumentException($"Invalid rotation for face {rot[0]}: {rot[1]}. Expected one of: 0, 90, 180, 270, cw, ccw, clockwise, counterclockwise"),
                        };
                    }

                    args = args[2..];
                    break;
                case ["--svg", ..]:
                    opts.SaveSvg = true;
                    args = args[1..];
                    break;
                case ["--crop", ..]:
                    opts.CropTileMap = true;
                    args = args[1..];
                    break;
                case ["--croptexture" or "--crop-texture", ..]:
                    opts.CropTexture = true;
                    args = args[1..];
                    break;
                case ["--includeauxtravels" or "--include-aux-travels", ..]:
                    opts.IncludeAuxTravels = true;
                    args = args[1..];
                    break;
                case ["--rotate45", ..]:
                    opts.Rotate45 = true;
                    args = args[1..];
                    break;
                case ["--transverse" or "--transverse-mercator", ..]:
                    opts.TransverseMercator = true;
                    args = args[1..];
                    break;
                case ["--texturesize" or "--texture-size", var textureSizeArg, ..]:
                    if (!int.TryParse(textureSizeArg, out int textureSize) || textureSize <= 0)
                    {
                        throw new InvalidArgumentException($"Invalid texture size: {textureSizeArg}");
                    }

                    opts.EpisodeTextureSize = textureSize;
                    args = args[2..];
                    break;
                case ["--fullmaptexturesize" or "--full-map-texture-size", var fullMapTextureSizeArg, ..]:
                    if (!int.TryParse(fullMapTextureSizeArg, out int fullMapTextureSize) || fullMapTextureSize <= 0)
                    {
                        throw new InvalidArgumentException($"Invalid full map texture size: {fullMapTextureSizeArg}");
                    }

                    opts.FullMapTextureSize = fullMapTextureSize;
                    args = args[2..];
                    break;
                case ["--cropend" or "--crop-end", ..]:
                    opts.CropEnd = true;
                    args = args[1..];
                    break;
                case ["--endmercator" or "--end-mercator", ..]:
                    opts.EndMercator = true;
                    args = args[1..];
                    break;
                case ["--endsize" or "--end-size", var endSizeArg, ..]:
                    if (!int.TryParse(endSizeArg, out int endTextureSize) || endTextureSize <= 0)
                    {
                        throw new InvalidArgumentException($"Invalid end texture size: {endSizeArg}");
                    }

                    opts.EndTextureSize = endTextureSize;
                    args = args[2..];
                    break;
                case ["--sealevel" or "--sea-level", var seaLevelArg, ..]:
                    if (!double.TryParse(seaLevelArg, out double sl))
                    {
                        throw new InvalidArgumentException($"Invalid sea level: {seaLevelArg}");
                    }

                    opts.PlanetSeaLevel = sl;
                    args = args[2..];
                    break;
                case ["--onsave" or "--on-save", ..]:
                    opts.OnSave = true;
                    args = args[1..];
                    break;
                case ["--contourlines" or "--contour-lines", ..]:
                    opts.ContourLines = true;
                    args = args[1..];
                    break;
                case ["--nocontourlines" or "--no-contour-lines", ..]:
                    opts.ContourLines = false;
                    args = args[1..];
                    break;
                case ["--slopeshading" or "--slope-shading", ..]:
                    opts.SlopeShading = true;
                    args = args[1..];
                    break;
                case ["--noslopeshading" or "--no-slope-shading", ..]:
                    opts.SlopeShading = false;
                    args = args[1..];
                    break;
                case ["--reliefshading" or "--relief-shading", ..]:
                    opts.ReliefShading = true;
                    args = args[1..];
                    break;
                case ["--noreliefshading" or "--no-relief-shading", ..]:
                    opts.ReliefShading = false;
                    args = args[1..];
                    break;
                case ["--nomergedtextures" or "--no-merged-textures", ..]:
                    opts.NoMergedTextures = true;
                    args = args[1..];
                    break;
                case ["--minlon" or "--min-lon", var minLonArg, ..]:
                    if (!double.TryParse(minLonArg, out double minlon))
                    {
                        throw new InvalidArgumentException($"Invalid minimum longitude: {minLonArg}");
                    }

                    opts.MinMercatorLongitude = minlon;
                    args = args[2..];
                    break;
                case ["--maxlon" or "--max-lon", var maxLonArg, ..]:
                    if (!double.TryParse(maxLonArg, out double maxlon))
                    {
                        throw new InvalidArgumentException($"Invalid maximum longitude: {maxLonArg}");
                    }

                    opts.MaxMercatorLongitude = maxlon;
                    args = args[2..];
                    break;
                case ["--meridian" or "--transverse-mercator-meridian", var meridianArg, ..]:
                    if (!double.TryParse(meridianArg, out double meridian))
                    {
                        throw new InvalidArgumentException($"Invalid meridian: {meridianArg}");
                    }

                    opts.TransverseMercatorMeridian = meridian;
                    args = args[2..];
                    break;
                case ["--north", var northArg, ..]:
                    opts.NorthIsYMinus = northArg is "up" or "Y-";
                    args = args[2..];
                    break;
                case ["--north-is-y-minus", ..]:
                    opts.NorthIsYMinus = true;
                    args = args[1..];
                    break;
                case ["--travel-colour", string nameAndColour, ..]
                        when nameAndColour.Split('=') is [string name, string colourAndSize]
                        && colourAndSize.Split(":") is [string colourName, .. { Length: 0 or 1 } sizeParts]
                        && TryParseColour(colourName, out var colour)
                        && float.TryParse(sizeParts is [string sizeStr] ? sizeStr : "2", out float size):
                    opts.Drawing.TravelByOwner[name] = new(colour, size);
                    break;
                case ["--alt-travel-colour", string nameAndColour, ..]
                        when nameAndColour.Split('=') is [string name, string colourAndSize]
                        && colourAndSize.Split(":") is [string colourName, .. { Length: 0 or 1 } sizeParts]
                        && TryParseColour(colourName, out var colour)
                        && float.TryParse(sizeParts is [string sizeStr] ? sizeStr : "2", out float size):
                    opts.Drawing.AltTravelByOwner[name] = new(colour, size);
                    break;
                case ["--help" or "-h" or "/?", ..]:
                    opts.ShowHelp = true;
                    return opts;
                case [string dirname, ..] when Directory.Exists(dirname):
                    opts.SaveDirectory = dirname;
                    args = args[1..];
                    break;
                case [string filename, ..] when File.Exists(filename):
                    opts.SaveDirectory = Path.GetDirectoryName(filename);
                    args = args[1..];
                    break;
                default:
                    throw new InvalidArgumentException($"Unrecognised option {args[0]}");
            }
        }

        if (opts.TileFaces.Length == 0)
        {
            opts.TileFaces =
            [
                [CubeFace.None, CubeFace.Down, CubeFace.None, CubeFace.None],
                [CubeFace.Back, CubeFace.Right, CubeFace.Front, CubeFace.Left],
                [CubeFace.None, CubeFace.Up, CubeFace.None, CubeFace.None]
            ];
        }

        return opts;
    }

    private static readonly EnumerationOptions _caseInsensitiveOptions = new()
    {
        MatchCasing = MatchCasing.CaseInsensitive,
        MatchType = MatchType.Simple,
        IgnoreInaccessible = true,
        RecurseSubdirectories = false
    };

    private static string ResolveCaseInsensitiveDirectoryPath(string path, bool isFile)
    {
        if (!Directory.Exists(path) && Path.GetDirectoryName(path) is string parentDir)
        {
            parentDir = ResolveCaseInsensitiveDirectoryPath(parentDir, false);

            string childName = Path.GetFileName(path);

            string? match = isFile
                         ? Directory.EnumerateFileSystemEntries(parentDir, childName, _caseInsensitiveOptions).FirstOrDefault()
                         : Directory.EnumerateDirectories(parentDir, childName, _caseInsensitiveOptions).FirstOrDefault();

            if (match is not null)
            {
                path = match;
            }
        }

        return path;
    }

    private void CheckEnvironmentVariables()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SpaceEngineersBin64Path")))
        {
            var altBinPaths = new List<string>();

            if (OperatingSystem.IsWindows())
            {
                altBinPaths.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam", "steamapps", "common", "SpaceEngineers", "Bin64"));
                altBinPaths.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Steam", "steamapps", "common", "SpaceEngineers", "Bin64"));
                altBinPaths.Add(Path.Combine("D:", "SteamLibrary", "steamapps", "common", "SpaceEngineers", "Bin64"));
                altBinPaths.Add(Path.Combine("G:", "SteamLibrary", "steamapps", "common", "SpaceEngineers", "Bin64"));
            }
            else if (OperatingSystem.IsLinux())
            {
                altBinPaths.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".steam", "steam", "steamapps", "common", "SpaceEngineers", "Bin64"));
                altBinPaths.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share", "Steam", "steamapps", "common", "SpaceEngineers", "Bin64"));
            }

            foreach (string sebinpath in altBinPaths)
            {
                string bin64Dir = ResolveCaseInsensitiveDirectoryPath(sebinpath, false);
                string contentDir = ResolveCaseInsensitiveDirectoryPath(Path.Combine(sebinpath, "..", "Content"), false);
                string exePath = ResolveCaseInsensitiveDirectoryPath(Path.Combine(sebinpath, "SpaceEngineers.exe"), true);

                if (Directory.Exists(contentDir)
                    && File.Exists(exePath))
                {
                    Environment.SetEnvironmentVariable("SpaceEngineersBin64Path", bin64Dir);
                    break;
                }
            }
        }

        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("STEAM_WORKSHOP_PATH")))
        {
            var altWorkshopPaths = new List<string>();

            if (OperatingSystem.IsWindows())
            {
                altWorkshopPaths.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam", "steamapps", "workshop"));
                altWorkshopPaths.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Steam", "steamapps", "workshop"));
                altWorkshopPaths.Add(Path.Combine("D:", "SteamLibrary", "steamapps", "workshop"));
                altWorkshopPaths.Add(Path.Combine("G:", "SteamLibrary", "steamapps", "workshop"));

            }
            else if (OperatingSystem.IsLinux())
            {
                altWorkshopPaths.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".steam", "steam", "steamapps", "workshop"));
                altWorkshopPaths.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share", "Steam", "steamapps", "workshop"));
            }

            foreach (string workshopPath in altWorkshopPaths)
            {
                string workshopDir = ResolveCaseInsensitiveDirectoryPath(workshopPath, false);
                string seWorkshopDir = ResolveCaseInsensitiveDirectoryPath(Path.Combine(workshopPath, "content", "244850"), false);

                if (Directory.Exists(seWorkshopDir))
                {
                    Environment.SetEnvironmentVariable("STEAM_WORKSHOP_PATH", workshopDir);
                    break;
                }
            }
        }

        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("APPDATA")))
        {
            if (OperatingSystem.IsWindows())
            {
                string appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
                Environment.SetEnvironmentVariable("APPDATA", appDataPath);

            }
            else if (OperatingSystem.IsLinux())
            {
                var compatDataPaths = new List<string>
                {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".steam", "steam", "steamapps", "compatdata", "244850"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share", "Steam", "steamapps", "compatdata", "244850")
                };

                foreach (string compatDataPath in compatDataPaths)
                {
                    string compatDataDir = ResolveCaseInsensitiveDirectoryPath(compatDataPath, false);
                    string compatDataAppDataDir = ResolveCaseInsensitiveDirectoryPath(Path.Combine(compatDataDir, "pfx", "drive_c", "users", "steamuser", "AppData"), false);

                    if (Directory.Exists(compatDataAppDataDir))
                    {
                        Environment.SetEnvironmentVariable("APPDATA", compatDataAppDataDir);
                        break;
                    }
                }
            }
        }

        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("STEAM_USERID"))
            && SaveDirectory is not null
            && SaveDirectory.IndexOf("%STEAM_USERID%") is int userIdPos and > 0
            && ResolveCaseInsensitiveDirectoryPath(Environment.ExpandEnvironmentVariables(SaveDirectory[..userIdPos]), false) is string saveBaseDir
            && SaveDirectory[userIdPos..].Replace("%STEAM_USERID%", "").TrimStart('\\', '/') is string saveUserDir
            && Directory.Exists(saveBaseDir))
        {
            string? steamUserId = null;

            foreach (string userDir in Directory.EnumerateDirectories(saveBaseDir))
            {
                if (Directory.Exists(ResolveCaseInsensitiveDirectoryPath(Path.Combine(userDir, saveUserDir), false))
                    && File.Exists(ResolveCaseInsensitiveDirectoryPath(Path.Combine(userDir, saveUserDir, "Sandbox.sbc"), true)))
                {
                    steamUserId = Path.GetFileName(userDir);

                    if (steamUserId != "12345678910")
                    {
                        break;
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(steamUserId))
            {
                Environment.SetEnvironmentVariable("STEAM_USERID", steamUserId);
            }
        }
    }

    public void PostConfigure()
    {
        CheckEnvironmentVariables();

        ContentDirectory = ContentDirectory is null ? null : ResolveCaseInsensitiveDirectoryPath(Environment.ExpandEnvironmentVariables(ContentDirectory), false);
        SaveDirectory = SaveDirectory is null ? null : ResolveCaseInsensitiveDirectoryPath(Environment.ExpandEnvironmentVariables(SaveDirectory), false);
        WorkshopDirectory = WorkshopDirectory is null ? null : ResolveCaseInsensitiveDirectoryPath(Environment.ExpandEnvironmentVariables(WorkshopDirectory), false);
        OutputDirectory = OutputDirectory is null ? null : ResolveCaseInsensitiveDirectoryPath(Environment.ExpandEnvironmentVariables(OutputDirectory), false);

        FillPlanetDetails();
        FillWaterModSeaLevel();
    }

    public static SEMapOptions FromArguments(ReadOnlySpan<string> args)
    {
        var opts = FillFromArguments(new(), args);

        opts.PostConfigure();

        return opts;
    }
}
