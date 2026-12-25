namespace SpaceEngineersMap.DrawingOps;

public interface IStrokedDrawingOp : IDrawingOp
{
    ColourAndSize Stroke { get; }
}
