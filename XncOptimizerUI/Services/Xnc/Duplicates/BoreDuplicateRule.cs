using XncOptimizerUI.Extensions;
using XncOptimizerUI.MVVM.Models.Xnc;
using static XncOptimizerUI.Services.Xnc.XncAttributeParsing;
using static XncOptimizerUI.Services.Xnc.XncBoreElements;
using static XncOptimizerUI.Services.Xnc.XncSymbols;

namespace XncOptimizerUI.Services.Xnc.Duplicates
{
    /// <summary>
    /// Bores are duplicates when they have the same surface, centre, tool diameter and depth, and
    /// repeat the same way (<c>ac</c>/<c>as</c>/<c>av</c>). Single holes of an array are not compared
    /// with other bores.
    /// </summary>
    internal sealed class BoreDuplicateRule : IDuplicateRule
    {
        public OperationKinds Kind => OperationKinds.Bores;

        public CutSignature? Describe(ProgramElement candidate, double dz, XncSymbolTable symbols, double toolDiameter)
        {
            var bore = candidate.Element;
            var tag = bore.Name.LocalName;

            if (ArrayCount(bore) is not { } holes)
            {
                return null;
            }

            var centre = tag == XncTags.FaceBore ? EvalPoint(bore, symbols) : EdgeCentre(bore, dz, symbols);
            double[] hole = [centre.X, centre.Y, Eval(bore.GetDpValue(), symbols), toolDiameter];

            return holes == 1
                ? new CutSignature(tag, hole)
                : new CutSignature($"{tag} x{holes} vertical={IsVerticalArray(bore)}", [.. hole, ArrayStep(bore, symbols)]);
        }
    }
}
