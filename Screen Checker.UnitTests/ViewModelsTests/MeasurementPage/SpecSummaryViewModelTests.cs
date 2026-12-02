using System.Globalization;
using ScreenChecker.Models;
using ScreenChecker.Services;
using ScreenChecker.ViewModels.MeasurementPage;

namespace ScreenChecker.UnitTests.ViewModelsTests.MeasurementPage
    {
    [TestFixture]
    public class SpecSummaryViewModelTests
        {
        private MeasurementStatusService _statuses;
        private List<string> _log;
        private List<LogSeverity> _severities;
        private SpecSummaryViewModel _summary;
        private CultureInfo _culture;

        [SetUp]
        public void Setup()
            {
            _culture = CultureInfo.CurrentUICulture;
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            _statuses = new MeasurementStatusService();
            _log = [];
            _severities = [];
            _summary = new SpecSummaryViewModel(_statuses, (message, severity) =>
                {
                _log.Add(message);
                _severities.Add(severity);
                });
            }

        [TearDown]
        public void TearDown() => CultureInfo.CurrentUICulture = _culture;

        private static SpecCheck Check(string key, double? value, SpecStatus status, double? min = null, double? typ = null, double? max = null, params string[] locations) =>
            new(key, value, min, typ, max, status, locations, status == SpecStatus.Pending ? locations : []);

        private static SpecEvaluation Evaluation(SpecVerdict verdict, bool complete, params SpecCheck[] checks) => new(verdict, complete, checks);

        private MeasurementStatus Status(MeasurementLocation location) => _statuses.GetStatus(location);

        [Test]
        public void Show_ListsMetricsWithoutCoordinatesAndFormatsThem()
            {
            _summary.Show(Evaluation(SpecVerdict.Warn, false,
                Check("Brightness", 348, SpecStatus.Warning, 320, 360, null, "WhiteColor"),
                Check("Contrast", null, SpecStatus.Pending, 4125, 5500, null, "WhiteColor", "BlackColor"),
                Check("Red_x", 0.701, SpecStatus.Pass, 0.612, 0.672, 0.732, "RedColor")), 3, 14);

            Assert.That(_summary.Rows.Select(r => r.Name), Is.EqualTo(new[] { "Brightness (cd/m²)", "Contrast ratio" }));
            Assert.That(_summary.Rows[0].ValueText, Is.EqualTo("348"));
            Assert.That(_summary.Rows[0].SpecText, Is.EqualTo("min 320 · typ 360"));
            Assert.That(_summary.Rows[1].ValueText, Is.EqualTo("—"));
            Assert.That(_summary.Rows[1].ToolTip, Does.Contain("White").And.Contain("Black"));
            Assert.That(_summary.ProgressText, Is.EqualTo("3 of 14 points"));
            }

        [Test]
        public void Show_RowsWithNothingToAddHaveNoToolTip()
            {
            _summary.Show(Evaluation(SpecVerdict.Pass, true,
                Check("Brightness", 400, SpecStatus.Pass, 320, 360, null, "Center"),
                Check("Temperature", null, SpecStatus.Unavailable, 7300, null, 11300, "Center")), 1, 13);

            Assert.That(_summary.Rows.Select(r => r.ToolTip), Is.All.Null);
            }

        [TestCase(SpecVerdict.Fail, true, "Fail")]
        [TestCase(SpecVerdict.Warn, false, "Warning")]
        [TestCase(SpecVerdict.Pass, true, "No issues")]
        [TestCase(SpecVerdict.Pass, false, "No issues yet")]
        public void Show_BuildsTheVerdictText(SpecVerdict verdict, bool complete, string expected)
            {
            _summary.Show(Evaluation(verdict, complete), 0, 13);

            Assert.That(_summary.VerdictText, Is.EqualTo(expected));
            Assert.That(_summary.Verdict, Is.EqualTo(verdict));
            }

        [Test]
        public void Show_NamesGamutMetricsBySpaceMethodAndDiagram()
            {
            _summary.Show(Evaluation(SpecVerdict.Pass, true,
                Check("Cg_rgb_area", 104.4, SpecStatus.Pass, 98, 100, null, "RedColor", "GreenColor", "BlueColor"),
                Check("Cg_dcip3_uv", 90, SpecStatus.Pass, 88, null, null, "RedColor", "GreenColor", "BlueColor")), 3, 13);

            Assert.That(_summary.Rows.Select(r => r.Name), Is.EqualTo(new[] { "sRGB gamut area (CIE 1931)", "DCI-P3 gamut coverage (CIE 1976)" }));
            }

        [Test]
        public void Show_PutsBadgesOnEveryPointOfACheckOfUpToThreePoints()
            {
            foreach (var location in new[] { MeasurementLocation.WhiteColor, MeasurementLocation.RedColor, MeasurementLocation.GreenColor, MeasurementLocation.BlueColor, MeasurementLocation.BlackColor })
                {
                Status(location).IsPassed = true;
                }

            _summary.Show(Evaluation(SpecVerdict.Fail, true,
                Check("Brightness", 348, SpecStatus.Warning, 320, 360, null, "WhiteColor"),
                Check("Red_x", 0.701, SpecStatus.Fail, 0.612, 0.672, 0.689, "RedColor"),
                Check("Contrast", 4789, SpecStatus.Fail, 5000, null, null, "WhiteColor", "BlackColor"),
                Check("Cg_rgb_area", 80, SpecStatus.Warning, 70, 90, null, "RedColor", "GreenColor", "BlueColor")), 5, 14);

            Assert.Multiple(() =>
                {
                Assert.That(Status(MeasurementLocation.WhiteColor).SpecBadge, Is.EqualTo(SpecStatus.Fail), "its own remark and the contrast: the worst one shows");
                Assert.That(Status(MeasurementLocation.BlackColor).SpecBadge, Is.EqualTo(SpecStatus.Fail), "the black point takes part in the contrast");
                Assert.That(Status(MeasurementLocation.RedColor).SpecBadge, Is.EqualTo(SpecStatus.Fail));
                Assert.That(Status(MeasurementLocation.GreenColor).SpecBadge, Is.EqualTo(SpecStatus.Warning), "the green point takes part in the gamut");
                Assert.That(Status(MeasurementLocation.BlueColor).SpecBadge, Is.EqualTo(SpecStatus.Warning));
                });
            }

        [Test]
        public void Show_BadgeTooltipOfACompositeCheckNamesItsPoints()
            {
            Status(MeasurementLocation.BlackColor).IsPassed = true;

            _summary.Show(Evaluation(SpecVerdict.Fail, true,
                Check("Contrast", 4789, SpecStatus.Fail, 5000, null, null, "WhiteColor", "BlackColor")), 2, 14);

            Assert.That(Status(MeasurementLocation.BlackColor).SpecTooltip, Is.EqualTo("Contrast ratio 4789 < min 5000 (White + Black)"));
            }

        [Test]
        public void Show_NoBadgesForACheckOfManyPoints()
            {
            Status(MeasurementLocation.Center).IsPassed = true;
            Status(MeasurementLocation.TopLeft).IsPassed = true;
            string[] nine = ["TopLeft", "TopCenter", "TopRight", "MiddleLeft", "Center", "MiddleRight", "BottomLeft", "BottomCenter", "BottomRight"];

            _summary.Show(Evaluation(SpecVerdict.Fail, true, Check("Brightness_uniformity", 60, SpecStatus.Fail, 65, 70, null, nine)), 9, 14);

            Assert.That(Status(MeasurementLocation.Center).SpecBadge, Is.EqualTo(SpecStatus.Pass), "the uniformity over nine points says nothing about one of them: the table shows it");
            }

        private static string Describe(SaveRepeat repeat) =>
            $"{string.Join(", ", repeat.Points.Select(point => $"{point.Name} {point.Attempts}×"))} | {repeat.Parameter} | {repeat.Value} | {repeat.Limit} | {repeat.Status}";

        [Test]
        public void BuildSaveConfirmation_ACompositeCheckAsksToMeasureOnlyWhenAPointHasFewerThanThreeAttempts()
            {
            SpecEvaluation Contrast(int white, int black) => Evaluation(SpecVerdict.Fail, true,
                Check("Contrast", 3000, SpecStatus.Fail, 4125, 5500, null, "WhiteColor", "BlackColor")) with
                {
                Attempts = new Dictionary<string, SpecAttemptInfo> { ["WhiteColor"] = new(white, 0, true), ["BlackColor"] = new(black, 0, true) }
                };

            _summary.Show(Contrast(1, 3), 2, 14);
            var few = _summary.BuildSaveConfirmation(false)!;
            _summary.Reset();
            _summary.Show(Contrast(3, 3), 2, 14);
            var enough = _summary.BuildSaveConfirmation(false)!;

            Assert.Multiple(() =>
                {
                Assert.That(Describe(few.Repeat.Single()), Is.EqualTo("White 1× | Contrast ratio | 3000 | min 4125 | Fail"), "only the point that has fewer than three attempts is named");
                Assert.That(few.Remarks, Is.Empty);
                Assert.That(enough.Repeat, Is.Empty, "both points have three attempts: they are not asked to be measured again");
                Assert.That(enough.Remarks.Single(), Is.EqualTo(new SaveRemark("Contrast ratio", "3000", "min 4125", SpecStatus.Fail)));
                });
            }

        [TestCase("Delta_e", 5.0, 4.0, 3.0, 2.0, true, "ΔE 5 > min 4")]
        [TestCase("Delta_e", 3.5, 4.0, 3.0, 2.0, false, "ΔE 3.5 > typ 3")]
        [TestCase("Black_luminance", 0.4, null, 0.2, 0.3, true, "Black luminance (cd/m²) 0.4 > max 0.3")]
        [TestCase("Black_luminance", 0.25, null, 0.2, 0.3, false, "Black luminance (cd/m²) 0.25 > typ 0.2")]
        public void LowerIsBetterMetrics_ReadTheBoundsTheOtherWayRound(string key, double value, double? min, double? typ, double? max, bool fail, string expected)
            {
            var status = fail ? SpecStatus.Fail : SpecStatus.Warning;

            _summary.Show(Evaluation(status == SpecStatus.Fail ? SpecVerdict.Fail : SpecVerdict.Warn, true, Check(key, value, status, min, typ, max, "Center")), 1, 13);

            Assert.That(_log.Single(), Does.StartWith(expected));
            }

        [Test]
        public void Show_BadgeTooltipListsFailuresFirstAndSaysWhatIsWrong()
            {
            Status(MeasurementLocation.Center).IsPassed = true;

            _summary.Show(Evaluation(SpecVerdict.Fail, true,
                Check("Brightness", 348, SpecStatus.Warning, 320, 360, null, "Center"),
                Check("Temperature", 11500, SpecStatus.Fail, 7300, null, 11300, "Center")), 1, 13);

            var status = Status(MeasurementLocation.Center);
            Assert.That(status.SpecRemark, Is.EqualTo(SpecStatus.Fail));
            Assert.That(status.SpecTooltip.Split(Environment.NewLine), Is.EqualTo(new[]
                {
                "Color temperature (K) 11500 > max 11300",
                "Brightness (cd/m²) 348 < typ 360"
                }));
            }

        [Test]
        public void Badge_IsHiddenWhileThePointHoldsNoAcceptedMeasurement()
            {
            var center = Status(MeasurementLocation.Center);
            center.IsPassed = true;
            _summary.Show(Evaluation(SpecVerdict.Fail, true, Check("Brightness", 1, SpecStatus.Fail, 320, null, null, "Center")), 1, 13);
            Assert.That(center.SpecBadge, Is.EqualTo(SpecStatus.Fail));

            center.IsPassed = null;
            Assert.That(center.SpecBadge, Is.EqualTo(SpecStatus.Pass), "while measuring");

            center.IsPassed = false;
            Assert.That(center.SpecBadge, Is.EqualTo(SpecStatus.Pass), "after a failed measurement");

            center.IsPassed = true;
            Assert.That(center.SpecBadge, Is.EqualTo(SpecStatus.Fail), "after an accepted one the remark is shown again");
            }

        [Test]
        public void Show_ClearsBadgesOfPointsThatNoLongerHaveRemarks()
            {
            Status(MeasurementLocation.Center).IsPassed = true;
            _summary.Show(Evaluation(SpecVerdict.Fail, true, Check("Brightness", 1, SpecStatus.Fail, 320, null, null, "Center")), 1, 13);

            _summary.Show(Evaluation(SpecVerdict.Pass, true, Check("Brightness", 400, SpecStatus.Pass, 320, null, null, "Center")), 1, 13);

            Assert.That(Status(MeasurementLocation.Center).SpecRemark, Is.EqualTo(SpecStatus.Pass));
            Assert.That(Status(MeasurementLocation.Center).SpecTooltip, Is.Empty);
            }

        [Test]
        public void Show_LogsADeviationOnlyWhenItIsNewOrChanged()
            {
            var warning = Evaluation(SpecVerdict.Warn, false, Check("Brightness", 348, SpecStatus.Warning, 320, 360, null, "Center"));
            var failure = Evaluation(SpecVerdict.Fail, false, Check("Brightness", 300, SpecStatus.Fail, 320, 360, null, "Center"));

            _summary.Show(warning, 1, 13);
            _summary.Show(warning, 2, 13);
            _summary.Show(failure, 2, 13);

            Assert.That(_log, Is.EqualTo(new[] { "Brightness (cd/m²) 348 < typ 360", "Brightness (cd/m²) 300 < min 320. Repeat the measurement" }));
            }

        [Test]
        public void Show_LogsWarningsAndFailuresWithTheirSeverity()
            {
            _summary.Show(Evaluation(SpecVerdict.Fail, false,
                Check("Brightness", 348, SpecStatus.Warning, 320, 360, null, "Center"),
                Check("Red_x", 0.701, SpecStatus.Fail, 0.612, 0.672, 0.689, "RedColor")), 2, 13);

            Assert.That(_severities, Is.EqualTo(new[] { LogSeverity.Warning, LogSeverity.Error }));
            }

        [Test]
        public void Show_DoesNotLogPassingOrPendingChecks()
            {
            _summary.Show(Evaluation(SpecVerdict.Pass, false,
                Check("Brightness", 400, SpecStatus.Pass, 320, 360, null, "Center"),
                Check("Contrast", null, SpecStatus.Pending, 4000, null, null, "WhiteColor", "BlackColor")), 1, 13);

            Assert.That(_log, Is.Empty);
            }

        [Test]
        public void ShowMessage_ReplacesTheTableAndTheBadges()
            {
            Status(MeasurementLocation.Center).IsPassed = true;
            _summary.Show(Evaluation(SpecVerdict.Fail, true, Check("Brightness", 1, SpecStatus.Fail, 320, null, null, "Center")), 1, 13);

            _summary.ShowMessage("Select a configuration");

            Assert.That(_summary.Rows, Is.Empty);
            Assert.That(_summary.VerdictText, Is.Empty);
            Assert.That(_summary.HintText, Is.EqualTo("Select a configuration"));
            Assert.That(Status(MeasurementLocation.Center).SpecRemark, Is.EqualTo(SpecStatus.Pass));
            Assert.That(_summary.Evaluation, Is.Null);
            }

        [Test]
        public void Reset_ForgetsLoggedDeviationsSoTheyAreReportedAgain()
            {
            var failure = Evaluation(SpecVerdict.Fail, false, Check("Brightness", 300, SpecStatus.Fail, 320, null, null, "Center"));
            _summary.Show(failure, 1, 13);

            _summary.Reset();
            _summary.Show(failure, 1, 13);

            Assert.That(_log, Has.Count.EqualTo(2));
            }

        [Test]
        public void BuildSaveConfirmation_SplitsTheRepeatsFromTheRemarksAndListsFailuresBeforeWarnings()
            {
            _summary.Show(Evaluation(SpecVerdict.Fail, true,
                Check("Brightness", 348, SpecStatus.Warning, 320, 360, null, "Center"),
                Check("Contrast", 4789, SpecStatus.Warning, 4125, 5500, null, "WhiteColor", "BlackColor"),
                Check("Red_x", 0.701, SpecStatus.Fail, 0.612, 0.672, 0.689, "RedColor"),
                Check("Brightness_uniformity", 61, SpecStatus.Pass, 65, 70, null, "TopLeft")) with
                {
                Attempts = new Dictionary<string, SpecAttemptInfo>
                    {
                    ["Center"] = new(2, 1, true),
                    ["RedColor"] = new(3, 0, true)
                    }
                }, 2, 13);

            var confirmation = _summary.BuildSaveConfirmation(false)!;

            Assert.Multiple(() =>
                {
                Assert.That(confirmation.Repeat.Select(Describe), Is.EqualTo(new[] { "Center 2× | Brightness (cd/m²) | 348 | typ 360 | Warning" }));
                Assert.That(confirmation.Remarks, Is.EqualTo(new[]
                    {
                    new SaveRemark("Red (x)", "0.701", "max 0.689", SpecStatus.Fail),
                    new SaveRemark("Contrast ratio", "4789", "typ 5500", SpecStatus.Warning)
                    }));
                });
            }

        [Test]
        public void BuildSaveConfirmation_ShowsTheXAndYOfAColorAsOneRemarkWhenBothMissTheSameKindOfBound()
            {
            _summary.Show(Evaluation(SpecVerdict.Fail, true,
                Check("White_x", 0.277, SpecStatus.Fail, 0.283, 0.29, 0.3, "WhiteColor"),
                Check("White_y", 0.28, SpecStatus.Fail, 0.299, 0.31, 0.32, "WhiteColor"),
                Check("Green_y", 0.64, SpecStatus.Fail, 0.667, 0.7, 0.72, "GreenColor"),
                Check("Blue_x", 0.2, SpecStatus.Fail, 0.1, 0.15, 0.17, "BlueColor"),
                Check("Blue_y", 0.02, SpecStatus.Fail, 0.05, 0.06, 0.07, "BlueColor")), 3, 13);

            var remarks = _summary.BuildSaveConfirmation(false)!.Remarks;

            Assert.That(remarks.Select(r => (r.Parameter, r.Value, r.Limit)), Is.EqualTo(new[]
                {
                ("White (x / y)", "0.277 / 0.28", "min 0.283 / 0.299"),
                ("Green (y)", "0.64", "min 0.667"),
                ("Blue (x)", "0.2", "max 0.17"),
                ("Blue (y)", "0.02", "min 0.05")
                }), "x above max and y below min are different remarks");
            }

        [Test]
        public void BuildSaveConfirmation_NothingToWarnAbout_ReturnsNullUnlessThePointsAreMissing()
            {
            _summary.Show(Evaluation(SpecVerdict.Pass, true, Check("Brightness", 400, SpecStatus.Pass, 320, 360, null, "Center")), 13, 13);

            Assert.Multiple(() =>
                {
                Assert.That(_summary.BuildSaveConfirmation(false), Is.Null);
                var incomplete = _summary.BuildSaveConfirmation(true)!;
                Assert.That(incomplete.Incomplete, Is.True);
                Assert.That(incomplete.Repeat, Is.Empty);
                Assert.That(incomplete.Remarks, Is.Empty);
                });
            }

        [Test]
        public void BuildSaveConfirmation_WithoutAttemptInformationDoesNotInventAttempts()
            {
            _summary.Show(Evaluation(SpecVerdict.Warn, true, Check("Brightness", 348, SpecStatus.Warning, 320, 360, null, "Center")), 1, 13);

            var confirmation = _summary.BuildSaveConfirmation(false)!;

            Assert.That(confirmation.Repeat, Is.Empty);
            Assert.That(confirmation.Remarks.Single(), Is.EqualTo(new SaveRemark("Brightness (cd/m²)", "348", "typ 360", SpecStatus.Warning)));
            }

        [Test]
        public void Show_LogLineOfASinglePointCheckNamesThePointAndTheAttempt()
            {
            _summary.Show(Evaluation(SpecVerdict.Fail, false, Check("Brightness", 251, SpecStatus.Fail, 290, 300, null, "Center")) with
                {
                Attempts = new Dictionary<string, SpecAttemptInfo> { ["Center"] = new(1, 0, true) }
                }, 1, 13);

            Assert.That(_log.Single(), Is.EqualTo("Center: Brightness (cd/m²) 251 < min 290 (attempt 1). Repeat the measurement"));
            }

        [Test]
        public void Show_LogsTheSameRemarkAgainWhenThePointGetsAnotherAttempt()
            {
            var first = Evaluation(SpecVerdict.Warn, false, Check("Brightness", 280, SpecStatus.Warning, 250, 300, null, "Center")) with
                {
                Attempts = new Dictionary<string, SpecAttemptInfo> { ["Center"] = new(1, 0, true) }
                };
            var second = Evaluation(SpecVerdict.Warn, false, Check("Brightness", 285, SpecStatus.Warning, 250, 300, null, "Center")) with
                {
                Attempts = new Dictionary<string, SpecAttemptInfo> { ["Center"] = new(2, 1, true) }
                };

            _summary.Show(first, 1, 13);
            _summary.Show(first, 1, 13);
            _summary.Show(second, 1, 13);

            Assert.That(_log, Is.EqualTo(new[]
                {
                "Center: Brightness (cd/m²) 280 < typ 300 (attempt 1)",
                "Center: Brightness (cd/m²) 285 < typ 300 (attempt 2)"
                }));
            }

        [Test]
        public void LowerIsBetterMetric_WarnsAboveTyp()
            {
            _summary.Show(Evaluation(SpecVerdict.Warn, true, Check("Delta_e", 3.5, SpecStatus.Warning, null, 3, 4, "Center")), 1, 13);

            Assert.That(_log.Single(), Is.EqualTo("ΔE 3.5 > typ 3"));
            }

        private static readonly (string Key, string[] Locations, double Value, double? Min, double? Typ, double? Max, SpecStatus Status)[] AllRemarks =
            [
            ("Brightness", ["Center"], 251, 290, 300, null, SpecStatus.Fail),
            ("Brightness", ["Center"], 295, 290, 300, null, SpecStatus.Warning),
            ("Brightness", ["WhiteColor"], 251, 290, 300, null, SpecStatus.Fail),
            ("Black_luminance", ["BlackColor"], 0.4, null, 0.2, 0.3, SpecStatus.Fail),
            ("Brightness_uniformity", ["TopLeft", "TopCenter", "TopRight", "MiddleLeft", "Center", "MiddleRight", "BottomLeft", "BottomCenter", "BottomRight"], 70, 80, 85, null, SpecStatus.Fail),
            ("Contrast", ["WhiteColor", "BlackColor"], 3000, 4125, 5500, null, SpecStatus.Fail),
            ("Temperature", ["Center"], 6000, 7300, 8000, 11300, SpecStatus.Fail),
            ("Delta_e", ["Center"], 3.5, null, 3, 4, SpecStatus.Warning),
            ("Delta_e", ["Center"], 4.5, null, 3, 4, SpecStatus.Fail),
            ("Red_x", ["RedColor"], 0.6, 0.612, 0.672, 0.732, SpecStatus.Fail),
            ("Green_y", ["GreenColor"], 0.3, 0.32, 0.33, 0.34, SpecStatus.Warning),
            ("Blue_x", ["BlueColor"], 0.1, 0.12, 0.15, 0.16, SpecStatus.Fail),
            ("White_x", ["WhiteColor"], 0.4, 0.28, 0.3, 0.32, SpecStatus.Fail),
            ("Center_y", ["Center"], 0.4, 0.28, 0.3, 0.32, SpecStatus.Fail),
            ("Cg_rgb_area", ["RedColor", "GreenColor", "BlueColor"], 90, 95, 99, null, SpecStatus.Fail),
            ("Cg_ntsc_uv", ["RedColor", "GreenColor", "BlueColor"], 70, 72, 75, null, SpecStatus.Warning)
            ];

        /// <summary>The log line of every remark, with no attempt info and with one and three attempts, in both languages.</summary>
        private IEnumerable<(string Culture, string Key, int Attempts, string Line)> RenderAllLogLines()
            {
            foreach (var culture in new[] { "", "zh-Hans" })
                {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                foreach (var remark in AllRemarks)
                    {
                    foreach (int attempts in new[] { 0, 1, 3 })
                        {
                        var lines = new List<string>();
                        var summary = new SpecSummaryViewModel(_statuses, (message, _) => lines.Add(message));
                        summary.Show(Evaluation(remark.Status == SpecStatus.Fail ? SpecVerdict.Fail : SpecVerdict.Warn, true,
                            Check(remark.Key, remark.Value, remark.Status, remark.Min, remark.Typ, remark.Max, remark.Locations)) with
                            {
                            Attempts = attempts == 0 ? new Dictionary<string, SpecAttemptInfo>() : new Dictionary<string, SpecAttemptInfo> { [remark.Locations[0]] = new(attempts, 0, true) }
                            }, 1, 13);
                        yield return (culture, remark.Key, attempts, lines.Single());
                        }
                    }
                }
            }

        [Test]
        public void LogLines_OfEveryRemarkAreFlatAndWithoutRepeats()
            {
            var bad = new List<string>();
            foreach (var (culture, key, attempts, line) in RenderAllLogLines())
                {
                var problems = new List<string>();
                if (line.StartsWith("Spec", StringComparison.Ordinal) || line.StartsWith("规格", StringComparison.Ordinal)) problems.Add("a category prefix");
                if (line.Count(c => c == ':') > 1) problems.Add("nested colons");
                if (System.Text.RegularExpressions.Regex.IsMatch(line, @"^(\S+): ")) problems.Add("the point is repeated by the metric");
                if (!line.Contains('<') && !line.Contains('>')) problems.Add("no comparison with the specification");
                if (line.Length > 90) problems.Add($"too long ({line.Length})");
                if (problems.Count > 0) bad.Add($"[{(culture == "" ? "en" : "zh")}] {key}/{attempts}: {line}  <- {string.Join(", ", problems)}");
                }

            Assert.That(bad, Is.Empty);
            }

        [TestCase("Brightness", 1, "Center: Brightness (cd/m²) 251 < min 290 (attempt 1). Repeat the measurement")]
        [TestCase("Red_x", 3, "Red (x) 0.6 < min 0.612 (attempt 3). Repeat the measurement")]
        [TestCase("Center_y", 1, "Center (y) 0.4 > max 0.32 (attempt 1). Repeat the measurement")]
        [TestCase("Cg_rgb_area", 0, "sRGB gamut area (CIE 1931) 90 < min 95. Repeat the measurement")]
        [TestCase("Brightness_uniformity", 0, "Brightness uniformity (%) 70 < min 80. Repeat the measurement")]
        public void LogLine_ReadsInOneBreath(string key, int attempts, string expected)
            {
            var line = RenderAllLogLines().First(l => l.Culture == "" && l.Key == key && l.Attempts == attempts).Line;

            Assert.That(line, Is.EqualTo(expected));
            }
        }
    }
