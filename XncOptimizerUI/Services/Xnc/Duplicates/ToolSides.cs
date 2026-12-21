using XncOptimizerUI.MVVM.Models.Xnc;

namespace XncOptimizerUI.Services.Xnc.Duplicates
{
    internal static class ToolSides
    {
        /// <summary>The same tool position seen when travelling the other way: right and left swap.</summary>
        public static ToolPosition Mirrored(this ToolPosition position) => position switch
        {
            ToolPosition.Right => ToolPosition.Left,
            ToolPosition.Left => ToolPosition.Right,
            _ => position,
        };
    }
}
