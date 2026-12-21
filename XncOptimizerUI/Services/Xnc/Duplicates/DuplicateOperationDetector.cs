using System.Xml.Linq;
using XncOptimizerUI.MVVM.Models.Xnc;
using static XncOptimizerUI.Services.Xnc.XncAttributeParsing;

namespace XncOptimizerUI.Services.Xnc.Duplicates
{
    /// <summary>
    /// Finds the machining elements of one decoded XNC <c>&lt;program&gt;</c> that repeat an earlier
    /// one: same coordinates and sizes after evaluating expressions, tool diameter and depth
    /// included; tool names and comments are ignored. The first of equal elements is never reported.
    /// Each kind has its rule: <see cref="BoreDuplicateRule"/>, <see cref="GrooveDuplicateRule"/>,
    /// <see cref="MillDuplicateRule"/>.
    /// <para>An element whose values do not resolve is never reported as a duplicate; it is returned
    /// as unresolved.</para>
    /// </summary>
    internal static class DuplicateOperationDetector
    {
        private static readonly IDuplicateRule[] Rules = [new BoreDuplicateRule(), new GrooveDuplicateRule(), new MillDuplicateRule()];

        /// <summary>Checks every element of <paramref name="program"/> whose kind is in <paramref name="kinds"/>.</summary>
        public static DetectedElements Find(XElement program, OperationKinds kinds)
        {
            var symbols = new ProgramElementSymbols(program);
            var dz = RequireDimension(program, "dz");

            var described = Rules
                .Where(rule => kinds.HasFlag(rule.Kind))
                .SelectMany(rule => ProgramElement.OfKind(program, rule.Kind)
                    .Select(element => (Element: element, Signature: Describe(rule, element, dz, symbols))))
                .ToList();

            return new DetectedElements(
                FindRepeated(described),
                described.Where(d => d.Signature is null).Select(d => d.Element).ToList());
        }

        /// <summary>Elements matching an earlier one that is kept, so a chain of near-equal elements never removes more than its true repeats.</summary>
        private static List<ProgramElement> FindRepeated(IEnumerable<(ProgramElement Element, CutSignature? Signature)> described)
        {
            var kept = new List<CutSignature>();
            var repeated = new List<ProgramElement>();

            foreach (var (element, signature) in described)
            {
                if (signature is null)
                {
                    continue;
                }

                if (kept.Exists(signature.Matches))
                {
                    repeated.Add(element);
                }
                else
                {
                    kept.Add(signature);
                }
            }

            return repeated;
        }

        private static CutSignature? Describe(IDuplicateRule rule, ProgramElement element, double dz, ProgramElementSymbols symbols)
        {
            try
            {
                return symbols.SelectTool(element.Element) is { } diameter
                    ? rule.Describe(element, dz, symbols.Table, diameter)
                    : null;
            }
            catch (Exception)
            {
                // A value that does not resolve to a number cannot be compared: keep the element.
                return null;
            }
        }
    }
}
