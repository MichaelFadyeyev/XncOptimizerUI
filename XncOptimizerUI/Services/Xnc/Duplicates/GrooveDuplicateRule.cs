using XncOptimizerUI.Extensions;
using XncOptimizerUI.MVVM.Models.Xnc;
using XncOptimizerUI.Services.Xnc.Geometry;
using static XncOptimizerUI.Services.Xnc.XncAttributeParsing;
using static XncOptimizerUI.Services.Xnc.XncSymbols;

namespace XncOptimizerUI.Services.Xnc.Duplicates
{
    /// <summary>
    /// Grooves are duplicates when they cut the same strip: same plane, ends, width, depth, tool
    /// diameter, tool side and, on an edge, <c>z</c>. The end the cut starts from does not matter:
    /// a reversed groove cuts the same strip when it is centred on its line, or, on the face, when
    /// its tool side is swapped too. What side an edge groove's <c>c</c> means when reversed is
    /// unconfirmed, so those are compared as authored.
    /// </summary>
    internal sealed class GrooveDuplicateRule : IDuplicateRule
    {
        private const int FacePlane = 0;

        public OperationKinds Kind => OperationKinds.Grooves;

        public CutSignature? Describe(ProgramElement candidate, double dz, XncSymbolTable symbols, double toolDiameter)
        {
            var groove = candidate.Element;

            if (ParsePlane(groove.GetPValue()) is not { } plane)
            {
                return null;
            }

            var start = new Vec2(Eval(groove.GetX1Value(), symbols), Eval(groove.GetY1Value(), symbols));
            var end = new Vec2(Eval(groove.GetX2Value(), symbols), Eval(groove.GetY2Value(), symbols));
            var position = ParsePositionCode(groove.GetCValue());
            var z = plane == FacePlane ? 0d : Eval(groove.GetZValue(), symbols);

            if (StartsAtFarEnd(start, end) && (plane == FacePlane || position == ToolPosition.Center))
            {
                (start, end, position) = (end, start, position.Mirrored());
            }

            return new CutSignature(
                $"{XncTags.Groove} plane={plane} {position}",
                [start.X, start.Y, end.X, end.Y, z, Eval(groove.GetTValue(), symbols), Eval(groove.GetDpValue(), symbols), toolDiameter]);
        }

        /// <summary>Whether the start lies further along X (along Y for a groove parallel to Y) than the end.</summary>
        private static bool StartsAtFarEnd(Vec2 start, Vec2 end) =>
            Math.Abs(start.X - end.X) > PlanarGeometry.Tolerance ? start.X > end.X : start.Y > end.Y;
    }
}
