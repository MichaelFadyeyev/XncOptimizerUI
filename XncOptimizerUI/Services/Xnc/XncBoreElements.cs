using System.Xml.Linq;
using XncOptimizerUI.Extensions;
using XncOptimizerUI.Services.Xnc.Geometry;
using static XncOptimizerUI.Services.Xnc.XncAttributeParsing;
using static XncOptimizerUI.Services.Xnc.XncSymbols;

namespace XncOptimizerUI.Services.Xnc
{
    /// <summary>Reads the geometry of bore elements, shared by the outside and the duplicate rules.</summary>
    internal static class XncBoreElements
    {
        /// <summary>
        /// Centre of an edge bore on its edge: the position along the edge (<c>y</c> for
        /// <c>bl</c>/<c>br</c>, <c>x</c> for <c>bt</c>/<c>bb</c>) and through the thickness
        /// (<c>z</c>, or half of <paramref name="dz"/> for <c>m="true"</c>).
        /// </summary>
        /// <exception cref="XncProgramFormatException">A value is missing or does not resolve.</exception>
        public static Vec2 EdgeCentre(XElement bore, double dz, XncSymbolTable symbols)
        {
            var along = bore.Name.LocalName is XncTags.LeftBore or XncTags.RightBore ? bore.GetYValue() : bore.GetXValue();
            var z = ParseBool(bore.GetMValue(), false) ? dz / 2d : Eval(bore.GetZValue(), symbols);

            return new Vec2(Eval(along, symbols), z);
        }

        /// <summary>The array step <c>as</c>.</summary>
        /// <exception cref="XncProgramFormatException">The step is missing or does not resolve.</exception>
        public static double ArrayStep(XElement bore, XncSymbolTable symbols) => Eval(bore.Attribute("as")?.Value, symbols);

        /// <summary>Whether the array steps along Y (<c>av="true"</c>) instead of X.</summary>
        public static bool IsVerticalArray(XElement bore) => ParseBool(bore.GetAvValue(), false);
    }
}
