using XncOptimizerUI.MVVM.Models.Xnc;
using XncOptimizerUI.Services.Xnc.Geometry;

namespace XncOptimizerUI.Services.Xnc.Duplicates
{
    /// <summary>
    /// What an element cuts: <paramref name="Shape"/> names everything that must be equal (type,
    /// plane, tool side, ...), <paramref name="Values"/> the coordinates and sizes in mm, compared
    /// within <see cref="PlanarGeometry.Tolerance"/>.
    /// </summary>
    internal sealed record CutSignature(string Shape, IReadOnlyList<double> Values)
    {
        public bool Matches(CutSignature other) =>
            Shape == other.Shape
                && Values.Count == other.Values.Count
                && Values.Zip(other.Values).All(pair => Math.Abs(pair.First - pair.Second) <= PlanarGeometry.Tolerance);
    }

    /// <summary>Describes, for one kind of element, what an element cuts; equal signatures are duplicates.</summary>
    internal interface IDuplicateRule
    {
        /// <summary>The kind of element the rule describes.</summary>
        OperationKinds Kind { get; }

        /// <summary>
        /// The signature of <paramref name="candidate"/>, or <c>null</c> when its geometry does not
        /// resolve. <paramref name="symbols"/> has <c>tool.dia</c> set to <paramref name="toolDiameter"/>,
        /// the diameter of its tool; <paramref name="dz"/> is the part thickness.
        /// </summary>
        /// <exception cref="XncProgramFormatException">A value does not resolve to a number.</exception>
        CutSignature? Describe(ProgramElement candidate, double dz, XncSymbolTable symbols, double toolDiameter);
    }
}
