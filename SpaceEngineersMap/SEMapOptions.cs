using MathNet.Spatial.Euclidean;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime;
using System.Xml.Linq;

namespace SpaceEngineersMap
{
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
        public CubeFace[][] TileFaces { get; set; } = [];
        public Dictionary<CubeFace, RotateFlipType> FaceRotations { get; set; } = [];
        public Vector3D PlanetPosition { get; set; } = new Vector3D(0, 0, 0);
        public Quaternion PlanetRotation { get; set; } = new Quaternion(1, 0, 0, 0);

        private static readonly XNamespace xsi = "http://www.w3.org/2001/XMLSchema-instance";

        private void FillPlanetDetails()
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(SaveDirectory, nameof(SaveDirectory));
            ArgumentException.ThrowIfNullOrWhiteSpace(ContentDirectory, nameof(ContentDirectory));
            ArgumentException.ThrowIfNullOrWhiteSpace(WorkshopDirectory, nameof(WorkshopDirectory));
            ArgumentException.ThrowIfNullOrWhiteSpace(PlanetName, nameof(PlanetName));

            PlanetDataDirectory = FindPlanetDir(SaveDirectory, ContentDirectory, WorkshopDirectory, PlanetName);
            PlanetDirectory = Path.Combine(PlanetDataDirectory, "PlanetDataFiles", PlanetName);

