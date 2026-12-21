using System.Xml.Linq;
using XncOptimizerUI.MVVM.Models.Xnc;

namespace XncOptimizerUI.Services.Xnc
{
    /// <summary>One bore, groove or mill of a program, with the segments belonging to an <c>&lt;ms&gt;</c> contour.</summary>
    internal sealed record ProgramElement(XElement Element, IReadOnlyList<XElement> Segments, OperationKinds Kind)
    {
        /// <summary>The program's elements of one <paramref name="kind"/>, in document order.</summary>
        public static IEnumerable<ProgramElement> OfKind(XElement program, OperationKinds kind) => kind switch
        {
            OperationKinds.Bores => program.Elements()
                .Where(e => XncTags.IsBore(e.Name.LocalName))
                .Select(e => new ProgramElement(e, [], kind)),
            OperationKinds.Grooves => program.Elements(XncTags.Groove)
                .Select(e => new ProgramElement(e, [], kind)),
            OperationKinds.Mills => XncMillElements.CollectMills(program)
                .Select(m => new ProgramElement(m.Head, m.Segments, kind)),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A single kind is expected."),
        };

        /// <summary>Removes the element, and a contour's segments along with it, from its program.</summary>
        public void Remove()
        {
            foreach (var element in Segments.Prepend(Element))
            {
                element.Remove();
            }
        }
    }
}
