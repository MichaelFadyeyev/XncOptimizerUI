using System.Xml.Linq;
using XncOptimizerUI.MVVM.Models.Xnc;
using static XncOptimizerUI.Services.Xnc.XncAttributeParsing;

namespace XncOptimizerUI.Services.Xnc.Outside
{
    /// <summary>
    /// Finds the machining elements of one decoded XNC <c>&lt;program&gt;</c> that lie outside the
    /// part volume (<c>[0, dx] x [0, dy] x [0, dz]</c>) and never intersect it - the material they
    /// would remove has no common volume with the part (touching a face counts as outside). Each
    /// kind has its rule (raw program frame, Y-down): <see cref="BoreOutsideRule"/>,
    /// <see cref="GrooveOutsideRule"/>, <see cref="MillOutsideRule"/>.
    /// <para>An element whose values do not resolve (unknown tool, unresolvable expression,
    /// degenerate geometry) is never reported as outside; it is returned as unresolved.</para>
    /// </summary>
    internal static class OutsideOperationDetector
    {
        private static readonly IOutsideRule[] Rules = [new BoreOutsideRule(), new GrooveOutsideRule(), new MillOutsideRule()];

        private enum Verdict
        {
            Inside,
            Outside,
            Unresolved
        }

        /// <summary>Checks every element of <paramref name="program"/> whose kind is in <paramref name="kinds"/>.</summary>
        public static DetectedElements Find(XElement program, OperationKinds kinds)
        {
            var symbols = new ProgramElementSymbols(program);
            var part = new PartVolume(
                RequireDimension(program, "dx"),
                RequireDimension(program, "dy"),
                RequireDimension(program, "dz"));

            var verdicts = Rules
                .Where(rule => kinds.HasFlag(rule.Kind))
                .SelectMany(rule => ProgramElement.OfKind(program, rule.Kind)
                    .Select(element => (Element: element, Verdict: Judge(rule, element, part, symbols))))
                .ToList();

            return new DetectedElements(
                verdicts.Where(v => v.Verdict == Verdict.Outside).Select(v => v.Element).ToList(),
                verdicts.Where(v => v.Verdict == Verdict.Unresolved).Select(v => v.Element).ToList());
        }

        private static Verdict Judge(IOutsideRule rule, ProgramElement candidate, PartVolume part, ProgramElementSymbols symbols)
        {
            try
            {
                if (symbols.SelectTool(candidate.Element) is not { } diameter)
                {
                    return Verdict.Unresolved;
                }

                return rule.IsOutside(candidate, part, symbols.Table, diameter) switch
                {
                    true => Verdict.Outside,
                    false => Verdict.Inside,
                    null => Verdict.Unresolved,
                };
            }
            catch (Exception)
            {
                // A value that does not resolve to a number cannot be placed: keep the element.
                return Verdict.Unresolved;
            }
        }
    }
}
