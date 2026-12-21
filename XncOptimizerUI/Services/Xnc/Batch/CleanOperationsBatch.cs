using System.Collections.Immutable;
using System.Xml.Linq;
using XncOptimizerUI.Extensions;
using XncOptimizerUI.MVVM.Models;
using XncOptimizerUI.MVVM.Models.Xnc;
using XncOptimizerUI.Services.Project;
using XncOptimizerUI.Services.Xnc.Conversions;
using XncOptimizerUI.Services.Xnc.Duplicates;
using XncOptimizerUI.Services.Xnc.Outside;

namespace XncOptimizerUI.Services.Xnc.Batch
{
    /// <summary>Why cleaning removed an element.</summary>
    internal enum CleanReason
    {
        Outside,
        Duplicate
    }

    /// <summary>An element removed by cleaning, with the reason and the id of the XNC operation it came from.</summary>
    internal readonly record struct RemovedElement(string? OperationId, CleanReason Reason, ProgramElement Element);

    /// <summary>Counters of cleaning, with every removed element for the log.</summary>
    internal readonly record struct CleanStats(ImmutableList<RemovedElement> Removed, int ToolsRemoved, int Unresolved) : IBatchStats<CleanStats>
    {
        public static CleanStats Zero => new([], 0, 0);

        public CleanStats Add(CleanStats other) =>
            new((Removed ?? []).AddRange(other.Removed ?? []), ToolsRemoved + other.ToolsRemoved, Unresolved + other.Unresolved);
    }

    /// <summary>
    /// "Clean operations": removes the elements of the kinds in <paramref name="outsideKinds"/> lying
    /// outside the part (<see cref="OutsideOperationDetector"/>), then those of
    /// <paramref name="duplicatedKinds"/> repeating an earlier one (<see cref="DuplicateOperationDetector"/>) -
    /// a removed <c>&lt;ms&gt;</c> takes its segments along - and the tools no longer used. Saved as a
    /// <see cref="ProjectFileNames.CleanedSuffix"/> file.
    /// </summary>
    internal sealed class CleanOperationsBatch(OperationKinds outsideKinds, OperationKinds duplicatedKinds) : IXncBatch<CleanStats>
    {
        /// <summary>One cleaning run over a program: which kinds it checks, and how it is named in the log.</summary>
        private sealed record Pass(CleanReason Reason, string Name, OperationKinds Kinds, Func<XElement, OperationKinds, DetectedElements> Find);

        private static readonly (OperationKinds Kind, string Name)[] KindNames =
        [
            (OperationKinds.Bores, "bores"),
            (OperationKinds.Grooves, "grooves"),
            (OperationKinds.Mills, "mills"),
        ];

        /// <summary>The passes with a kind selected, in running order. The name matches the panel's label.</summary>
        private readonly IReadOnlyList<Pass> _passes = new Pass[]
        {
            new(CleanReason.Outside, "outside", outsideKinds & OperationKinds.All, OutsideOperationDetector.Find),
            new(CleanReason.Duplicate, "doublicated", duplicatedKinds & OperationKinds.All, DuplicateOperationDetector.Find),
        }.Where(pass => pass.Kinds != OperationKinds.None).ToList();

        public string NoPartsMessage => "No parts selected for operations cleaning.";

        public string Description => $"cleaned {DescribePasses("; ")}";

        public string Suffix => ProjectFileNames.CleanedSuffix;

        public string? Validate() => _passes.Count == 0 ? "No operation types selected for cleaning." : null;

        public ProgramRewrite<CleanStats> Rewrite(XElement program, XElement operation)
        {
            var removed = new List<RemovedElement>();
            var unresolved = new HashSet<XElement>();

            // Each pass works on what the previous one left.
            foreach (var pass in _passes)
            {
                var detected = pass.Find(program, pass.Kinds);

                foreach (var element in detected.Found)
                {
                    element.Remove();
                    removed.Add(new RemovedElement(operation.GetIdValue(), pass.Reason, element));
                }

                unresolved.UnionWith(detected.Unresolved.Select(e => e.Element));
            }

            var toolsRemoved = ConversionTools.RemoveUnreferenced(program, ConversionTools.NamesUsedBy(removed.Select(r => r.Element.Element)));

            // An element one pass could not check may have been removed by the next one.
            return new(removed.Count > 0, new CleanStats([.. removed], toolsRemoved, unresolved.Count(e => e.Parent is not null)));
        }

        /// <summary>One line per removed element, then the part summary; nothing for a part without removed or unresolved elements.</summary>
        public IEnumerable<string> DescribePart(Part part, CleanStats stats)
        {
            if (stats.Removed.Count == 0 && stats.Unresolved == 0)
            {
                yield break;
            }

            foreach (var removed in stats.Removed)
            {
                yield return $"Clean: \"{part.Name}\" (id={part.Id}), XNC id={removed.OperationId}: removed {NameOf(removed.Reason)} {Describe(removed.Element)}";
            }

            yield return $"Clean: \"{part.Name}\" (id={part.Id}): removed {DescribeCounts(stats.Removed)}, "
                + $"{stats.ToolsRemoved} tool(s) removed, {stats.Unresolved} unresolved";
        }

        public bool IsTouched(CleanStats stats) => stats.Removed.Count > 0;

        public bool HasChanges(CleanStats total) => total.Removed.Count > 0;

        public string NothingDoneMessage(CleanStats total) => $"No {DescribePasses(" or ")} found (unresolved {total.Unresolved}).";

        public string Summary(CleanStats total, int touchedParts, string path) =>
            $"Operations cleaning complete: removed {DescribeCounts(total.Removed)}, "
            + $"{total.ToolsRemoved} tool(s) removed, unresolved {total.Unresolved}, across {touchedParts} part(s). Stored to: {path}";

        public string FailureMessage(Exception exception) => $"Operations cleaning failed: {exception.Message}";

        #region Methods

        private string NameOf(CleanReason reason) => _passes.First(pass => pass.Reason == reason).Name;

        /// <summary>The selected passes with their kinds, e.g. <c>outside bores, mills; doublicated bores</c>.</summary>
        private string DescribePasses(string separator) => string.Join(
            separator,
            _passes.Select(pass => $"{pass.Name} {string.Join(", ", KindNames.Where(k => pass.Kinds.HasFlag(k.Kind)).Select(k => k.Name))}"));

        /// <summary>The element as authored, e.g. <c>&lt;bf x="-20" y="30" dp="10" name="Bore8"/&gt;</c>; a contour adds its segment count.</summary>
        private static string Describe(ProgramElement removed)
        {
            var element = new XElement(removed.Element.Name, removed.Element.Attributes()).ToString(SaveOptions.DisableFormatting);

            return removed.Segments.Count > 0 ? $"{element} + {removed.Segments.Count} segment(s)" : element;
        }

        /// <summary>Counts per selected pass, e.g. <c>2 outside (1 bore(s), 0 groove(s), 1 mill(s)), 0 doublicated</c>.</summary>
        private string DescribeCounts(IReadOnlyCollection<RemovedElement> removed) =>
            string.Join(", ", _passes.Select(pass => DescribeCounts(pass, removed.Where(r => r.Reason == pass.Reason).ToList())));

        private static string DescribeCounts(Pass pass, IReadOnlyCollection<RemovedElement> removed)
        {
            var kindCounts = KindNames.Select(k => $"{removed.Count(r => r.Element.Kind == k.Kind)} {k.Name[..^1]}(s)");

            return $"{removed.Count} {pass.Name}" + (removed.Count > 0 ? $" ({string.Join(", ", kindCounts)})" : string.Empty);
        }

        #endregion
    }
}