            foreach (var savefile in Directory.EnumerateFiles(SaveDirectory, "SANDBOX_*.sbs"))
            {
                var xdoc = XDocument.Load(savefile);
                var objects = xdoc.Root?.Element("SectorObjects")?.Elements("MyObjectBuilder_EntityBase");

                foreach (var obj in objects ?? [])
                {
                    if (obj.Attribute(xsi + "type")?.Value == "MyObjectBuilder_Planet"
                        && string.Equals(obj.Element("PlanetGenerator")?.Value, PlanetName, StringComparison.OrdinalIgnoreCase)
                        && obj.Element("EntityId")?.Value is string entityidval
                        && long.TryParse(entityidval, out var entityid)
                        && obj.Element("PositionAndOrientation") is { } positionAndOrientation
                        && positionAndOrientation.Element("Position") is { } positionElement
                        && positionAndOrientation.Element("Orientation") is { } orientationElement
                        && obj.Element("MaximumHillRadius")?.Value is string maxRadiusValue
                        && double.TryParse(maxRadiusValue, out var maxRadius)
                        && obj.Element("MinimumSurfaceRadius")?.Value is string minRadiusValue
                        && double.TryParse(minRadiusValue, out var minRadius)
                        && positionElement.Attribute("x")?.Value is string xval
                        && double.TryParse(xval, out var x)
                        && positionElement.Attribute("y")?.Value is string yval
                        && double.TryParse(yval, out var y)
                        && positionElement.Attribute("z")?.Value is string zval
                        && double.TryParse(zval, out var z)
                        && orientationElement.Element("W")?.Value is string rwval
                        && double.TryParse(rwval, out var rw)
                        && orientationElement.Element("X")?.Value is string rxval
                        && double.TryParse(rxval, out var rx)
                        && orientationElement.Element("Y")?.Value is string ryval
                        && double.TryParse(ryval, out var ry)
                        && orientationElement.Element("Z")?.Value is string rzval
                        && double.TryParse(rzval, out var rz))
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
                var saveconfig = Path.Combine(savedir, "Sandbox_config.sbc");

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

            foreach (var modid in modids)
            {
                var planetdir = Path.Combine(workshopdir, modid, "Data");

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
                var key = item.Element("Key")?.Value;
                var value = item.Element("Value")?.Value;

                if (key == "JWater2" && value != null)
                {
                    var jwater2doc = XDocument.Parse(value);
                    var waters = jwater2doc.Root?.Elements("Waters") ?? [];

                    foreach (var water in waters)
                    {
                        if (!long.TryParse(water.Element("EntityId")?.Value, out var entityId)) continue;
                        if (entityId != PlanetEntityId) continue;
                        if (!double.TryParse(water.Element("Settings")?.Element("Radius")?.Value, out var radius)) continue;
                        PlanetSeaLevel = radius * PlanetMinRadius;
                        return;
                    }
                }
            }
        }

        public static SEMapOptions FromArguments(ReadOnlySpan<string> args)
        {
            var opts = new SEMapOptions
            {
                SaveDirectory = null,
                ContentDirectory = null,
                OutputDirectory = null,
                ShowHelp = false,
                CropTileMap = false,
                CropTexture = false,
                Rotate45 = false,
                ChapterParts = [],
                TransverseMercator = false,
                TransverseMercatorMeridian = 0,
                TileFaces =
                [
                    [CubeFace.None, CubeFace.Down, CubeFace.None, CubeFace.None],
                    [CubeFace.Back, CubeFace.Right, CubeFace.Front, CubeFace.Left],
                    [CubeFace.None, CubeFace.Up, CubeFace.None, CubeFace.None]
                ],
                FaceRotations = new Dictionary<CubeFace, RotateFlipType>
                {
                    [CubeFace.Up] = RotateFlipType.Rotate270FlipNone,
                    [CubeFace.Down] = RotateFlipType.Rotate270FlipNone,
                    [CubeFace.Left] = RotateFlipType.Rotate180FlipNone,
                    [CubeFace.Front] = RotateFlipType.Rotate180FlipNone,
                    [CubeFace.Right] = RotateFlipType.Rotate180FlipNone,
                    [CubeFace.Back] = RotateFlipType.Rotate180FlipNone,
                    [CubeFace.Mercator] = RotateFlipType.RotateNoneFlipNone
                }
            };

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

                        foreach (var tileFaceRow in tileFacesArg.Split(','))
                        {
                            var faces = new List<CubeFace>();

                            foreach (var faceStr in tileFaceRow.Split(':'))
                            {
                                var face = MapUtils.GetFace(faceStr);

                                if (face is CubeFace.None or CubeFace.Mercator && faceStr is not ("" or "None"))
                                {
                                    Console.WriteLine($"Invalid face: {faceStr}");
                                    Console.WriteLine("Expected empty or one of: Up, Down, Left, Right, Front, Back, None");
                                    opts.ShowHelp = true;
                                    return opts;
                                }

                                faces.Add(face);
                            }

                            tileFaces.Add(faces);
                        }

                        opts.TileFaces = [.. tileFaces.Select(e => e.ToArray())];
                        args = args[2..];
                        break;
                    case ["--rotate", var rotatefaces, ..]:
                        var rots = rotatefaces.Split(',');
                        foreach (var xrot in rots)
                        {
                            var rot = xrot.Split(':');
                            var face = MapUtils.GetFace(rot[0]);

                            if (face is CubeFace.None or CubeFace.Mercator)
                            {
                                Console.WriteLine($"Invalid face for rotation: {rot[0]}");
                                Console.WriteLine("Expected one of: Up, Down, Left, Right, Front, Back");
                                opts.ShowHelp = true;
                                return opts;
                            }

                            switch (rot[1])
                            {
                                case "0" or "":
                                    opts.FaceRotations[face] = RotateFlipType.RotateNoneFlipNone;
                                    break;
                                case "cw" or "clockwise" or "90":
                                    opts.FaceRotations[face] = RotateFlipType.Rotate90FlipNone;
                                    break;
                                case "ccw" or "counterclockwise" or "270":
                                    opts.FaceRotations[face] = RotateFlipType.Rotate270FlipNone;
                                    break;
                                case "180":
                                    opts.FaceRotations[face] = RotateFlipType.Rotate180FlipNone;
                                    break;
                                default:
                                    Console.WriteLine($"Invalid rotation for face {rot[0]}: {rot[1]}");
                                    Console.WriteLine("Expected one of: 0, 90, 180, 270, cw, ccw, clockwise, counterclockwise");
                                    opts.ShowHelp = true;
                                    return opts;
                            }
                        }
                        args = args[2..];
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
                        if (!int.TryParse(textureSizeArg, out var textureSize) || textureSize <= 0)
                        {
                            Console.WriteLine($"Invalid texture size: {textureSizeArg}");
                            opts.ShowHelp = true;
                            return opts;
                        }

                        opts.EpisodeTextureSize = textureSize;
                        args = args[2..];
                        break;
                    case ["--fullmaptexturesize" or "--full-map-texture-size", var fullMapTextureSizeArg, ..]:
                        if (!int.TryParse(fullMapTextureSizeArg, out var fullMapTextureSize) || fullMapTextureSize <= 0)
                        {
                            Console.WriteLine($"Invalid full map texture size: {fullMapTextureSizeArg}");
                            opts.ShowHelp = true;
                            return opts;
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
                        if (!int.TryParse(endSizeArg, out var endTextureSize) || endTextureSize <= 0)
                        {
                            Console.WriteLine($"Invalid end texture size: {endSizeArg}");
                            opts.ShowHelp = true;
                            return opts;
                        }

                        opts.EndTextureSize = endTextureSize;
                        args = args[2..];
                        break;
                    case ["--sealevel" or "--sea-level", var seaLevelArg, ..]:
                        if (!double.TryParse(seaLevelArg, out var sl))
                        {
                            Console.WriteLine($"Invalid sea level: {seaLevelArg}");
                            opts.ShowHelp = true;
                            return opts;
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
                        if (!double.TryParse(minLonArg, out var minlon))
                        {
                            Console.WriteLine($"Invalid minimum longitude: {minLonArg}");
                            opts.ShowHelp = true;
                            return opts;
                        }

                        opts.MinMercatorLongitude = minlon;
                        args = args[2..];
                        break;
                    case ["--maxlon" or "--max-lon", var maxLonArg, ..]:
                        if (!double.TryParse(maxLonArg, out var maxlon))
                        {
                            Console.WriteLine($"Invalid maximum longitude: {maxLonArg}");
                            opts.ShowHelp = true;
                            return opts;
                        }

                        opts.MaxMercatorLongitude = maxlon;
                        args = args[2..];
                        break;
                    case ["--meridian" or "--transverse-mercator-meridian", var meridianArg, ..]:
                        if (!double.TryParse(meridianArg, out var meridian))
                        {
                            Console.WriteLine($"Invalid meridian: {meridianArg}");
                            opts.ShowHelp = true;
                            return opts;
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
                        Console.WriteLine($"Unrecognised option {args[0]}");
                        opts.ShowHelp = true;
                        return opts;
                }
            }

            opts.ChapterParts = [.. chapterparts];

            opts.FillPlanetDetails();
            opts.FillWaterModSeaLevel();

            return opts;
        }
    }
}
