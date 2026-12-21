namespace XncOptimizerUI.Services.Xnc
{
    /// <summary>What a detector found in one program: the elements to remove, and those it could not check.</summary>
    internal sealed record DetectedElements(IReadOnlyList<ProgramElement> Found, IReadOnlyList<ProgramElement> Unresolved);
}
