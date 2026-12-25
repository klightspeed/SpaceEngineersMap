using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using SpaceEngineersMap.ImageProcessing;

namespace SpaceEngineersMap;

public static partial class TextDrawing
{
    public static readonly Dictionary<string, StringAttach> CommandAttachments = new()
    {
        ["^>"] = new StringAttach(Attach.Top, Align.BottomLeft),
        ["¯>"] = new StringAttach(Attach.Right, Align.TopLeft),
        ["->"] = new StringAttach(Attach.Right, Align.MiddleLeft),
        ["_>"] = new StringAttach(Attach.Right, Align.BottomLeft),
        ["v>"] = new StringAttach(Attach.Bottom, Align.TopLeft),
        ["<^"] = new StringAttach(Attach.Top, Align.BottomRight),
        ["<¯"] = new StringAttach(Attach.Left, Align.TopRight),
        ["<-"] = new StringAttach(Attach.Left, Align.MiddleRight),
        ["<_"] = new StringAttach(Attach.Left, Align.BottomRight),
        ["<v"] = new StringAttach(Attach.Bottom, Align.TopRight),
        ["^^"] = new StringAttach(Attach.Top, Align.BottomCentre),
        ["vv"] = new StringAttach(Attach.Bottom, Align.TopCentre),
        ["xx"] = new StringAttach(Attach.Center, Align.Center)
    };

