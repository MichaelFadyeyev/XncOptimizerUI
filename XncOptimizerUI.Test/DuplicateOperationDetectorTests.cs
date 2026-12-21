using System.Xml.Linq;
using XncOptimizerUI.MVVM.Models.Xnc;
using XncOptimizerUI.Services.Xnc.Duplicates;

namespace XncOptimizerUI.Test
{
    /// <summary>
    /// <see cref="DuplicateOperationDetector"/> on pairs of elements in a 1000 x 600 x 18 program:
    /// which pairs count as the same operation, and which only look alike.
    /// </summary>
    [TestFixture]
    public class DuplicateOperationDetectorTests
    {
        private static XElement Program(string elements) => XElement.Parse(
            "<program dx='1000' dy='600' dz='18'>"
            + "<tool name='A8' d='8'/><tool name='B8' d='8'/><tool name='C5' d='5'/><var name='edge' type='double' expr='dx-32'/>"
            + elements
            + "</program>");

        private static (int Found, int Unresolved) Find(string elements, OperationKinds kinds = OperationKinds.All)
        {
            var detected = DuplicateOperationDetector.Find(Program(elements), kinds);

            return (detected.Found.Count, detected.Unresolved.Count);
        }

        // Bores
        [TestCase("<bf x='968' y='50' dp='10' name='A8'/><bf x='dx-32' y='50' dp='10' name='A8'/>", TestName = "Duplicate_BoreByExpression")]
        [TestCase("<bf x='968' y='50' dp='10' name='A8'/><bf x='edge' y='50' dp='10' name='A8'/>", TestName = "Duplicate_BoreByVariable")]
        [TestCase("<bf x='8' y='50' dp='10' name='A8'/><bf x='tool.dia' y='50' dp='10' name='B8'/>", TestName = "Duplicate_BoreWithOtherToolOfSameDiameter")]
        [TestCase("<bf x='8' y='50' dp='10' name='A8'/><bf x='8' y='50' dp='10' ac='1' as='32' av='true' name='A8'/>", TestName = "Duplicate_BoreArrayOfOneIsASingleBore")]
        [TestCase("<bf x='8' y='50' dp='10' ac='3' as='32' name='A8'/><bf x='8' y='50' dp='10' ac='3' as='32' av='false' name='A8'/>", TestName = "Duplicate_BoreArray")]
        [TestCase("<br y='50' z='9' dp='10' name='A8'/><br y='50' m='true' dp='10' name='A8'/>", TestName = "Duplicate_EdgeBoreInTheMiddle")]
        // Grooves
        [TestCase("<gr x1='0' y1='50' x2='dx' y2='50' dp='5' t='4' c='0' p='0' name='A8'/><gr x1='0' y1='50' x2='1000' y2='50' dp='5' t='4' c='0' comment='x' name='A8'/>", TestName = "Duplicate_Groove")]
        [TestCase("<gr x1='50' y1='0' x2='50' y2='600' dp='5' t='4' c='0' p='0' name='A8'/><gr x1='50' y1='600' x2='50' y2='0' dp='5' t='4' c='0' p='0' name='A8'/>", TestName = "Duplicate_GrooveReversed")]
        [TestCase("<gr x1='0' y1='50' x2='99' y2='50' dp='5' t='4' c='1' p='0' name='A8'/><gr x1='99' y1='50' x2='0' y2='50' dp='5' t='4' c='2' p='0' name='A8'/>", TestName = "Duplicate_GrooveReversedWithSwappedSide")]
        [TestCase("<gr x1='0' y1='0' x2='99' y2='0' z='9' dp='5' t='4' c='0' p='3' name='A8'/><gr x1='99' y1='0' x2='0' y2='0' z='dz/2' dp='5' t='4' c='0' p='3' name='A8'/>", TestName = "Duplicate_EdgeGrooveReversed")]
        // Mills
        [TestCase("<ms x='0' y='0' dp='5' c='0' name='A8'/><ml x='9' y='0'/><ms x='0' y='0' dp='5' c='0' in='1' fwd='false' name='A8'/><ml x='9' y='0' dp='5'/>", TestName = "Duplicate_ContourIgnoringLeadInAndTravel")]
        [TestCase("<ms x='0' y='0' dp='5' c='1' name='A8'/><ml x='9' y='0'/><ms x='0' y='0' dp='5' c='2' fwd='false' name='A8'/><ml x='9' y='0'/>", TestName = "Duplicate_OpenContourWithToolOnTheSameSide")]
        [TestCase("<ms x='0' y='0' dp='5' c='0' name='A8'/><mac x='20' y='0' cx='10' cy='0' dir='true'/><ms x='0' y='0' dp='5' c='0' name='A8'/><ma x='20' y='0' r='10' dir='true'/>", TestName = "Duplicate_ArcByCentreAndByRadius")]
        [TestCase("<mr x='50' y='50' l='20' w='10' a='30' r='1' dp='5' c='3' name='A8'/><mr x='50' y='50' l='20' w='10' a='-150' r='1' dp='5' c='3' sxy='4' name='A8'/>", TestName = "Duplicate_RectangleTurnedByHalfATurn")]
        [TestCase("<me x='50' y='50' l='20' w='10' a='0' dp='5' c='1' fwd='true' name='A8'/><me x='50' y='50' l='20' w='10' a='0' dp='5' c='2' fwd='false' name='A8'/>", TestName = "Duplicate_EllipseWithToolOnTheSameSide")]
        public void Find_SameOperation_ReportsTheSecondOne(string elements)
        {
            Assert.That(Find(elements), Is.EqualTo((1, 0)));
        }

