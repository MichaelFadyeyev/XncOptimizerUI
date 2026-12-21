using NSubstitute;
using XncOptimizerUI.Contracts;
using XncOptimizerUI.MVVM.Models.Xnc;
using XncOptimizerUI.MVVM.ViewModels.Panels;
using static XncOptimizerUI.Test.Fakes.ProjectServicesStub;

namespace XncOptimizerUI.Test
{
    /// <summary>
    /// <see cref="CleanOperationsPanelVM"/>.
    /// </summary>
    [TestFixture]
    public class CleanOperationsPanelVMTests : AppViewModelTestBase
    {
        private static void ClearOutsideKinds(CleanOperationsPanelVM panel) =>
            (panel.CleanOutsideBores, panel.CleanOutsideGrooves, panel.CleanOutsideMills) = (false, false, false);

        private static void ClearDuplicatedKinds(CleanOperationsPanelVM panel) =>
            (panel.CleanDuplicatedBores, panel.CleanDuplicatedGrooves, panel.CleanDuplicatedMills) = (false, false, false);

        [Test]
        public void CleanOperations_DefaultsToAllKinds()
        {
            var panel = CreateViewModel().CleanOperations;

            Assert.Multiple(() =>
            {
                Assert.That(panel.CleanOutsideBores, Is.True);
                Assert.That(panel.CleanOutsideGrooves, Is.True);
                Assert.That(panel.CleanOutsideMills, Is.True);
                Assert.That(panel.CleanDuplicatedBores, Is.True);
                Assert.That(panel.CleanDuplicatedGrooves, Is.True);
                Assert.That(panel.CleanDuplicatedMills, Is.True);
            });
        }

        [Test]
        public void CleanOperations_PassesCheckedPartsAndKindsToService_ThenReloads()
        {
            SeedTwoParts();

            var vm = CreateViewModel();
            vm.OpenFileCommand.Execute(null);
            vm.PartsList.Parts[1].IsChecked = true;
            vm.CleanOperations.CleanOutsideGrooves = false;
            vm.CleanOperations.CleanDuplicatedBores = false;
            Project.ClearCalls();

            vm.CleanOperations.CleanOperationsCommand.Execute(null);

            Project.Batch.Received(1).CleanOperations(
                PartsWithIds(vm.PartsList.Parts[1].Id),
                OperationKinds.Bores | OperationKinds.Mills,
                OperationKinds.Grooves | OperationKinds.Mills);
            Assert.That(Project.Calls, Does.Contain(nameof(IProjectSession.Open)),
                "a successful cleaning reloads the project");
        }

        [Test]
        public void CleanOperations_WithNoPartsChecked_ProcessesAllParts()
        {
            SeedTwoParts();

            var vm = CreateViewModel();
            vm.OpenFileCommand.Execute(null);
            vm.Filter.FilterName = vm.PartsList.Parts[0].Name;

            vm.CleanOperations.CleanOperationsCommand.Execute(null);

            // All parts of the project, not only the filtered ones.
            Project.Batch.Received(1).CleanOperations(
                PartsWithIdsInAnyOrder([.. Project.Parts.Select(p => p.Id)]), Arg.Any<OperationKinds>(), Arg.Any<OperationKinds>());
        }

        [Test]
        public void CleanOperations_WithOnlyDuplicatedKinds_CallsService()
        {
            SeedTwoParts();

            var vm = CreateViewModel();
            vm.OpenFileCommand.Execute(null);
            ClearOutsideKinds(vm.CleanOperations);

            vm.CleanOperations.CleanOperationsCommand.Execute(null);

            Project.Batch.Received(1).CleanOperations(
                PartsWithIdsInAnyOrder([.. Project.Parts.Select(p => p.Id)]), OperationKinds.None, OperationKinds.All);
        }

        [Test]
        public void CleanOperations_WithNoKindSelected_LogsAndDoesNotCallService()
        {
            SeedTwoParts();

            var vm = CreateViewModel();
            vm.OpenFileCommand.Execute(null);
            ClearOutsideKinds(vm.CleanOperations);
            ClearDuplicatedKinds(vm.CleanOperations);
            Project.ClearCalls();

            vm.CleanOperations.CleanOperationsCommand.Execute(null);

            Assert.Multiple(() =>
            {
                Assert.That(vm.Log.Text, Does.Contain("Select bores, grooves and/or mills to clean!"));
                Assert.That(Project.Calls, Is.Empty);
            });
        }

        [Test]
        public void CleanOperations_WhenServiceFails_DoesNotReload()
        {
            SeedTwoParts();

            var vm = CreateViewModel();
            vm.OpenFileCommand.Execute(null);
            Project.Batch.CleanOperations(default!, default, default).ReturnsForAnyArgs(_ => Project.Result(changed: false));
            Project.ClearCalls();

            vm.CleanOperations.CleanOperationsCommand.Execute(null);

            AssertNotReloadedAfter(nameof(IXncBatchOperations.CleanOperations));
        }
    }
}
