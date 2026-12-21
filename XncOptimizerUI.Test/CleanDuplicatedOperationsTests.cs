using System.Xml.Linq;
using XncOptimizerUI.Contracts;
using XncOptimizerUI.MVVM.Models;
using XncOptimizerUI.MVVM.Models.Xnc;

namespace XncOptimizerUI.Test
{
    /// <summary>
    /// <see cref="IXncBatchOperations.CleanOperations"/> removing duplicated operations, on
    /// <c>TestData/td-clean-duplicates.project</c> (1000 x 600 x 18 parts). Part 2 holds duplicated
    /// and look-alike bores, grooves and mills plus two equal bores outside the part; part 3 has
    /// nothing to clean.
    /// </summary>
    [TestFixture]
    public class CleanDuplicatedOperationsTests : TempFixtureTestBase
    {
        private string _projectPath = string.Empty;

        [SetUp]
        public void SetUp() => _projectPath = CopyFixture("td-clean-duplicates.project");

        private (bool Result, string Log, string Path) Clean(OperationKinds outside, OperationKinds duplicated, params int[] partIds)
        {
            var service = TestProject.Create(NSubstitute.Substitute.For<IConfigService>(), TimeProvider.System);
            service.Session.Open(_projectPath);

            var log = string.Empty;
            var parts = partIds.Select(id => new Part { Id = id, Name = $"part-{id}" }).ToList();
            var result = service.Batch.CleanOperations(parts, outside, duplicated).Into(ref log);

            return (result, log, service.Session.FullPath);
        }

        private static XElement ReadProgram(string path, string operationId) => XDocument.Parse(
            XDocument.Load(path).Descendants("operation").Single(o => (string?)o.Attribute("id") == operationId && (string?)o.Attribute("typeId") == "XNC")
                .Attribute("program")!.Value).Root!;

        [Test]
        public void CleanOperations_Duplicated_RemovesRepeatsWithTheirSegmentsAndUnusedTools()
        {
            var (result, log, path) = Clean(OperationKinds.None, OperationKinds.All, 2, 3);
            var program = ReadProgram(path, "10");

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.True);
                Assert.That(path, Does.EndWith("td-clean-duplicates_cln.project"));
                Assert.That(log, Does.Contain("removed 7 doublicated (3 bore(s), 1 groove(s), 3 mill(s)), 1 tool(s) removed, unresolved 0, across 1 part(s)"));
                Assert.That(log, Does.Contain("XNC id=10: removed doublicated <bf x=\"dx-32\" y=\"100\" dp=\"10\" name=\"Bore8_1\" />"));
                Assert.That(log, Does.Not.Contain("(id=3)"));

                Assert.That(program.Elements("bf").Select(b => $"{b.Attribute("x")!.Value}/{b.Attribute("dp")!.Value}"), Is.EqualTo(new[] { "968/10", "968/12", "-20/10" }));
                Assert.That(program.Elements("bl").Single().Attribute("z")!.Value, Is.EqualTo("9"));
                Assert.That(program.Elements("gr").Select(g => g.Attribute("c")!.Value), Is.EqualTo(new[] { "1", "1" }));
                Assert.That(program.Elements("ms").Count(), Is.EqualTo(1));
                Assert.That(program.Elements("ml").Count(), Is.EqualTo(2));
                Assert.That(program.Elements("mr").Count(), Is.EqualTo(1));
                Assert.That(program.Elements("me").Select(m => m.Attribute("fwd")!.Value), Is.EqualTo(new[] { "true", "false" }));
                Assert.That(program.Elements("tool").Select(t => t.Attribute("name")!.Value), Is.EqualTo(new[] { "Bore8", "Cut4", "Mill10" }));
            });
        }

        [Test]
        public void CleanOperations_BothCleanings_CountsAnOutsideRepeatOnceAsOutside()
        {
            var (_, log, path) = Clean(OperationKinds.All, OperationKinds.All, 2);

            Assert.Multiple(() =>
            {
                Assert.That(log, Does.Contain(
                    "removed 2 outside (2 bore(s), 0 groove(s), 0 mill(s)), 6 doublicated (2 bore(s), 1 groove(s), 3 mill(s)), 1 tool(s) removed"));
                Assert.That(ReadProgram(path, "10").Elements("bf").Count(), Is.EqualTo(2));
                Assert.That(XDocument.Load(path).Root!.Attribute("description")!.Value,
                    Does.Contain("cleaned outside bores, grooves, mills; doublicated bores, grooves, mills"));
            });
        }

        [Test]
        public void CleanOperations_OnlySelectedKinds_LeavesOtherKindsUntouched()
        {
            var (_, log, path) = Clean(OperationKinds.None, OperationKinds.Grooves, 2);
            var program = ReadProgram(path, "10");

            Assert.Multiple(() =>
            {
                Assert.That(log, Does.Contain("removed 1 doublicated (0 bore(s), 1 groove(s), 0 mill(s)), 0 tool(s) removed"));
                Assert.That(program.Elements("bf").Count(), Is.EqualTo(5));
                Assert.That(program.Elements("me").Count(), Is.EqualTo(3));
            });
        }

        [Test]
        public void CleanOperations_NothingDuplicated_ReturnsFalseAndSavesNothing()
        {
            var (result, log, _) = Clean(OperationKinds.Bores, OperationKinds.All, 3);

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.False);
                Assert.That(log, Does.Contain("No outside bores or doublicated bores, grooves, mills found (unresolved 0)."));
                Assert.That(Directory.GetFiles(TempDirectory, "*_cln*.project"), Is.Empty);
            });
        }
    }
}
