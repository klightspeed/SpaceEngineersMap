using MathNet.Spatial.Euclidean;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace SpaceEngineersMap;

partial class Program
{
    static readonly Regex _chapterRE = GetChapterRE();

    static (string name, string[] prefixes)[] GetSegmentPrefixes(Dictionary<CubeFace, List<List<ProjectedGpsEntry>>> gpsentries, string[] chapterparts)
    {
        var entries = gpsentries.Values.SelectMany(l1 => l1.SelectMany(l2 => l2)).ToList();
        string[] segments = [.. entries.Select(e => e.StartPart).Concat(entries.Select(e => e.EndPart)).OfType<string>().Distinct()];

        List<(string name, string[] prefixes)> prefixlists =
        [
            ("", Array.Empty<string>()), .. segments.Select(e => (e, new string[] { e }))
        ];

        foreach (string chapter in chapterparts)
        {
            if (_chapterRE.Match(chapter) is Match match && match.Success)
            {
                prefixlists.Add((chapter, segments.Where(e => e.CompareTo($"P{match.Groups[1].Value}") >= 0 && e.CompareTo($"P{match.Groups[2].Value}") <= 0).ToArray()));
            }
        }

        return [.. prefixlists];
    }

    static void ShowHelp()
    {
        Console.WriteLine("Usage: SpaceEngineersMap {options} [savedirectory]");
        Console.WriteLine("");
        Console.WriteLine("Options:");
        Console.WriteLine("--savedir <directory>");
        Console.WriteLine("    Saved Game Directory Path");
        Console.WriteLine("    Default: working directory");
        Console.WriteLine("--contentdir <path>");
        Console.WriteLine("    Path to Space Engineers content directory");
        Console.WriteLine("    Required");
        Console.WriteLine("--outdir <path>");
        Console.WriteLine("    Directory in which to output maps");
        Console.WriteLine("    Default: working directory");
        Console.WriteLine("--rotate <map>:{cw|ccw|90|180|270}");
        Console.WriteLine("    Rotate maps selected direction (clockwise (90) / counter-clockwise (270) / 180 degrees)");
        Console.WriteLine("    Affects text draw rotation");
        Console.WriteLine("    Defaults: up:90 down:270 left:180 front:180 right:180 back:180");
        Console.WriteLine("--tile <topleft>[:<right>[:...]][,<down>[:...][,...]]");
        Console.WriteLine("    Tile map top to bottom, left to right");
        Console.WriteLine("    Use blank ('') to signify an empty tile");
        Console.WriteLine("    Default: :down::,back:right:front:left,:up::");
        Console.WriteLine("--crop");
        Console.WriteLine("    Crop map to visited area, with padding");
        Console.WriteLine("--croptexture");
        Console.WriteLine("    Crop map to visited area, padded to texture size");
        Console.WriteLine("--texturesize <size>");
        Console.WriteLine("    Set episode map texture size");
        Console.WriteLine("--fullmaptexturesize <size>");
        Console.WriteLine("    Set full map texture size");
        Console.WriteLine("--cropend");
        Console.WriteLine("    Export only the area around the end position");
        Console.WriteLine("--endsize");
        Console.WriteLine("    Size of the exported end area");
        Console.WriteLine("--onsave");
        Console.WriteLine("    Wait for the save game to be updated, and loop while the game is running");
        Console.WriteLine();
    }

