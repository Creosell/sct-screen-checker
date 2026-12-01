using ScreenChecker.Models;

namespace ScreenChecker.UnitTests.ModelsTests
{
    [TestFixture]
    public class PrimaryReferenceTests
    {
        private static SpecCheck Check(string key, double? typ) =>
            new(key, null, typ is null ? null : typ - 0.03, typ, typ is null ? null : typ + 0.03, SpecStatus.Pending, [], []);

        private static SpecEvaluation Evaluation(params SpecCheck[] checks) => new(SpecVerdict.Pass, false, checks);

        private static SpecCheck[] AllChecks() =>
        [
            Check("Red_x", 0.659), Check("Red_y", 0.321),
            Check("Green_x", 0.270), Check("Green_y", 0.584),
            Check("Blue_x", 0.136), Check("Blue_y", 0.094),
            Check("White_x", 0.283), Check("White_y", 0.290)
        ];

        [Test]
        public void FromEvaluation_TakesTheTypicalValuesOfTheSpecification()
        {
            var reference = PrimaryReference.FromEvaluation(Evaluation(AllChecks()));

            Assert.That(reference, Is.EqualTo(new PrimaryReference((0.659, 0.321), (0.270, 0.584), (0.136, 0.094), (0.283, 0.290))));
        }

        [Test]
        public void FromEvaluation_MissingCheck_GivesNothing()
        {
            var checks = AllChecks().Where(check => check.Key != "Blue_y").ToArray();

            Assert.That(PrimaryReference.FromEvaluation(Evaluation(checks)), Is.Null);
        }

        [Test]
        public void FromEvaluation_CheckWithoutTypicalValue_GivesNothing()
        {
            var checks = AllChecks().Select(check => check.Key == "White_x" ? Check("White_x", null) : check).ToArray();

            Assert.That(PrimaryReference.FromEvaluation(Evaluation(checks)), Is.Null);
        }

        [TestCase(MeasurementLocation.RedColor, 0.1, 0.2)]
        [TestCase(MeasurementLocation.GreenColor, 0.3, 0.4)]
        [TestCase(MeasurementLocation.BlueColor, 0.5, 0.6)]
        [TestCase(MeasurementLocation.WhiteColor, 0.7, 0.8)]
        [TestCase(MeasurementLocation.TopLeft, 0.7, 0.8)]
        public void For_GivesThePointOfTheLocation(MeasurementLocation location, double x, double y)
        {
            var reference = new PrimaryReference((0.1, 0.2), (0.3, 0.4), (0.5, 0.6), (0.7, 0.8));

            Assert.That(reference.For(location.ToString()), Is.EqualTo((x, y)));
        }
    }
}
