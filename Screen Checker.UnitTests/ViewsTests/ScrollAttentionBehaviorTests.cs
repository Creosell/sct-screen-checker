using ScreenChecker.Views.Behaviors;
using static ScreenChecker.Views.Behaviors.ScrollAttentionBehavior;

namespace ScreenChecker.UnitTests.ViewsTests
    {
    /// <summary>
    /// Which rows the attention strips of a list count: a row that is mostly out of view (less than half of its height shows) is hidden,
    /// a row that shows only a sliver at the edge used to count as visible and kept the strip away.
    /// </summary>
    [TestFixture]
    public class ScrollAttentionBehaviorTests
        {
        private const double Height = 40;
        private const double Viewport = 200;

        [TestCase(-100.0, RowPlacement.Above, TestName = "Classify_RowEntirelyAbove_IsAbove")]
        [TestCase(-40.0, RowPlacement.Above, TestName = "Classify_RowEndingAtTheTopEdge_IsAbove")]
        [TestCase(-36.0, RowPlacement.Above, TestName = "Classify_RowShowingASliverAtTheTop_IsAbove")]
        [TestCase(-21.0, RowPlacement.Above, TestName = "Classify_RowShowingLessThanHalfAtTheTop_IsAbove")]
        [TestCase(-20.0, RowPlacement.Visible, TestName = "Classify_RowShowingExactlyHalfAtTheTop_IsVisible")]
        [TestCase(-19.0, RowPlacement.Visible, TestName = "Classify_RowShowingMoreThanHalfAtTheTop_IsVisible")]
        [TestCase(0.0, RowPlacement.Visible, TestName = "Classify_RowAtTheTopEdge_IsVisible")]
        [TestCase(80.0, RowPlacement.Visible, TestName = "Classify_RowInTheMiddle_IsVisible")]
        [TestCase(160.0, RowPlacement.Visible, TestName = "Classify_RowEndingAtTheBottomEdge_IsVisible")]
        [TestCase(179.0, RowPlacement.Visible, TestName = "Classify_RowShowingMoreThanHalfAtTheBottom_IsVisible")]
        [TestCase(180.0, RowPlacement.Visible, TestName = "Classify_RowShowingExactlyHalfAtTheBottom_IsVisible")]
        [TestCase(181.0, RowPlacement.Below,TestName = "Classify_RowShowingLessThanHalfAtTheBottom_IsBelow")]
        [TestCase(196.0, RowPlacement.Below, TestName = "Classify_RowShowingASliverAtTheBottom_IsBelow")]
        [TestCase(200.0, RowPlacement.Below, TestName = "Classify_RowStartingAtTheBottomEdge_IsBelow")]
        [TestCase(300.0, RowPlacement.Below, TestName = "Classify_RowEntirelyBelow_IsBelow")]
        public void Classify_PlacesARow(double top, RowPlacement expected) =>
            Assert.That(Classify(top, Height, Viewport), Is.EqualTo(expected));

        [TestCase(-500.0)]
        [TestCase(0.0)]
        [TestCase(500.0)]
        public void Classify_RowWithoutHeight_IsVisible(double top) =>
            Assert.That(Classify(top, 0, Viewport), Is.EqualTo(RowPlacement.Visible));
        }
    }
