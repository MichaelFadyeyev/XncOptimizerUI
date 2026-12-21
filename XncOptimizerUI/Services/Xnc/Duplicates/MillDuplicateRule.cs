using System.Xml.Linq;
using XncOptimizerUI.Extensions;
using XncOptimizerUI.MVVM.Models.Xnc;
using XncOptimizerUI.Services.Xnc.Geometry;
using static XncOptimizerUI.Services.Xnc.Geometry.ContourOffsetGeometry;
using static XncOptimizerUI.Services.Xnc.XncAttributeParsing;
using static XncOptimizerUI.Services.Xnc.XncMillElements;
using static XncOptimizerUI.Services.Xnc.XncSymbols;

namespace XncOptimizerUI.Services.Xnc.Duplicates
{
    /// <summary>
    /// Mills are duplicates when they are of the same type and have the same shape, depths, tool
    /// diameter and tool side. Contours need the same segments in the same declared order; one
    /// entered at another point or declared backwards is not recognized. Lead-in/out
    /// (<c>in</c>/<c>out</c>, <c>sxy</c>) is ignored, and so is the travel direction <c>fwd</c>
    /// except where it decides which side <c>c="1"</c>/<c>c="2"</c> puts the tool on.
    /// </summary>
    internal sealed class MillDuplicateRule : IDuplicateRule
    {
        private const double HalfTurn = 180d;

        public OperationKinds Kind => OperationKinds.Mills;

        public CutSignature? Describe(ProgramElement candidate, double dz, XncSymbolTable symbols, double toolDiameter) =>
            candidate.Element.Name.LocalName == XncTags.ContourStart
                ? DescribeContour(candidate, symbols, toolDiameter)
                : DescribeRectangleOrEllipse(candidate.Element, symbols, toolDiameter);

        private static CutSignature? DescribeContour(ProgramElement contour, XncSymbolTable symbols, double toolDiameter)
        {
            var head = contour.Element;
            var entry = EvalPoint(head, symbols);

            if (ReadPath(entry, contour.Segments, symbols) is not { Count: > 0 } path)
            {
                return null;
            }

            var shape = string.Join(' ', path.Select(p => !p.IsArc ? "line" : p.Clockwise ? "cw" : "ccw"));
            var position = ToolSide(head, travelDecidesSide: !IsClosed(path));

            return new CutSignature(
                $"{XncTags.ContourStart} {position} {shape}",
                [toolDiameter, entry.X, entry.Y, .. path.SelectMany(PathValues), .. Depths(contour, symbols)]);
        }

        private static CutSignature DescribeRectangleOrEllipse(XElement head, XncSymbolTable symbols, double toolDiameter)
        {
            var centre = EvalPoint(head, symbols);
            var cornerRadius = head.Name.LocalName == XncTags.Rectangle && head.GetRValue() is { } radius ? Eval(radius, symbols) : 0d;

            return new CutSignature(
                $"{head.Name.LocalName} {ToolSide(head, travelDecidesSide: true)}",
                [
                    toolDiameter,
                    centre.X,
                    centre.Y,
                    Eval(head.GetLengthValue(), symbols),
                    Eval(head.GetWidthValue(), symbols),
                    HalfTurnAngle(ReadAngle(head, symbols)),
                    cornerRadius,
                    Eval(head.GetDpValue(), symbols),
                ]);
        }

        /// <summary>The tool side with <c>fwd="false"</c> folded in where the side is relative to the travel.</summary>
        private static ToolPosition ToolSide(XElement head, bool travelDecidesSide)
        {
            var position = ParsePositionCode(head.GetCValue());

            return travelDecidesSide && !ReadForward(head) ? position.Mirrored() : position;
        }

        private static IEnumerable<double> PathValues(Primitive primitive) => primitive.Centre is { } centre
            ? [primitive.End.X, primitive.End.Y, centre.X, centre.Y]
            : [primitive.End.X, primitive.End.Y];

        /// <summary>The depth at the entry and along each segment; a segment without <c>dp</c> keeps the current one.</summary>
        private static List<double> Depths(ProgramElement contour, XncSymbolTable symbols)
        {
            List<double> depths = [Eval(contour.Element.GetDpValue(), symbols)];

            foreach (var segment in contour.Segments)
            {
                depths.Add(segment.GetDpValue() is { } depth ? Eval(depth, symbols) : depths[^1]);
            }

            return depths;
        }

        /// <summary>The angle in <c>[0, 180)</c>: a rectangle or ellipse turned by half a turn about its centre is the same.</summary>
        private static double HalfTurnAngle(double degrees)
        {
            var angle = ((degrees % HalfTurn) + HalfTurn) % HalfTurn;

            return HalfTurn - angle <= PlanarGeometry.Tolerance ? 0d : angle;
        }
    }
}
