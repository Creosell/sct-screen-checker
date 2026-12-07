using ScreenChecker.Models;

namespace ScreenChecker.UnitTests.ModelsTests
    {
    [TestFixture]
    public class ColorAnalyzerModelTests
        {
        [TestCase("CA-210", ColorAnalyzerModel.CA310, ColorAnalyzerModel.CA210)]
        [TestCase("ca-510", ColorAnalyzerModel.CA410, ColorAnalyzerModel.CA510)]
        [TestCase("CA-310", ColorAnalyzerModel.CA310, ColorAnalyzerModel.CA310)]
        [TestCase("CA-410", ColorAnalyzerModel.CA410, ColorAnalyzerModel.CA410)]
        [TestCase("CA210", ColorAnalyzerModel.CA310, ColorAnalyzerModel.CA210)]
        [TestCase("CA-527", ColorAnalyzerModel.CA410, ColorAnalyzerModel.CA410)]
        [TestCase("CA-100Plus", ColorAnalyzerModel.CA310, ColorAnalyzerModel.CA310)]
        [TestCase("", ColorAnalyzerModel.CA410, ColorAnalyzerModel.CA410)]
        [TestCase(null, ColorAnalyzerModel.CA310, ColorAnalyzerModel.CA310)]
        [TestCase("???", ColorAnalyzerModel.CA310, ColorAnalyzerModel.CA310)]
        public void FromCaType_RecognizesTheModelOrKeepsTheFamily(string? caType, ColorAnalyzerModel family, ColorAnalyzerModel expected)
            {
            Assert.That(ColorAnalyzerModelExtensions.FromCaType(caType, family), Is.EqualTo(expected));
            }

        [TestCase(ColorAnalyzerModel.CA210, ColorAnalyzerModel.CA310)]
        [TestCase(ColorAnalyzerModel.CA310, ColorAnalyzerModel.CA310)]
        [TestCase(ColorAnalyzerModel.CA410, ColorAnalyzerModel.CA410)]
        [TestCase(ColorAnalyzerModel.CA510, ColorAnalyzerModel.CA410)]
        [TestCase(ColorAnalyzerModel.Unknown, ColorAnalyzerModel.Unknown)]
        public void GetFamily_MapsTheModelToItsSdkFamily(ColorAnalyzerModel model, ColorAnalyzerModel expected)
            {
            Assert.That(model.GetFamily(), Is.EqualTo(expected));
            }

        [Test]
        public void ToDisplayName_IsNamedForEveryModelButUnknown()
            {
            foreach (var model in Enum.GetValues<ColorAnalyzerModel>().Where(m => m != ColorAnalyzerModel.Unknown))
                {
                Assert.That(model.ToDisplayName(), Is.Not.EqualTo("—"), model.ToString());
                }
            }

        [Test]
        public void Ca210AndCa510_TakeTheCapabilitiesOfTheirFamily()
            {
            Assert.That(AnalyzerCapabilities.GetSyncModes(ColorAnalyzerModel.CA210), Is.EqualTo(AnalyzerCapabilities.GetSyncModes(ColorAnalyzerModel.CA310)));
            Assert.That(AnalyzerCapabilities.GetSyncModes(ColorAnalyzerModel.CA510), Is.EqualTo(AnalyzerCapabilities.GetSyncModes(ColorAnalyzerModel.CA410)));
            Assert.That(AnalyzerCapabilities.GetFrequencyRange(ColorAnalyzerModel.CA210), Is.EqualTo(AnalyzerCapabilities.GetFrequencyRange(ColorAnalyzerModel.CA310)));
            Assert.That(AnalyzerCapabilities.GetFrequencyRange(ColorAnalyzerModel.CA510), Is.EqualTo(AnalyzerCapabilities.GetFrequencyRange(ColorAnalyzerModel.CA410)));
            }
        }
    }