        // Bores
        [TestCase("<bf x='8' y='50' dp='10' name='A8'/><bf x='8' y='50' dp='11' name='A8'/>", TestName = "Different_BoreDepth")]
        [TestCase("<bf x='8' y='50' dp='10' name='A8'/><bf x='8' y='50' dp='10' name='C5'/>", TestName = "Different_BoreDiameter")]
        [TestCase("<bf x='8' y='50' dp='10' name='A8'/><bf x='8.01' y='50' dp='10' name='A8'/>", TestName = "Different_BorePosition")]
        [TestCase("<bl y='50' z='9' dp='10' name='A8'/><br y='50' z='9' dp='10' name='A8'/>", TestName = "Different_BoreSurface")]
        [TestCase("<bf x='8' y='50' dp='10' ac='2' as='32' name='A8'/><bf x='8' y='50' dp='10' name='A8'/>", TestName = "Different_BoreArrayAndItsFirstHole")]
        [TestCase("<bf x='8' y='50' dp='10' ac='2' as='32' name='A8'/><bf x='8' y='50' dp='10' ac='2' as='32' av='true' name='A8'/>", TestName = "Different_BoreArrayDirection")]
        // Grooves
        [TestCase("<gr x1='0' y1='50' x2='99' y2='50' dp='5' t='4' c='0' name='A8'/><gr x1='0' y1='50' x2='99' y2='50' dp='5' t='3' c='0' name='A8'/>", TestName = "Different_GrooveWidth")]
        [TestCase("<gr x1='0' y1='50' x2='99' y2='50' dp='5' t='4' c='1' name='A8'/><gr x1='99' y1='50' x2='0' y2='50' dp='5' t='4' c='1' name='A8'/>", TestName = "Different_GrooveReversedOnTheOtherSide")]
        [TestCase("<gr x1='0' y1='0' x2='99' y2='0' z='9' dp='5' t='4' c='1' p='3' name='A8'/><gr x1='99' y1='0' x2='0' y2='0' z='9' dp='5' t='4' c='2' p='3' name='A8'/>", TestName = "Different_SidedEdgeGrooveReversed")]
        [TestCase("<gr x1='0' y1='0' x2='99' y2='0' z='9' dp='5' t='4' c='0' p='3' name='A8'/><gr x1='0' y1='0' x2='99' y2='0' z='9' dp='5' t='4' c='0' p='4' name='A8'/>", TestName = "Different_GroovePlane")]
        // Mills
        [TestCase("<ms x='0' y='0' dp='5' c='0' name='A8'/><ml x='9' y='0'/><ms x='0' y='0' dp='5' c='0' name='A8'/><ml x='9' y='0' dp='6'/>", TestName = "Different_ContourSegmentDepth")]
        [TestCase("<ms x='0' y='0' dp='5' c='1' name='A8'/><ml x='9' y='0'/><ms x='0' y='0' dp='5' c='1' fwd='false' name='A8'/><ml x='9' y='0'/>", TestName = "Different_OpenContourWithToolOnTheOtherSide")]
        [TestCase("<ms x='0' y='0' dp='5' c='0' name='A8'/><ml x='9' y='0'/><ms x='0' y='0' dp='5' c='0' name='A8'/><ml x='9' y='0'/><ml x='9' y='9'/>", TestName = "Different_ContourLength")]
        [TestCase("<ms x='0' y='0' dp='5' c='0' name='A8'/><mac x='20' y='0' cx='10' cy='0' dir='true'/><ms x='0' y='0' dp='5' c='0' name='A8'/><mac x='20' y='0' cx='10' cy='0' dir='false'/>", TestName = "Different_ArcDirection")]
        [TestCase("<mr x='50' y='50' l='20' w='10' a='0' r='0' dp='5' c='3' name='A8'/><mr x='50' y='50' l='20' w='10' a='0' r='2' dp='5' c='3' name='A8'/>", TestName = "Different_RectangleCornerRadius")]
        [TestCase("<mr x='50' y='50' l='20' w='10' a='0' r='0' dp='5' c='3' name='A8'/><me x='50' y='50' l='20' w='10' a='0' dp='5' c='3' name='A8'/>", TestName = "Different_RectangleAndEllipse")]
        public void Find_DifferentOperations_ReportsNothing(string elements)
        {
            Assert.That(Find(elements), Is.EqualTo((0, 0)));
        }

