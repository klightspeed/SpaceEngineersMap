using Svg;
using System.Drawing;
using System.Linq;

namespace SpaceEngineersMap.DrawingOps;

public record class TextElement(
        Color Fill,
        PointF AttachPoint,
        StringAttach StringAttach,
        string[] Lines,
        string FontFamily,
        float FontSize,
        float LineHeight,
        SizeF Size
    ) : IDrawingOp, IFilledDrawingOp, ITextElement
{
    public SvgElement ToSvg()
    {
        var textBlock = new SvgText
        {
            Stroke = SvgPaintServer.None,
            Fill = new SvgColourServer(Fill),
            TextAnchor = StringAttach.SvgTextAnchor,
            DominantBaseline = SvgDominantBaseline.TextBeforeEdge,
            FontFamily = FontFamily,
            FontSize = FontSize,
            X = [AttachPoint.X],
            Y = [AttachPoint.Y - Size.Height * StringAttach.AlignPoint.Height],
        };

        foreach (var (i, line) in Lines.Index())
        {
            textBlock.Children.Add(new SvgTextSpan
            {
                Text = line,
                X = [AttachPoint.X],
                Y = [AttachPoint.Y - Size.Height * StringAttach.AlignPoint.Height + LineHeight * i],
            });
        }

        return textBlock;
    }

    public bool IsCompatibleWith(SvgPath previous)
        => false;

    public void AppendToSvgPath(SvgPath path) { }

    public IDrawingOp Translate(PointF offset)
    {
        return new TextElement(
            Fill,
            new PointF(AttachPoint.X + offset.X, AttachPoint.Y + offset.Y),
            StringAttach,
            Lines,
            FontFamily,
            FontSize,
            LineHeight,
            Size
        );
    }

    public RectangleF GetBounds()
        => new(
            AttachPoint.X - Size.Width * StringAttach.AlignPoint.Width,
            AttachPoint.Y - Size.Height * StringAttach.AlignPoint.Height,
            Size.Width,
            Size.Height
        );
}