    static void SavePOIList(Dictionary<CubeFace, List<List<ProjectedGpsEntry>>> gpsentlists, string[] segments, string segdir, Vector3D planetPos)
    {
        var gpsents =
            gpsentlists
                .Values
                .SelectMany(e => e)
                .SelectMany(e => e)
                .Select(e => (e.Name, e.Description))
                .OrderBy(e => e.Name)
                .Distinct()
                .ToList();

        double distance = GetTravelDistance(gpsentlists, segments);
        double flightdistance = GetFlyingDistance(gpsentlists, segments);
        double distoverground = GetDistanceOverGround(gpsentlists, segments, planetPos);
        double elevchange = GetElevationChange(gpsentlists, segments, planetPos);

        using (var logfile = File.Open(Path.Combine(segdir, "Stats.txt"), FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read))
        {
            using var logwriter = new StreamWriter(logfile);
            logwriter.WriteLine($"Distance travelled: {distance / 1000:0.00}km");
            logwriter.WriteLine($"Distance over ground: {distoverground / 1000:0.00}km");
            logwriter.WriteLine($"Elevation change: {elevchange / 1000:0.00}km");
            logwriter.WriteLine($"Distance flying: {flightdistance / 1000:0.00}km");
        }

        using (var logfile = File.Open(Path.Combine(segdir, "POIs.txt"), FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read))
        {
            using var logwriter = new StreamWriter(logfile);
            logwriter.WriteLine($"Distance travelled: {distance / 1000:0.00}km");
            logwriter.WriteLine($"Distance over ground: {distoverground / 1000:0.00}km");
            logwriter.WriteLine($"Elevation change: {elevchange / 1000:0.00}km");
            logwriter.WriteLine($"Distance flying: {flightdistance / 1000:0.00}km");

            foreach (var (name, desc) in gpsents)
            {
                if (!string.IsNullOrWhiteSpace(desc) && desc != "Current position")
                {
                    if (segments.Length == 0 || segments.Any(p => name.StartsWith(p) || name.Contains("-" + p)))
                    {
                        bool hidepart1 = segments.Length != 0 && !segments.Any(name.StartsWith);
                        bool hidepart2 = segments.Length != 0 && !segments.Any(p => name.Contains("-" + p));
                        string timestamp = name.TrimEnd('%', '=', '@', '$', '^');
                        string description = desc;

                        if (description.StartsWith("[Bot]"))
                        {
                            description = description[5..].TrimStart();
                        }

                        string[] cmdarg = description.Split([' '], 2);

                        if (cmdarg.Length == 2)
                        {
                            string[] sections = [.. cmdarg[1].Split([" / ", "\n----\n"], StringSplitOptions.None).Select(e => e.Trim())];

                            if (hidepart1 && !hidepart2 && sections.Length > 1)
                            {
                                sections = sections[1..];
                            }
                            else if (hidepart2 && !hidepart1)
                            {
                                sections = sections[0..1];
                            }

                            description = string.Join(" / ", sections).Replace("\n", " ").Replace("  ", " ");

                            logwriter.WriteLine($"[{timestamp}] {description}");
                        }
                    }
                }
            }
        }
    }

    static double GetDistance(GpsEntry left, GpsEntry right)
    {
        double dx = right.X - left.X;
        double dy = right.Y - left.Y;
        double dz = right.Z - left.Z;
        return Math.Sqrt((dx * dx) + (dy * dy) + (dz * dz));
    }

    static double GetDistanceOverGround(GpsEntry left, GpsEntry right, Vector3D planetPos)
    {
        double x1 = left.X - planetPos.X;
        double y1 = left.Y - planetPos.Y;
        double z1 = left.Z - planetPos.Z;
        double x2 = right.X - planetPos.X;
        double y2 = right.Y - planetPos.Y;
        double z2 = right.Z - planetPos.Z;
        double r1 = Math.Sqrt((x1 * x1) + (y1 * y1) + (z1 * z1));
        double r2 = Math.Sqrt((x2 * x2) + (y2 * y2) + (z2 * z2));
        double rm = (r1 + r2) / 2;
        double m1 = rm / r1;
        double m2 = rm / r2;
        double dx = (x2 * m2) - (x1 * m1);
        double dy = (y2 * m2) - (y1 * m1);
        double dz = (z2 * m2) - (z1 * m1);
        return Math.Sqrt((dx * dx) + (dy * dy) + (dz * dz));
    }

    static double GetElevationChange(GpsEntry left, GpsEntry right, Vector3D planetPos)
    {
        double x1 = left.X - planetPos.X;
        double y1 = left.Y - planetPos.Y;
        double z1 = left.Z - planetPos.Z;
        double x2 = right.X - planetPos.X;
        double y2 = right.Y - planetPos.Y;
        double z2 = right.Z - planetPos.Z;
        double r1 = Math.Sqrt((x1 * x1) + (y1 * y1) + (z1 * z1));
        double r2 = Math.Sqrt((x2 * x2) + (y2 * y2) + (z2 * z2));
        return Math.Abs(r2 - r1);
    }

