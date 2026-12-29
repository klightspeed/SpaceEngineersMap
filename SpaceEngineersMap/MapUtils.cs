using MathNet.Spatial.Euclidean;
using Microsoft.Extensions.Logging;
using SpaceEngineersMap.ImageProcessing;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace SpaceEngineersMap;

public static partial class MapUtils
{
    private static readonly XNamespace xsi = "http://www.w3.org/2001/XMLSchema-instance";

    public static string[] Faces { get; } = ["down", "back", "left", "front", "right", "up"];

    public static CubeFace GetFace(string face)
    {
        return (face?.ToLowerInvariant()) switch
        {
            "up" => CubeFace.Up,
            "down" => CubeFace.Down,
            "left" => CubeFace.Left,
            "right" => CubeFace.Right,
            "front" => CubeFace.Front,
            "back" => CubeFace.Back,
            "mercator" => CubeFace.Mercator,
            _ => CubeFace.None,
        };
    }

    public static (Vector3D Position, Quaternion Rotation) GetPlanetPositionAndOrientation(string savedir, string planetname)
    {
        foreach (var savefile in Directory.EnumerateFiles(savedir, "SANDBOX_*.sbs"))
        {
            var xdoc = XDocument.Load(savefile);
            var objects = xdoc.Root?.Element("SectorObjects")?.Elements("MyObjectBuilder_EntityBase") ?? [];

            foreach (var obj in objects)
            {
                if (obj.Attribute(xsi + "type")?.Value == "MyObjectBuilder_Planet"
                    && string.Equals(obj.Element("PlanetGenerator")?.Value, planetname, StringComparison.OrdinalIgnoreCase)
                    && obj.Element("PositionAndOrientation") is { } positionAndOrientation
                    && positionAndOrientation.Element("Position") is { } positionElement
                    && positionAndOrientation.Element("Orientation") is { } orientationElement
                    && obj.Element("MaximumHillRadius")?.Value is string radiusValue
                    && double.TryParse(radiusValue, out var radius)
                    && positionElement.Attribute("x")?.Value is string xval
                    && double.TryParse(xval, out var x)
                    && positionElement.Attribute("y")?.Value is string yval
                    && double.TryParse(yval, out var y)
                    && positionElement.Attribute("z")?.Value is string zval
                    && double.TryParse(zval, out var z)
                    && orientationElement.Attribute("W")?.Value is string rwval
                    && double.TryParse(rwval, out var rw)
                    && orientationElement.Attribute("X")?.Value is string rxval
                    && double.TryParse(rxval, out var rx)
                    && orientationElement.Attribute("Y")?.Value is string ryval
                    && double.TryParse(ryval, out var ry)
                    && orientationElement.Attribute("Z")?.Value is string rzval
                    && double.TryParse(rzval, out var rz))
                {
                    double size = 128;
                    while (size < radius) size *= 2;

                    var pos = new Vector3D(x + size + 0.5, y + size + 0.5, z + size + 0.5);
                    var rotation = new Quaternion(rw, rx, ry, rz);

                    return (pos, rotation);
                }
            }
        }

        return (new Vector3D(0, 0, 0), new Quaternion(1, 0, 0, 0));
    }

