using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XncOptimizerUI.Contracts;
using XncOptimizerUI.MVVM.Models.Xnc;
using XncOptimizerUI.MVVM.ViewModels.Parts;

namespace XncOptimizerUI.MVVM.ViewModels.Panels
{
    /// <summary>The "Clean operations" panel: removes the chosen kinds of operations lying outside their part or repeating another one.</summary>
    public sealed partial class CleanOperationsPanelVM(
        ProjectServices project,
        PartsListVM parts,
        BatchCommandRunner runner) : ObservableObject
    {
        #region Properties
        private OperationKinds OutsideKinds => Kinds(CleanOutsideBores, CleanOutsideGrooves, CleanOutsideMills);

        private OperationKinds DuplicatedKinds => Kinds(CleanDuplicatedBores, CleanDuplicatedGrooves, CleanDuplicatedMills);
        #endregion

        #region ObservableProperties
        /// <summary>"Clean operations" removes bores lying outside the part.</summary>
        [ObservableProperty]
        private bool _cleanOutsideBores = true;

        /// <summary>"Clean operations" removes grooves lying outside the part.</summary>
        [ObservableProperty]
        private bool _cleanOutsideGrooves = true;

        /// <summary>"Clean operations" removes mills (contours, rectangles, ellipses) lying outside the part.</summary>
        [ObservableProperty]
        private bool _cleanOutsideMills = true;

        /// <summary>"Clean operations" removes bores repeating an earlier one.</summary>
        [ObservableProperty]
        private bool _cleanDuplicatedBores = true;

        /// <summary>"Clean operations" removes grooves repeating an earlier one.</summary>
        [ObservableProperty]
        private bool _cleanDuplicatedGrooves = true;

        /// <summary>"Clean operations" removes mills (contours, rectangles, ellipses) repeating an earlier one.</summary>
        [ObservableProperty]
        private bool _cleanDuplicatedMills = true;
        #endregion

        #region Commands
        /// <summary>
        /// Removes the selected kinds of outside and duplicated operations from the checked parts,
        /// or from every part of the project when none is checked.
        /// </summary>
        [RelayCommand]
        private void CleanOperations() =>
            runner.RunOnParts(
                parts.CheckedOrAllParts,
                "No parts to clean operations for!",
                selected => project.Batch.CleanOperations(selected, OutsideKinds, DuplicatedKinds),
                () => (OutsideKinds | DuplicatedKinds) == OperationKinds.None ? "Select bores, grooves and/or mills to clean!" : null);
        #endregion

        #region Methods
        private static OperationKinds Kinds(bool bores, bool grooves, bool mills) =>
            (bores ? OperationKinds.Bores : OperationKinds.None)
            | (grooves ? OperationKinds.Grooves : OperationKinds.None)
            | (mills ? OperationKinds.Mills : OperationKinds.None);
        #endregion
    }
}