    public static (List<(DrawingOps.IDrawingOp Filled, DrawingOps.IStrokedDrawingOp Outline)> Ops, string Text) GetTextPaths(
            string desc,
            PointF pos,
            string fontFamily,
            float fontSize,
            Color textbrush,
            ColourAndSize outlinepen,
            bool hidepart1,
            bool hidepart2,
            IDrawableFactory drawableFactory
        )
    {
        var lrmargin = 0;

        if (GetPipeSpacingRE().IsMatch(desc))
        {
            var split = desc.Split([' '], 2);
            lrmargin = split[0].Length;
            desc = split[1].TrimStart();
        }

        var cmdarg = desc.Split([' '], 2);
        var margin = 10;
        var linetomargin = 8;
        var linefrommargin = 5;

        if (CommandAttachments.TryGetValue(cmdarg[0], out var attach))
        {
            var spacewidth = drawableFactory.GetSpaceWidth(fontFamily, fontSize, attach);
            var lineheight = drawableFactory.GetLineHeight(fontFamily, fontSize, attach);
            var attachpos = new PointF(0, 0);
            var alignpoint = (PointF)attach.AlignPoint;

            var sections =
                cmdarg[1]
                    .Split([" / ", "\n----\n"], StringSplitOptions.None)
                    .Select(e =>
                        e.Trim(' ')
                         .Split(["  ", "\n"], StringSplitOptions.RemoveEmptyEntries)
                         .Select(l => l.Trim(' '))
                         .ToArray()
                    )
                    .ToArray();

            if (sections.Length == 2)
            {
                if (hidepart1 && !hidepart2)
                {
                    sections = [
                        [.. sections[0].TakeWhile(e => e == "|"), .. sections[1]]
                    ];
                }
                else if (hidepart2 && !hidepart1)
                {
                    sections = [
                        [.. sections[0], .. sections[1].Reverse().TakeWhile(e => e == "|").Reverse()]
                    ];
                }
            }

            var lines = sections.SelectMany(l => l).ToArray();
            var hrules = sections.Select(s => s.Length).ToArray();

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i] == "|")
                {
                    lines[i] = "";
                }
                else if (lines[i].StartsWith("| "))
                {
                    lines[i] = string.Concat("  ", lines[i].AsSpan(2));
                }
                else if (lines[i].EndsWith(" |"))
                {
                    lines[i] = string.Concat(lines[i].AsSpan(0, lines[i].Length - 2), "  ");
                }
            }

            attachpos.X -= lrmargin * (attach.AlignPoint.Width - 0.5f) * spacewidth * 2;

            if (lines.All(e => e == "" || e.StartsWith("  ") || e.EndsWith("  ")))
            {
                attachpos.X -= (attach.AlignPoint.Width - 0.5f) * spacewidth * 4;
                lines = [.. lines.Select(e => e.Trim())];
            }

            int blanklines = 0;

            if (attach.CSSVerticalAlignment == ExCSS.VerticalAlignment.Top)
            {
                blanklines = lines.TakeWhile(e => e == "").Count();
                hrules = [.. hrules.Select(e => e - blanklines)];
            }
            else if (attach.CSSVerticalAlignment == ExCSS.VerticalAlignment.Bottom)
            {
                blanklines = lines.Reverse().TakeWhile(e => e == "").Count();
            }

            attachpos.Y -= lineheight * blanklines * (attach.AlignPoint.Height - 0.5f) * 2;

            lines = [.. lines.SkipWhile(e => e == "").Reverse().SkipWhile(e => e == "").Reverse()];

            string text = string.Join("\n", lines);

            var bounds = drawableFactory.MeasureBounds(text, fontFamily, fontSize, attach);

            var ops = new List<(DrawingOps.IDrawingOp Filled, DrawingOps.IStrokedDrawingOp Outline)>
            {
                (
                    new DrawingOps.TextElement(textbrush, Point.Empty, attach, lines, fontFamily, fontSize, lineheight, new SizeF(bounds.Width, lineheight * lines.Length)),
                    new DrawingOps.TextOutline(outlinepen, Point.Empty, attach, lines, fontFamily, fontSize, lineheight, new SizeF(bounds.Width, lineheight * lines.Length))
                )
            };

            for (int i = 0; i < hrules.Length - 1; i++)
            {
                var rulepos = lineheight * hrules[i];
                var uline = hrules[i] <= 0 ? "" : lines[hrules[i] - 1];
                var lline = hrules[i] >= lines.Length ? "" : lines[hrules[i]];
                var hrulebounds = drawableFactory.MeasureBounds(uline + "\r\n" + lline, fontFamily, fontSize, attach);
                var hrulelen = hrulebounds.Width;
                var hrulemargin = hrulebounds.X;

                switch (attach.AlignPoint)
                {
                    case { Height: >= 0.75f }:
                        rulepos -= lineheight * lines.Length;
                        break;
                    case { Height: >= 0.25f }:
                        rulepos -= lineheight * lines.Length / 2;
                        break;
                }

                ops.Add((
                    new DrawingOps.Line(new(textbrush, 1.0f), hrulemargin + 0.5f, rulepos, hrulemargin + hrulelen - 1.0f, rulepos),
                    new DrawingOps.Line(new(outlinepen.Colour, outlinepen.Size + 0.5f), hrulemargin + 0.5f, rulepos, hrulemargin + hrulelen - 1.0f, rulepos)
                ));
            }

            var attachpoint = new PointF(attach.AttachPoint.X * margin + attachpos.X, attach.AttachPoint.Y * margin + attachpos.Y);
            var lineto = new PointF(attach.AttachPoint.X * linetomargin + attachpos.X, attach.AttachPoint.Y * linetomargin + attachpos.Y);

            if (attach.CSSHorizontalAlignment != ExCSS.HorizontalAlignment.Center || attach.CSSVerticalAlignment != ExCSS.VerticalAlignment.Middle)
            {
                if (attach.AttachPoint.X == 0)
                {
                    lineto.X -= (attach.AlignPoint.Width - 0.5f) * spacewidth * 2;
                }
                else
                {
                    lineto.Y -= (attach.AlignPoint.Height - 0.5f) * lineheight * lines.Length * 0.5f;
                }

                PointF linefrom;

                if (Math.Abs(lineto.X) > Math.Abs(lineto.Y))
                {
                    linefrom = new PointF(Math.Sign(lineto.X) * linefrommargin, (lineto.Y / Math.Abs(lineto.X)) * linefrommargin);
                }
                else
                {
                    linefrom = new PointF((lineto.X / Math.Abs(lineto.Y)) * linefrommargin, Math.Sign(lineto.Y) * linefrommargin);
                }

                if (Math.Abs(linefrom.Y - lineto.Y) > 100)
                {

                }

                ops.Add((
                    new DrawingOps.Line(new(textbrush, 1.0f), linefrom.X - attachpoint.X, linefrom.Y - attachpoint.Y, lineto.X - attachpoint.X, lineto.Y - attachpoint.Y),
                    new DrawingOps.Line(new(outlinepen.Colour, outlinepen.Size + 0.5f), linefrom.X - attachpoint.X, linefrom.Y - attachpoint.Y, lineto.X - attachpoint.X, lineto.Y - attachpoint.Y)
                ));
            }

            var topleft = new PointF(pos.X + attachpoint.X, pos.Y + attachpoint.Y);

            return ([.. ops.Select(e => (e.Filled.Translate(topleft), (DrawingOps.IStrokedDrawingOp)e.Outline.Translate(topleft)))], text);
        }
        else
        {
            return ([], "");
        }
    }

    public static void DrawText(
            List<(DrawingOps.IDrawingOp Op, bool IncludeInBounds, object? info)> ops,
            string desc,
            PointF pos,
            string fontFamily,
            float fontSize,
            Color textbrush,
            ColourAndSize outlinepen,
            bool hidepart1,
            bool hidepart2,
            IDrawableFactory drawableFactory,
            bool includeInBounds = false,
            bool noOutline = false,
            bool noFill = false
        )
    {
        if (GetTextPaths(desc, pos, fontFamily, fontSize, textbrush, outlinepen, hidepart1, hidepart2, drawableFactory) is { Ops: { Count: > 0} textOps, Text: string text })
        {
            if (!noOutline)
            {
                ops.AddRange(textOps.Select(e => (
                    (DrawingOps.IDrawingOp)e.Outline,
                    includeInBounds,
                    (object?)new
                    {
                        Type = "text_outline",
                        Text = text
                    }
                )));
            }

            if (!noFill)
            {
                ops.AddRange(textOps.Select(e => (
                    e.Filled,
                    noOutline && includeInBounds,
                    (object?)new
                    {
                        Type = "text_fill",
                        Text = text
                    }
                )));
            }
        }
    }

    [GeneratedRegex("^[|]+ ")]
    private static partial Regex GetPipeSpacingRE();
}