    static double GetTravelDistance(Dictionary<CubeFace, List<List<ProjectedGpsEntry>>> gpsentlists, string[] segments)
    {
        var gpsents =
            gpsentlists
                .Values
                .SelectMany(e => e)
                .SelectMany(e => e)
                .Select(e => e.OriginalEntry)
                .Where(e =>
                    e.IsPlayer == true
                    && !e.Name.Contains('$')
                    && !e.Name.Contains('=')
                    && !e.Name.Contains('@')
                    && !e.Name.Contains('~')
                    && (segments.Length == 0 || segments.Any(p => e.StartPart == p || e.EndPart == p))
                )
                .OrderBy(e => e.Name)
                .Distinct()
                .ToList();

        double distance = 0.0;

        if (gpsents.FirstOrDefault() is { } lastentry)
        {
            for (int i = 1; i < gpsents.Count; i++)
            {
                var entry = gpsents[i];

                if (!entry.Name.Contains('^'))
                {
                    distance += GetDistance(lastentry, entry);
                }

                lastentry = entry;
            }
        }

        return distance;
    }

    static double GetFlyingDistance(Dictionary<CubeFace, List<List<ProjectedGpsEntry>>> gpsentlists, string[] segments)
    {
        var gpsents =
            gpsentlists
                .Values
                .SelectMany(e => e)
                .SelectMany(e => e)
                .Select(e => e.OriginalEntry)
                .Where(e =>
                    e.IsPlayer == true
                    && !e.Name.Contains('$')
                    && !e.Name.Contains('=')
                    && !e.Name.Contains('@')
                    && (segments.Length == 0 || segments.Any(p => e.StartPart == p || e.EndPart == p))
                )
                .OrderBy(e => e.Name)
                .Distinct()
                .ToList();

        double distance = 0.0;

        if (gpsents.FirstOrDefault() is { } lastentry)
        {
            for (int i = 1; i < gpsents.Count; i++)
            {
                var entry = gpsents[i];

                if (entry.Name.Contains('~'))
                {
                    distance += GetDistance(lastentry, entry);
                }
                
                lastentry = entry;
            }
        }

        return distance;
    }

    static double GetDistanceOverGround(Dictionary<CubeFace, List<List<ProjectedGpsEntry>>> gpsentlists, string[] segments, Vector3D planetPos)
    {
        var gpsents =
            gpsentlists
                .Values
                .SelectMany(e => e)
                .SelectMany(e => e)
                .Select(e => e.OriginalEntry)
                .Where(e =>
                    e.IsPlayer == true
                    && !e.Name.Contains('$')
                    && !e.Name.Contains('=')
                    && !e.Name.Contains('@')
                    && !e.Name.Contains('~')
                    && (segments.Length == 0 || segments.Any(p => e.StartPart == p || e.EndPart == p))
                )
                .OrderBy(e => e.Name)
                .Distinct()
                .ToList();

        double distance = 0.0;

        if (gpsents.FirstOrDefault() is { } lastentry)
        {
            for (int i = 1; i < gpsents.Count; i++)
            {
                var entry = gpsents[i];

                if (!entry.Name.Contains('^'))
                {
                    distance += GetDistanceOverGround(lastentry, entry, planetPos);
                }

                lastentry = entry;
            }
        }

        return distance;
    }

    static double GetElevationChange(Dictionary<CubeFace, List<List<ProjectedGpsEntry>>> gpsentlists, string[] segments, Vector3D planetPos)
    {
        var gpsents =
            gpsentlists
                .Values
                .SelectMany(e => e)
                .SelectMany(e => e)
                .Select(e => e.OriginalEntry)
                .Where(e =>
                    e.IsPlayer == true
                    && !e.Name.Contains('$')
                    && !e.Name.Contains('=')
                    && !e.Name.Contains('@')
                    && !e.Name.Contains('~')
                    && (segments.Length == 0 || segments.Any(p => e.StartPart == p || e.EndPart == p))
                )
                .OrderBy(e => e.Name)
                .Distinct()
                .ToList();

        double distance = 0.0;

        if (gpsents.FirstOrDefault() is { } lastentry)
        {
            for (int i = 1; i < gpsents.Count; i++)
            {
                var entry = gpsents[i];

                if (!entry.Name.Contains('^'))
                {
                    distance += GetElevationChange(lastentry, entry, planetPos);
                }

                lastentry = entry;
            }
        }

        return distance;
    }

    static bool WaitForSave(string path, ref DateTime filesavetime)
    {
        while (true)
        {
            var lastsave = File.GetLastWriteTimeUtc(Path.Combine(path, "Sandbox.sbc"));

            if (lastsave != filesavetime)
            {
                filesavetime = lastsave;
                return true;
            }

            var seprocesses = System.Diagnostics.Process.GetProcessesByName("SpaceEngineers");

            if (seprocesses.Length == 0)
            {
                return false;
            }

            System.Threading.Thread.Sleep(5000);
        }
    }