        [Test]
        public void Find_ClosedContour_ToolSideIgnoresTravel()
        {
            const string Segments = "<ml x='9' y='0'/><ml x='9' y='9'/><ml x='0' y='0'/>";

            Assert.That(
                Find($"<ms x='0' y='0' dp='5' c='1' fwd='true' name='A8'/>{Segments}<ms x='0' y='0' dp='5' c='1' fwd='false' name='A8'/>{Segments}"),
                Is.EqualTo((1, 0)));
        }

        [Test]
        public void Find_SeveralRepeats_KeepsTheFirst()
        {
            var program = Program("<bf x='8' y='50' dp='10' comment='first' name='A8'/><bf x='8' y='50' dp='10' name='A8'/><bf x='8' y='50' dp='10' name='B8'/>");

            var found = DuplicateOperationDetector.Find(program, OperationKinds.Bores).Found;

            Assert.That(found.Select(f => f.Element), Is.EqualTo(program.Elements("bf").Skip(1)));
        }

        [Test]
        public void Find_UnresolvableRepeats_AreKeptAndReturnedAsUnresolved()
        {
            Assert.Multiple(() =>
            {
                Assert.That(Find("<bf x='8' y='50' dp='10' name='None'/><bf x='8' y='50' dp='10' name='None'/>"), Is.EqualTo((0, 2)), "unknown tool");
                Assert.That(Find("<bf x='foo' y='50' dp='10' name='A8'/><bf x='foo' y='50' dp='10' name='A8'/>"), Is.EqualTo((0, 2)), "unknown symbol");
            });
        }

        [Test]
        public void Find_ChecksOnlySelectedKinds()
        {
            const string Bores = "<bf x='8' y='50' dp='10' name='A8'/><bf x='8' y='50' dp='10' name='A8'/>";

            Assert.That(Find(Bores, OperationKinds.Grooves | OperationKinds.Mills), Is.EqualTo((0, 0)));
        }
    }
}