    public static Dictionary<CubeFace, List<List<ProjectedGpsEntry>>> GetGPSEntries(
            string savedir,
            bool rotate45,
            Vector3D planetPos,
            Quaternion planetRot,
            out string? endname,
            double minMercatorLon = -180,
            double maxMercatorLon = 180,
            bool northIsYMinus = false,
            bool transverseMercator = false,
            double transverseMercatorMeridian = 0
        )
    {
        var namere = GetNameRE();
        var xdoc = XDocument.Load(System.IO.Path.Combine(savedir, "Sandbox.sbc"));

        var playerEntity =
            xdoc.Root
               ?.Element("ControlledObject")
               ?.Value;

        var idents =
            xdoc.Root
               ?.Element("Identities")
               ?.Elements("MyObjectBuilder_Identity")
                .GroupBy(e => e.Element("IdentityId")?.Value)
                .Where(g => g.Key != null)
                .Select(g => (
                    Key: g.Key!,
                    Name: g.First().Element("DisplayName")?.Value,
                    EntityId: g.First().Element("CharacterEntityId")?.Value
                 ))
                .Where(e => e.Name != null && e.EntityId != null)
                .ToDictionary(
                    e => e.Key,
                    e => (
                        Name: e.Name! ,
                        EntityId: e.EntityId!
                    )
                 )
              ?? [];

        var items =
            xdoc.Root
               ?.Element("Gps")
               ?.Element("dictionary")
               ?.Elements("item")
               ?.ToList()
              ?? [];

        var entlists =
            items
                .Select(i => (
                    IdentityId: i.Element("Key")?.Value,
                    Identity: i.Element("Key")?.Value is string key && idents.TryGetValue(key, out var ident) ? ident : default,
                    Entries: i.Element("Value")?.Element("Entries")?.Elements("Entry")?.ToList() ?? []
                ))
                .Select(i => i.Entries.Select(e => GpsEntry.FromXML(e, i.Identity.Name, i.Identity.EntityId != "0")))
                .ToList();
        
        var gpsentlists =
            entlists
                .Select(ent =>
                    ent.OfType<GpsEntry>()
                       .Where(e => e.Name != null && namere.IsMatch(e.Name))
                       .OrderBy(e => e.Name)
                       .ToList()
                 )
                .ToList();

        endname =
            gpsentlists
                .Where(e => e.Count >= 1 && e.Any(g => g.IsPlayer == true))
                .Select(e => e.Last().Name)
                .OrderByDescending(e => e)
                .FirstOrDefault();

        var entsByFace =
            Faces
                .Select(f => GetFace(f))
                .ToDictionary(
                    f => f,
                    f => gpsentlists
                            .Select(glist =>
                                glist.Select(g => g.Project(1024, 1024, planetPos, planetRot, f, rotate45))
                                     .OfType<ProjectedGpsEntry>()
                                     .ToList()
                            )
                            .ToList()
                );

        var latLonMult = 1024 * 360.0 / Math.PI / 90;
        maxMercatorLon *= Math.PI / 180.0;
        minMercatorLon *= Math.PI / 180.0;
        transverseMercatorMeridian *= Math.PI / 180.0;

        if (transverseMercator)
        {
            entsByFace[CubeFace.Mercator] =
                [.. gpsentlists
                    .Select(glist =>
                        glist
                            .Select(g =>
                                g.ProjectTransverseMercator(
                                    1024,
                                    planetPos,
                                    planetRot,
                                    minMercatorLon,
                                    maxMercatorLon,
                                    latLonMult,
                                    latLonMult,
                                    northIsYMinus,
                                    transverseMercatorMeridian
                                )
                             )
                            .OfType<ProjectedGpsEntry>()
                            .ToList()
                    )
                ];
        }
        else
        {
            entsByFace[CubeFace.Mercator] =
                [.. gpsentlists
                    .Select(glist =>
                        glist
                            .Select(g =>
                                g.ProjectMercator(
                                    1024,
                                    planetPos,
                                    planetRot,
                                    minMercatorLon,
                                    maxMercatorLon,
                                    latLonMult,
                                    latLonMult,
                                    northIsYMinus
                                )
                             )
                            .OfType<ProjectedGpsEntry>()
                            .ToList()
                    )
                ];
        }

        return entsByFace;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static (CubeFace face, Vector3D projected) Project(Vector3D coords, int mult, int maxval, bool rotate45)
    {
        if (coords.Length < maxval / mult)
        {
            return (CubeFace.None, Vector3D.NaN);
        }

        if (rotate45)
        {
            var invsqrt2 = Math.Sqrt(0.5);
            coords = new Vector3D((coords.X + coords.Z) * invsqrt2, coords.Y, (coords.Z - coords.X) * invsqrt2);
        }

        var xzmax = Math.Max(Math.Abs(coords.X), Math.Abs(coords.Z));
        CubeFace face;
        double v;
        double x;
        double y;

        if (coords.Y > xzmax)
        {
            face = CubeFace.Up;
            v = coords.Y;
            x = -coords.X;
            y = -coords.Z;
        }
        else if (coords.Y < -xzmax)
        {
            face = CubeFace.Down;
            v = -coords.Y;
            x = coords.X;
            y = -coords.Z;
        }
        else if (Math.Abs(coords.X) > Math.Abs(coords.Z))
        {
            if (coords.X > 0)
            {
                face = CubeFace.Left;
                v = coords.X;
                x = -coords.Z;
                y = -coords.Y;
            }
            else
            {
                face = CubeFace.Right;
                v = -coords.X;
                x = coords.Z;
                y = -coords.Y;
            }
        }
        else
        {
            if (coords.Z > 0)
            {
                face = CubeFace.Back;
                v = coords.Z;
                x = coords.X;
                y = -coords.Y;
            }
            else
            {
                face = CubeFace.Front;
                v = -coords.Z;
                x = -coords.X;
                y = -coords.Y;
            }
        }

        double div = mult / v;
        x *= div;
        y *= div;

        if (Math.Abs(x) > mult)
        {
            double mult2 = mult / Math.Abs(x);
            x = mult * (2 - mult2) * Math.Sign(x);
            y *= mult2;
        }

        if (Math.Abs(y) > mult)
        {
            double mult2 = mult / Math.Abs(y);
            x *= mult2;
            y = mult * (2 - mult2) * Math.Sign(y);
        }

        return (face, new Vector3D(x, y, mult));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector3D ProjectFace(CubeFace face, double x, double y, int mult)
    {
        return face switch
        {
            CubeFace.Up => new Vector3D(-x, mult, -y),
            CubeFace.Down => new Vector3D(x, -mult, -y),
            CubeFace.Left => new Vector3D(mult, -y, -x),
            CubeFace.Right => new Vector3D(-mult, -y, x),
            CubeFace.Front => new Vector3D(-x, -y, -mult),
            CubeFace.Back => new Vector3D(x, -y, mult),
            _ => throw new InvalidOperationException(),
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Dictionary<string, Map> RotateMap45(Dictionary<string, Map> maps)
    {
        int w = maps["front"].Heights.Length - 2;
        int mult = w / 2;
        var projected = new Dictionary<string, Map>();

        foreach (var facename in maps.Keys)
        {
            var face = GetFace(facename);
            var map = new Map
            {
                Heights = new ushort[w + 2][],
                Materials = new MapMaterial[w + 2][],
                Name = facename,
                Face = face
            };

            map.Heights[0] = new ushort[w + 2];
            map.Heights[w + 1] = new ushort[w + 2];
            map.Materials[0] = new MapMaterial[w + 2];
            map.Materials[w + 1] = new MapMaterial[w + 2];

            for (int i = 0; i < w; i++)
            {
                var hrow = map.Heights[i + 1] = new ushort[w + 2];
                var mrow = map.Materials[i + 1] = new MapMaterial[w + 2];

                for (int j = 0; j < w; j++)
                {
                    var point = ProjectFace(face, j + 0.5 - mult, i + 0.5 - mult, mult);
                    var (pface, ppoint) = Project(point, mult, mult, true);
                    var x = ppoint.X + mult + 0.5;
                    var xi = (int)x;
                    var xf = x - xi;
                    var y = ppoint.Y + mult + 0.5;
                    var yi = (int)y;
                    var yf = y - yi;
                    var pmap = maps[pface.ToString().ToLower()];
                    var hgt = (pmap.Heights[yi + 0][xi + 0] * (1 - xf) + pmap.Heights[yi + 0][xi + 1] * xf) * (1 - yf)
                            + (pmap.Heights[yi + 1][xi + 0] * (1 - xf) + pmap.Heights[yi + 1][xi + 1] * xf) * yf;
                    var mat = pmap.Materials[(int)(x + 0.5)][(int)(y + 0.5)];
                    hrow[j + 1] = (ushort)hgt;
                    mrow[j + 1] = mat;
                }
            }

            projected[facename] = map;
        }

        return projected;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void CopyMapEdges(Dictionary<string, Map> maps)
    {
        int w = maps["front"].Heights.Length - 2;

        maps["front"].SetEdge(0, 1, 0, 1, maps["left"], w, 1, 0, 1);
        maps["left"].SetEdge(w + 1, 1, 0, 1, maps["front"], 1, 1, 0, 1);
        maps["left"].SetEdge(0, 1, 0, 1, maps["back"], w, 1, 0, 1);
        maps["back"].SetEdge(w + 1, 1, 0, 1, maps["left"], 1, 1, 0, 1);
        maps["back"].SetEdge(0, 1, 0, 1, maps["right"], w, 1, 0, 1);
        maps["right"].SetEdge(w + 1, 1, 0, 1, maps["back"], 1, 1, 0, 1);
        maps["right"].SetEdge(0, 1, 0, 1, maps["front"], w, 1, 0, 1);
        maps["front"].SetEdge(w + 1, 1, 0, 1, maps["right"], 1, 1, 0, 1);
        maps["up"].SetEdge(1, w + 1, 1, 0, maps["front"], 1, 1, 1, 0);
        maps["up"].SetEdge(0, 1, 0, 1, maps["left"], 1, 1, 1, 0);
        maps["up"].SetEdge(w, 0, -1, 0, maps["back"], 1, 1, 1, 0);
        maps["up"].SetEdge(w + 1, w, 0, -1, maps["right"], 1, 1, 1, 0);
        maps["front"].SetEdge(1, 0, 1, 0, maps["up"], 1, w, 1, 0);
        maps["left"].SetEdge(1, 0, 1, 0, maps["up"], 1, 1, 0, 1);
        maps["back"].SetEdge(1, 0, 1, 0, maps["up"], w, 1, -1, 0);
        maps["right"].SetEdge(1, 0, 1, 0, maps["up"], w, w, 0, -1);
        maps["down"].SetEdge(1, 0, 1, 0, maps["back"], 1, w, 1, 0);
        maps["down"].SetEdge(0, w, 0, -1, maps["right"], 1, w, 1, 0);
        maps["down"].SetEdge(w, w + 1, -1, 0, maps["front"], 1, w, 1, 0);
        maps["down"].SetEdge(w + 1, 1, 0, 1, maps["left"], 1, w, 1, 0);
        maps["back"].SetEdge(1, w + 1, 1, 0, maps["down"], 1, 1, 1, 0);
        maps["right"].SetEdge(1, w + 1, 1, 0, maps["down"], 1, w, 0, -1);
        maps["front"].SetEdge(1, w + 1, 1, 0, maps["down"], w, w, -1, 0);
        maps["left"].SetEdge(1, w + 1, 1, 0, maps["down"], w, 1, 0, 1);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3D Project(Vector3D coords, int mult, int maxval, CubeFace face, bool rotate45)
    {
        if (rotate45)
        {
            var invsqrt2 = Math.Sqrt(0.5);
            coords = new Vector3D((coords.X - coords.Z) * invsqrt2, coords.Y, (coords.Z + coords.X) * invsqrt2);
        }

        double v = 0;
        double x = 0;
        double y = 0;

        switch (face)
        {
            case CubeFace.Up:
                v = coords.Y;
                x = -coords.X;
                y = -coords.Z;
                break;
            case CubeFace.Down:
                v = -coords.Y;
                x = coords.X;
                y = -coords.Z;
                break;
            case CubeFace.Left:
                v = coords.X;
                x = -coords.Z;
                y = -coords.Y;
                break;
            case CubeFace.Right:
                v = -coords.X;
                x = coords.Z;
                y = -coords.Y;
                break;
            case CubeFace.Front:
                v = -coords.Z;
                x = -coords.X;
                y = -coords.Y;
                break;
            case CubeFace.Back:
                v = coords.Z;
                x = coords.X;
                y = -coords.Y;
                break;
        }

        if (v > maxval / mult)
        {
            double div = mult / v;
            x *= div;
            y *= div;

            if (Math.Abs(x) > mult)
            {
                double mult2 = mult / Math.Abs(x);
                x = mult * (2 - mult2) * Math.Sign(x);
                y *= mult2;
            }

            if (Math.Abs(y) > mult)
            {
                double mult2 = mult / Math.Abs(y);
                x *= mult2;
                y = mult * (2 - mult2) * Math.Sign(y);
            }

            return new Vector3D(x, y, mult);
        }
        else
        {
            return Vector3D.NaN;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3D ProjectMercator(
            int mult,
            Vector3D coords,
            double minMercatorLon,
            double maxMercatorLon,
            double latMult,
            double lonMult,
            bool northIsYMinus
        )
    {
        if (coords.X == 0 && coords.Z == 0)
        {
            return Vector3D.NaN;
        }

        var y = coords.Y / Math.Sqrt(coords.X * coords.X + coords.Z * coords.Z);
        var lon = Math.Atan2(-coords.X, coords.Z) - (minMercatorLon + maxMercatorLon) / 2;

        if (northIsYMinus)
        {
            lon = -lon;
            y = -y;
        }

        while (lon < -Math.PI)
        {
            lon += Math.PI * 2;
        }

        while (lon >= Math.PI)
        {
            lon -= Math.PI * 2;
        }

        return new Vector3D(lon * lonMult, y * latMult, mult);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3D ProjectTransverseMercator(
            int mult,
            Vector3D coords,
            double minMercatorLon,
            double maxMercatorLon,
            double latMult,
            double lonMult,
            bool northIsYMinus,
            double transverseMercatorMeridian
        )
    {
        var x = coords.X * Math.Cos(transverseMercatorMeridian) + coords.Z * Math.Sin(transverseMercatorMeridian);
        var z = coords.X * Math.Sin(transverseMercatorMeridian) - coords.Z * Math.Cos(transverseMercatorMeridian);

        if (coords.Y == 0 && z == 0)
        {
            return Vector3D.NaN;
        }

        var lat = Math.Atan2(coords.Y, z) - (minMercatorLon + maxMercatorLon) / 2;
        var y = x / Math.Sqrt(coords.Y * coords.Y + z * z);

        if (northIsYMinus)
        {
            lat = -lat;
            y = -y;
        }

        while (lat < -Math.PI)
        {
            lat += Math.PI * 2;
        }

        while (lat >= Math.PI)
        {
            lat -= Math.PI * 2;
        }

        return new Vector3D(y * lonMult, lat * latMult, mult);
    }

    private static IDrawable CreateMercatorContourMap(Dictionary<string, Map> maps, SEMapOptions options, IDrawableFactory drawableFactory)
    {
        var map = Map.CreateMercatorMap(maps, options.MinMercatorLongitude, options.MaxMercatorLongitude, options.NorthIsYMinus, options.TransverseMercator, options.TransverseMercatorMeridian);
        return map.CreateContourMap(options, drawableFactory);
    }

    public static Dictionary<CubeFace, IDrawable> GetContourMaps(
            SEMapOptions options,
            IDrawableFactory drawableFactory,
            ILogger logger
        )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(options.PlanetDirectory, nameof(options.PlanetDirectory));

        var planetdir = options.PlanetDirectory;
        var maps = Faces.ToDictionary(f => f, f => Map.Load(planetdir, f, drawableFactory, logger));

        if (options.Rotate45)
        {
            CopyMapEdges(maps);
            maps = RotateMap45(maps);
        }

        CopyMapEdges(maps);

        Dictionary<CubeFace, IDrawable> contourmaps = [];

        foreach (var map in maps)
        {
            logger.LogDebug("Creating contour map for {Face}", map.Key);
            contourmaps[GetFace(map.Key)] = map.Value.CreateContourMap(options, drawableFactory);
            logger.LogDebug("Finished creating contour map for {Face}", map.Key);
        }

        logger.LogDebug("Creating Mercator contour map");
        contourmaps[CubeFace.Mercator] = CreateMercatorContourMap(maps, options, drawableFactory);
        logger.LogDebug("Finished creating Mercator contour map");

        return contourmaps;
    }

    public static IDrawable CreateTileMap(
            Dictionary<CubeFace, IDrawable> maps,
            CubeFace[][] tiles,
            Dictionary<CubeFace, Bounds> mapbounds,
            bool cropmap,
            bool croptexture,
            int texturesize,
            IDrawableFactory drawableFactory
        )
    {
        maps = maps.ToDictionary();
        maps.Remove(CubeFace.Mercator);

        var tilewidth = maps.Values.Max(v => v.Width);
        var tileheight = maps.Values.Max(v => v.Height);
        var xtiles = tiles.Max(t => t.Length);
        var ytiles = tiles.Length;
        var bounds = new Bounds(new System.Drawing.RectangleF(0, 0, tilewidth * xtiles, tileheight * ytiles));
        var margin = 64;

        for (int y = 0; y < tiles.Length; y++)
        {
            var tilestrip = tiles[y];
            for (int x = 0; x < tilestrip.Length; x++)
            {
                var tile = tilestrip[x];

                if (mapbounds.TryGetValue(tile, out var tilebounds) && tilebounds.IsValid)
                {
                    bounds.AddRectangle(tilebounds.GetBounds(), new System.Drawing.PointF(x * tilewidth, y * tileheight));
                }
            }
        }

        var boundsrect = new System.Drawing.Rectangle(0, 0, tilewidth * xtiles, tileheight * ytiles);

        if (cropmap && bounds.IsValid)
        {
            var rect = bounds.GetBounds();
            boundsrect = new System.Drawing.Rectangle((int)Math.Floor(rect.X - margin), (int)Math.Floor(rect.Y - margin), (int)Math.Ceiling(rect.Width + margin * 2), (int)Math.Ceiling(rect.Height + margin * 2));
        }
        else if (croptexture && bounds.IsValid)
        {
            var rect = bounds.GetBounds();
            var texwidth = (int)Math.Floor((rect.Width + texturesize - 1) / texturesize);
            var texheight = (int)Math.Floor((rect.Height + texturesize - 1) / texturesize);
            var xmargin = (int)Math.Floor((texwidth * texturesize - rect.Width) / 2);
            var ymargin = (int)Math.Floor((texheight * texturesize - rect.Height) / 2);
            boundsrect = new System.Drawing.Rectangle((int)Math.Floor(rect.X - xmargin), (int)Math.Floor(rect.Y - ymargin), texwidth * texturesize, texheight * texturesize);
        }

        var bmp = drawableFactory.CreateImage(boundsrect.Width, boundsrect.Height);

        bmp.Mutate(g =>
        {
            for (int y = 0; y < tiles.Length; y++)
            {
                var tilestrip = tiles[y];

                for (int x = 0; x < tilestrip.Length; x++)
                {
                    var tile = tilestrip[x];

                    if (maps.TryGetValue(tile, out var tilebmp))
                    {
                        g.DrawImage(tilebmp, new Point(tilewidth * x - boundsrect.X, tileheight * y - boundsrect.Y), 1.0f);
                    }
                }
            }
        });

        return bmp;
    }

    public static void SaveBitmap(IDrawable bmp, string filename, ILogger logger)
    {
        logger.LogDebug("Checking hash for {Filename}", filename);

        // Get image hash
        string? hash = null;
        bmp.ProcessPixelRows(p =>
        {
            using var sha256 = SHA256.Create();
            var rowData = ArrayPool<byte>.Shared.Rent(p.Width * Unsafe.SizeOf<PixelRgba32>());

            try
            {
                sha256.Initialize();

                for (int i = 0; i < p.Height; i++)
                {
                    p.ProcessRow(
                        rowIndex: i,
                        state: (sha256, rowData),
                        processor: static (i, row, state) =>
                        {
                            var (sha256, rowData) = state;
                            MemoryMarshal.AsBytes(row).CopyTo(rowData);
                            sha256.TransformBlock(rowData, 0, row.Length * Unsafe.SizeOf<PixelRgba32>(), null, 0);
                        }
                    );
                }

                sha256.TransformFinalBlock([], 0, 0);
                hash = Convert.ToHexString(sha256.Hash!);
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(rowData);
            }
        });

        if (File.Exists(filename + ".sha256"))
        {
            var oldhash = File.ReadAllText(filename + ".sha256").Trim();

            if (hash == oldhash)
            {
                logger.LogDebug("Skipping save of {Filename} (no changes)", filename);
                return;
            }
        }

        logger.LogDebug("Saving bitmap to {Filename} (hash: {Hash})", filename, hash);

        bmp.SavePng(filename + ".tmp");
        File.Move(filename + ".tmp", filename, true);

        File.WriteAllText(filename + ".sha256", hash ?? "");
    }

    public static void SaveTextures(IDrawable bmp, string basename, string extension, int texturesize, IDrawableFactory drawableFactory, ILogger logger)
    {
        for (int x = 0; x < bmp.Width / texturesize; x++)
        {
            for (int y = 0; y < bmp.Height / texturesize; y++)
            {
                var filename = $"{basename}+{x + 1}+{y + 1}.{extension}";

                using var texbmp = drawableFactory.CreateImage(texturesize, texturesize);

                texbmp.Mutate(g =>
                {
                    var srcrect = new Rectangle(x * texturesize, y * texturesize, texturesize, texturesize);
                    g.DrawImage(bmp, srcrect, opacity: 1.0f);
                });

                SaveBitmap(texbmp, filename, logger);
            }
        }
    }

    public static void SaveMaps(
            Dictionary<CubeFace, IDrawable> contourmaps,
            Dictionary<CubeFace, List<List<ProjectedGpsEntry>>> gpsentlists,
            SEMapOptions opts,
            string[] segments,
            string outdir,
            string? endname,
            IDrawableFactory drawableFactory,
            ILogger logger
        )
    {
        Dictionary<CubeFace, IDrawable> maps = [];
        Dictionary<CubeFace, IDrawable> basemaps = [];
        Dictionary<CubeFace, IDrawable> ovlmaps = [];
        IDrawable? tilebmp = null;
        IDrawable? basetilebmp = null;
        IDrawable? ovltilebmp = null;

        try
        {
            var gpsbounds = new Dictionary<CubeFace, Bounds>();

            foreach (var kvp in contourmaps)
            {
                logger.LogDebug("Processing face {Face} for {OutDir}", kvp.Key, System.IO.Path.GetFileName(outdir));

                var bmp = kvp.Value.Clone();

                logger.LogDebug("Face {Face} base map cloned for {OutDir}", kvp.Key, System.IO.Path.GetFileName(outdir));

                var basemap = bmp;
                basemaps[kvp.Key] = bmp;
                //bmp.RotateFlip(opts.FaceRotations[kvp.Key]);
                var mapbounds = new Bounds(new System.Drawing.RectangleF(0, 0, bmp.Width, bmp.Height));

                var gridDrawOps = new List<(DrawingOps.IDrawingOp Op, bool IncludeInBounds, object? Info)>();

                var griddrawer = new MapDrawer(bmp.Width, bmp.Height, gridDrawOps, [], opts.FaceRotations[kvp.Key], kvp.Key, segments, opts);
                logger.LogDebug("Face {Face} map drawer opened for {OutDir}", kvp.Key, System.IO.Path.GetFileName(outdir));
                griddrawer.AddEdges();
                logger.LogDebug("Face {Face} edges drawn for {OutDir}", kvp.Key, System.IO.Path.GetFileName(outdir));
                griddrawer.AddLatLonLines();
                logger.LogDebug("Face {Face} lat/lon lines drawn for {OutDir}", kvp.Key, System.IO.Path.GetFileName(outdir));
                griddrawer.Draw(bmp);

                logger.LogDebug("Face {Face}: {GridDrawOpsCount} grid draw ops for {OutDir}", kvp.Key, gridDrawOps.Count, System.IO.Path.GetFileName(outdir));

                var ovlbmp = drawableFactory.CreateImage(bmp.Width, bmp.Height);
                ovlmaps[kvp.Key] = ovlbmp;
                logger.LogDebug("Face {Face} overlay map created for {OutDir}", kvp.Key, System.IO.Path.GetFileName(outdir));

                var ovlDrawOps = new List<(DrawingOps.IDrawingOp Op, bool IncludeInBounds, object? Info)>();
                var drawers = new List<MapDrawer>();

                foreach (var gpsents in gpsentlists[kvp.Key].OrderBy(e => e.FirstOrDefault()?.IsPlayer))
                {
                    if (gpsents.Count >= 2)
                    {
                        var drawer = new MapDrawer(ovlbmp.Width, ovlbmp.Height, ovlDrawOps, gpsents, opts.FaceRotations[kvp.Key], kvp.Key, segments, opts);
                        drawers.Add(drawer);
                        drawer.AddLatLonLines();
                    }
                }

                var textpaths = new List<(DrawingOps.IDrawingOp Filled, DrawingOps.IStrokedDrawingOp Outline, string Text)>();

                foreach (var drawer in drawers)
                {
                    textpaths.AddRange(drawer.GetPOITextPaths(drawableFactory));
                }

                foreach (var (_, outline, text) in textpaths)
                {
                    ovlDrawOps.Add((
                        outline,
                        false,
                        new
                        {
                            Type = "text_outline",
                            Text = text
                        }
                    ));
                }

                foreach (var drawer in drawers)
                {
                    drawer.AddPOIs();
                }

                foreach (var drawer in drawers)
                {
                    drawer.AddPath();
                }

                foreach (var (filled, outline, text) in textpaths)
                {
                    ovlDrawOps.Add((
                        filled,
                        false,
                        new
                        {
                            Type = "text_fill",
                            Text = text
                        }
                    ));

                    if (!opts.CropEnd)
                    {
                        var bounds = outline.GetBounds();

                        if (bounds.Left < bmp.Width && bounds.Right >= 0 && bounds.Top < bmp.Height && bounds.Bottom >= 0)
                        {
                            mapbounds.AddRectangle(bounds);
                        }
                    }
                }

                logger.LogDebug("Face {Face}: {OverlayDrawOpsCount} overlay draw ops for {OutDir}", kvp.Key, ovlDrawOps.Count, System.IO.Path.GetFileName(outdir));

                ovlbmp.Draw(ovlDrawOps.Select(e => e.Op));

                bmp = bmp.Clone(p => p.DrawImage(ovlbmp));
                maps[kvp.Key] = bmp;
                logger.LogDebug("Face {Face} map cloned and overlayed for {OutDir}", kvp.Key, System.IO.Path.GetFileName(outdir));

                if (!opts.CropEnd)
                {
                    if (MapDrawer.GetBounds(ovlDrawOps, new System.Drawing.RectangleF(0, 0, ovlbmp.Width, ovlbmp.Height)) is System.Drawing.RectangleF bounds)
                    {
                        mapbounds.AddRectangle(bounds);
                    }
                }

                if (opts.CropEnd)
                {
                    var endgps = gpsentlists[kvp.Key].Select(e => e.FirstOrDefault(g => g.Name == endname)).FirstOrDefault();

                    if (endgps != null)
                    {
                        endgps = endgps.RotateFlip2D(opts.FaceRotations[kvp.Key]);
                        var x = (float)(endgps.X + bmp.Width / 2);
                        var y = (float)(endgps.Y + bmp.Height / 2);

                        if (x >= 0 && x < bmp.Width && y >= 0 && y < bmp.Height)
                        {
                            mapbounds.AddRectangle(x - 1, y - 1, 2, 2);
                        }
                    }
                }

                mapbounds.Clamp(0, 0, bmp.Width, bmp.Height);

                gpsbounds[kvp.Key] = mapbounds;

                if (!opts.CropEnd && !opts.NoMergedTextures)
                {
                    SaveBitmap(bmp, System.IO.Path.Combine(outdir, kvp.Key.ToString() + ".png"), logger);
                    logger.LogDebug("Face {Face} map saved for {OutDir}", kvp.Key, System.IO.Path.GetFileName(outdir));
                }

                if (opts.CropEnd && opts.EndMercator && kvp.Key == CubeFace.Mercator)
                {
                    var endgps = gpsentlists[kvp.Key].Select(e => e.FirstOrDefault(g => g.Name == endname)).FirstOrDefault();

                    if (endgps != null)
                    {
                        var x = (float)(endgps.X + bmp.Width / 2);
                        var y = (float)(endgps.Y + bmp.Height / 2);

                        if (x >= 0 && x < bmp.Width && y >= 0 && y < bmp.Height)
                        {
                            var clip = new Rectangle((int)(x - opts.EndTextureSize / 2), (int)(y - opts.EndTextureSize / 2), opts.EndTextureSize, opts.EndTextureSize);
                            using var endbmp = drawableFactory.CreateImage(opts.EndTextureSize, opts.EndTextureSize);
                            endbmp.Mutate(p => p.DrawImage(bmp, clip));

                            SaveBitmap(endbmp, System.IO.Path.Combine(outdir, "endmap.png"), logger);
                            logger.LogDebug("End map saved for {OutDir}", System.IO.Path.GetFileName(outdir));
                        }
                    }
                }

                if (opts.SaveSvg)
                {
                    logger.LogInformation("Saving SVG overlay map for {Face} to {SvgPath}", kvp.Key, System.IO.Path.Combine(outdir, kvp.Key.ToString() + "_overlay.svg"));

                    var svg = new Svg.SvgDocument
                    {
                        ViewBox = new Svg.SvgViewBox(0, 0, bmp.Width, bmp.Height),
                        Width = new Svg.SvgUnit(Svg.SvgUnitType.Inch, bmp.Width / 72.0f),
                        Height = new Svg.SvgUnit(Svg.SvgUnitType.Inch, bmp.Height / 72.0f),
                    };

                    Svg.SvgElement? prevNode = null;

                    foreach (var op in ovlDrawOps)
                    {
                        if (prevNode is null || !op.Op.TryAppendToSvgPath(prevNode))
                        {
                            if (prevNode is not null)
                            {
                                svg.Children.Add(prevNode);
                            }

                            prevNode = op.Op.ToSvg();
                        }
                    }

                    if (prevNode is not null)
                    {
                        svg.Children.Add(prevNode);
                    }

                    svg.Write(Path.Combine(outdir, kvp.Key.ToString() + "_overlay.svg"));

                    logger.LogDebug("Face {Face} overlay map saved as SVG to {SvgPath}", kvp.Key, System.IO.Path.Combine(outdir, kvp.Key.ToString() + "_overlay.svg"));
                }

                SaveBitmap(ovlbmp, System.IO.Path.Combine(outdir, kvp.Key.ToString() + "_overlay.png"), logger);
                logger.LogDebug("Face {Face} overlay map saved for {OutDir}", kvp.Key, System.IO.Path.GetFileName(outdir));
            }

            ovltilebmp = CreateTileMap(
                ovlmaps,
                opts.TileFaces,
                gpsbounds,
                false,
                false,
                segments.Length != 1 ? opts.FullMapTextureSize : opts.EpisodeTextureSize,
                drawableFactory
            );

            SaveBitmap(ovltilebmp, System.IO.Path.Combine(outdir, "tilemap_overlay.png"), logger);
            logger.LogDebug("Tile overlay map saved for {OutDir}", System.IO.Path.GetFileName(outdir));

            basetilebmp = CreateTileMap(
                basemaps,
                opts.TileFaces,
                gpsbounds,
                false,
                false,
                segments.Length != 1 ? opts.FullMapTextureSize : opts.EpisodeTextureSize,
                drawableFactory
            );

            SaveBitmap(basetilebmp, System.IO.Path.Combine(outdir, "tilemap_base.png"), logger);
            logger.LogDebug("Tile base map saved for {OutDir}", System.IO.Path.GetFileName(outdir));

            if (opts.CropEnd && !opts.EndMercator)
            {
                tilebmp = CreateTileMap(
                    maps,
                    opts.TileFaces,
                    gpsbounds,
                    false,
                    opts.CropTexture,
                    opts.EndTextureSize,
                    drawableFactory
                );

                SaveBitmap(tilebmp, System.IO.Path.Combine(outdir, "endmap.png"), logger);
                logger.LogDebug("End map saved for {OutDir}", System.IO.Path.GetFileName(outdir));
            }

            if (!opts.CropEnd && !opts.NoMergedTextures)
            {
                tilebmp = CreateTileMap(
                    maps,
                    opts.TileFaces,
                    gpsbounds,
                    opts.CropTileMap,
                    opts.CropTexture,
                    segments.Length != 1 ? opts.FullMapTextureSize : opts.EpisodeTextureSize,
                    drawableFactory
                );

                SaveBitmap(tilebmp, System.IO.Path.Combine(outdir, "tilemap.png"), logger);
                logger.LogDebug("Tile map saved for {OutDir}", System.IO.Path.GetFileName(outdir));

                if (opts.CropTexture)
                {
                    SaveTextures(
                        tilebmp,
                        System.IO.Path.Combine(outdir, "texture"),
                        "png",
                        segments.Length != 1 ? opts.FullMapTextureSize : opts.EpisodeTextureSize,
                        drawableFactory,
                        logger
                    );

                    logger.LogDebug("Textures saved for {OutDir}", System.IO.Path.GetFileName(outdir));
                }
            }
        }
        finally
        {
            tilebmp?.Dispose();
            basetilebmp?.Dispose();
            ovltilebmp?.Dispose();

            foreach (var kvp in maps)
            {
                kvp.Value.Dispose();
            }

            foreach (var kvp in basemaps)
            {
                kvp.Value.Dispose();
            }

            foreach (var kvp in ovlmaps)
            {
                kvp.Value.Dispose();
            }
        }
    }

    public static void SaveBaseMaps(Dictionary<CubeFace, IDrawable> contourmaps, string outdir, ILogger logger)
    {
        foreach (var kvp in contourmaps)
        {
            using var bmp = kvp.Value.Clone();
            SaveBitmap(bmp, System.IO.Path.Combine(outdir, kvp.Key.ToString() + "_base.png"), logger);
            logger.LogDebug("Face {Face} base map saved for {OutDir}", kvp.Key, System.IO.Path.GetFileName(outdir));
        }
    }

    [GeneratedRegex(@"^P\d\d\w?\.\d\d\.\d\d\.\d\d")]
    private static partial Regex GetNameRE();
}