    static void Main(string[] args)
    {
        string envName = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
                      ?? (Debugger.IsAttached
                        ? Environments.Development
                        : Environments.Production);

        var builderOpts = new HostApplicationBuilderSettings
        {
            ApplicationName = "SpaceEngineersMap",
            ContentRootPath = Environment.CurrentDirectory,
            EnvironmentName = envName,
        };

        var builder = Host.CreateApplicationBuilder(builderOpts);

        try
        {
            builder.Services.AddOptions<SEMapOptions>()
                            .BindConfiguration("SEMapOptions")
                            .Configure(opts => SEMapOptions.FillFromArguments(opts, args))
                            .PostConfigure(opts => opts.PostConfigure());
            builder.Logging.AddFilter("Microsoft", LogLevel.Warning);
            builder.Logging.AddFilter("System", LogLevel.Warning);
            builder.Logging.AddFilter("SpaceEngineersMap.Program", LogLevel.Information);
            builder.Logging.AddFilter<Microsoft.Extensions.Logging.Debug.DebugLoggerProvider>("SpaceEngineersMap.Program", LogLevel.Debug);
        }
        catch (SEMapOptions.InvalidArgumentException ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            ShowHelp();
            return;
        }

        var host = builder.Build();
        var opts = host.Services.GetRequiredService<IOptions<SEMapOptions>>().Value;
        var logger = host.Services.GetRequiredService<ILogger<Program>>();

        if (opts.ShowHelp == true || opts.ContentDirectory == null)
        {
            ShowHelp();
            return;
        }

        opts.SaveDirectory ??= Environment.CurrentDirectory;
        opts.OutputDirectory ??= Environment.CurrentDirectory;

        if (!Directory.Exists(opts.OutputDirectory))
        {
            Directory.CreateDirectory(opts.OutputDirectory);
        }

        var drawableFactory = new ImageProcessing.SixLabors.DrawableFactory();

        logger.LogInformation("Creating contour maps");
        var contourmaps = MapUtils.GetContourMaps(opts, drawableFactory, logger);
        MapUtils.SaveBaseMaps(contourmaps, opts.OutputDirectory, logger);
        var filesavetime = File.GetLastWriteTimeUtc(Path.Combine(opts.SaveDirectory, "Sandbox.sbc"));

        do
        {
            logger.LogInformation("Getting GPS entries");
            var gpsentlists = MapUtils.GetGPSEntries(opts.SaveDirectory, opts.Rotate45, opts.PlanetPosition, opts.PlanetRotation, out string? endname, opts.MinMercatorLongitude, opts.MaxMercatorLongitude, opts.NorthIsYMinus, opts.TransverseMercator, opts.TransverseMercatorMeridian);
            var segments = GetSegmentPrefixes(gpsentlists, opts.ChapterParts);

            foreach (var (name, prefixes) in segments)
            {
                if (prefixes.Length == 0 || !opts.CropEnd)
                {
                    double distance = GetTravelDistance(gpsentlists, prefixes);
                    double distoverground = GetDistanceOverGround(gpsentlists, prefixes, opts.PlanetPosition);
                    double elevchange = GetElevationChange(gpsentlists, prefixes, opts.PlanetPosition);

                    logger.LogInformation(
                        "Processing segment {Segment} (Total {TotalDistance:0.00}km / Ground {GroundDistance:0.00}km / Elev {ElevationChange:0.00}km)",
                        name,
                        distance / 1000,
                        distoverground / 1000,
                        elevchange / 1000
                    );

                    string segdir = opts.OutputDirectory;

                    if (prefixes.Length != 0)
                    {
                        segdir = Path.Combine(segdir, name);
                    }

                    if (!Directory.Exists(segdir))
                    {
                        Directory.CreateDirectory(segdir);
                    }

                    MapUtils.SaveMaps(contourmaps, gpsentlists, opts, prefixes, segdir, endname, drawableFactory, logger);
                    SavePOIList(gpsentlists, prefixes, segdir, opts.PlanetPosition);
                }
            }

            logger.LogInformation("Done");

            if (!opts.OnSave)
            {
                break;
            }
        }
        while (WaitForSave(opts.SaveDirectory, ref filesavetime));

        logger.LogInformation("Exiting");
    }

    [GeneratedRegex(@"P(\d\d\w?)-(\d\d\w?)")]
    private static partial Regex GetChapterRE();
}
