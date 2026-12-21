using System.Xml.Linq;
using XncOptimizerUI.Extensions;

namespace XncOptimizerUI.Services.Xnc
{
    /// <summary>
    /// The symbols of one program, switched from element to element: <c>tool.dia</c> resolves to the
    /// selected element's own tool, as XncProgramReader does.
    /// </summary>
    internal sealed class ProgramElementSymbols(XElement program)
    {
        private readonly Dictionary<string, double> _toolDiameters = XncAttributeParsing.ReadToolDiameters(program);

        public XncSymbolTable Table { get; } = XncSymbols.SeedProgramSymbols(program);

        /// <summary>
        /// Points <c>tool.dia</c> at the tool of <paramref name="element"/> and returns its diameter;
        /// <c>null</c> when the tool is unknown or has no positive diameter.
        /// </summary>
        public double? SelectTool(XElement element)
        {
            if (element.GetNameValue() is not { } name || !_toolDiameters.TryGetValue(name, out var diameter) || !(diameter > 0d))
            {
                return null;
            }

            Table.SetToolDiameter(diameter);

            return diameter;
        }
    }
}
