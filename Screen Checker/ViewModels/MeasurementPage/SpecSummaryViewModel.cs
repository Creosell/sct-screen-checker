using MvvmHelpers;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.RegularExpressions;
using ScreenChecker.Interfaces;
using ScreenChecker.Models;

namespace ScreenChecker.ViewModels.MeasurementPage
    {
    /// <summary>
    /// Presents a <see cref="SpecEvaluation"/>: the device info table, the verdict, the status badges of the
    /// measurement buttons and the log lines about new deviations.
    /// </summary>
    public partial class SpecSummaryViewModel : BaseViewModel
        {
        private const string Dash = "—";

        /// <summary>A check of more points than this (the uniformity over nine) would mark half of the buttons and says nothing about any of them.</summary>
        private const int MaxBadgePoints = 3;

        /// <summary>The metrics where a lower value is better: their bounds are read the other way round.</summary>
        private static bool IsLowerBetter(string key) => key is "Delta_e" or "Black_luminance";

        private static readonly Dictionary<string, string> GamutSpaces = new()
            {
            ["rgb"] = "sRGB",
            ["ntsc"] = "NTSC",
            ["dcip3"] = "DCI-P3",
            ["rec2020"] = "Rec.2020"
            };

        private readonly IMeasurementStatusService _statusService;
        private readonly Action<string, LogSeverity> _log;
        private readonly Dictionary<string, (SpecStatus Status, int Attempts)> _loggedStatuses = [];

        private SpecEvaluation? _evaluation;
        private int _measuredPoints;
        private int _totalPoints;
        private string _verdictText = string.Empty;
        private string _progressText = string.Empty;
        private string _hintText = string.Empty;
        private SpecVerdict? _verdict;

        /// <summary>
        /// Initializes a new instance of SpecSummaryViewModel.
        /// </summary>
        /// <param name="statusService">Service owning the statuses of the measurement buttons that receive the badges.</param>
        /// <param name="log">Writes a line with its severity to the application log.</param>
        public SpecSummaryViewModel(IMeasurementStatusService statusService, Action<string, LogSeverity> log)
            {
            _statusService = statusService;
            _log = log;
            }

        /// <summary>
        /// Gets the rows of the device info table (every checked metric except the coordinates, which are shown on the buttons).
        /// </summary>
        public ObservableCollection<SpecRowViewModel> Rows { get; } = [];

        /// <summary>
        /// Gets the verdict of the device; null when there is nothing to show.
        /// </summary>
        public SpecVerdict? Verdict
            {
            get => _verdict;
            private set => SetProperty(ref _verdict, value);
            }

        /// <summary>
        /// Gets the verdict chip text, empty when there is no evaluation.
        /// </summary>
        public string VerdictText
            {
            get => _verdictText;
            private set => SetProperty(ref _verdictText, value);
            }

        /// <summary>
        /// Gets the "N of M points" text.
        /// </summary>
        public string ProgressText
            {
            get => _progressText;
            private set => SetProperty(ref _progressText, value);
            }

        /// <summary>
        /// Gets the message shown instead of the table (no configuration selected, the check is unavailable); empty otherwise.
        /// </summary>
        public string HintText
            {
            get => _hintText;
            private set => SetProperty(ref _hintText, value);
            }

        /// <summary>
        /// Gets the evaluation that is currently shown.
        /// </summary>
        public SpecEvaluation? Evaluation => _evaluation;

        /// <summary>
        /// Shows an evaluation: updates the table, the verdict, the badges and logs the new deviations.
        /// </summary>
        /// <param name="evaluation">Result of the specification check.</param>
        /// <param name="measuredPoints">Number of points measured so far.</param>
        /// <param name="totalPoints">Number of points the device needs.</param>
        public void Show(SpecEvaluation evaluation, int measuredPoints, int totalPoints)
            {
            _evaluation = evaluation;
            _measuredPoints = measuredPoints;
            _totalPoints = totalPoints;
            Render();
            LogNewDeviations(evaluation);
            }

        /// <summary>
        /// Shows a message instead of the table (no configuration selected, the check is unavailable).
        /// </summary>
        /// <param name="message">Localized message.</param>
        public void ShowMessage(string message)
            {
            Clear();
            HintText = message;
            }

        /// <summary>
        /// Clears the table, the verdict, the badges and the log memory.
        /// </summary>
        public void Reset()
            {
            Clear();
            HintText = string.Empty;
            }

        /// <summary>
        /// Rebuilds the texts of the current evaluation (after the language changed).
        /// </summary>
        public void Refresh()
            {
            if (_evaluation != null) Render();
            }

        /// <summary>
        /// Builds the confirmation of saving a device that has remarks against the specification or is not fully measured.
        /// A remark of a point measured fewer than three times goes to the list of repeats, the others (failures first, then
        /// the values below typ) to the list of remarks that a repeat will not change; the x and y of one color are shown as one remark.
        /// </summary>
        /// <param name="incomplete">Whether some points are not measured.</param>
        /// <returns>What to confirm; null when there is nothing to warn about.</returns>
        public SaveConfirmation? BuildSaveConfirmation(bool incomplete)
            {
            var checks = _evaluation?.Checks
                .Where(check => check.Status is SpecStatus.Fail or SpecStatus.Warning)
                .OrderByDescending(check => check.Status)
                .ToList() ?? [];
            if (checks.Count == 0 && !incomplete) return null;

            var repeat = new List<SaveRepeat>();
            var settled = new List<SpecCheck>();
            foreach (var check in checks)
                {
                var few = PointsWithFewAttempts(_evaluation!, check);
                if (few.Count == 0)
                    {
                    settled.Add(check);
                    continue;
                    }

                repeat.Add(new SaveRepeat(
                    string.Join(", ", few.Select(point => $"{LocationName(point.Location)} {point.Attempts}×")),
                    NameOf(check.Key),
                    FormatNumber(check.Value),
                    LimitText(check),
                    check.Status));
                }

            return new SaveConfirmation(incomplete, repeat, ToRemarks(settled));
            }

        /// <summary>
        /// Lists the points of a check that were measured fewer than three times; a point that already has three attempts
        /// is never asked to be measured again.
        /// </summary>
        private static List<(string Location, int Attempts)> PointsWithFewAttempts(SpecEvaluation evaluation, SpecCheck check) =>
            check.Locations
                .Where(location => evaluation.Attempts.TryGetValue(location, out var info) && info.Count is > 0 and < MeasurementResultRow.EnoughAttempts)
                .Select(location => (location, evaluation.Attempts[location].Count))
                .ToList();

        /// <summary>
        /// Turns checks into remarks; the x and y checks of one color that miss the same kind of bound become one remark,
        /// e.g. "White (x / y)  0.277 / 0.28  min 0.283 / 0.299".
        /// </summary>
        private List<SaveRemark> ToRemarks(IReadOnlyList<SpecCheck> checks)
            {
            var remarks = new List<SaveRemark>();
            var merged = new HashSet<SpecCheck>();
            foreach (var check in checks)
                {
                if (merged.Contains(check)) continue;

                var partner = check.Key.EndsWith("_x", StringComparison.Ordinal)
                    ? checks.FirstOrDefault(other => other.Key == check.Key[..^1] + "y" && other.Status == check.Status && ViolatedBound(other)?.Label == ViolatedBound(check)?.Label)
                    : null;
                string pairName = partner == null ? string.Empty : AxisSuffix().Replace(NameOf(check.Key), "(x / y)");
                if (partner == null || pairName == NameOf(check.Key))
                    {
                    remarks.Add(new SaveRemark(NameOf(check.Key), FormatNumber(check.Value), LimitText(check), check.Status));
                    continue;
                    }

                merged.Add(partner);
                var bounds = (X: ViolatedBound(check), Y: ViolatedBound(partner));
                remarks.Add(new SaveRemark(
                    pairName,
                    $"{FormatNumber(check.Value)} / {FormatNumber(partner.Value)}",
                    bounds.X is { } x && bounds.Y is { } y ? $"{Text($"SpecBound_{x.Label}")} {FormatNumber(x.Bound)} / {FormatNumber(y.Bound)}" : Dash,
                    check.Status));
                }
            return remarks;
            }

        /// <summary>
        /// Gives the bound a failed or warned check misses, with its label ("min", "typ", "max").
        /// </summary>
        private static (string Label, double Bound)? ViolatedBound(SpecCheck check)
            {
            if (check.Status == SpecStatus.Fail)
                {
                if (IsLowerBetter(check.Key))
                    {
                    if (WorstBoundBelow(check) is { } worst) return worst;
                    }
                else
                    {
                    if (check.Min is double min && check.Value < min) return ("min", min);
                    if (check.Max is double max && check.Value > max) return ("max", max);
                    }
                }
            return check.Typ is double typ ? ("typ", typ) : null;
            }

        /// <summary>
        /// Writes the bound a check misses with its label, e.g. "min 425"; a dash when it has none.
        /// </summary>
        private static string LimitText(SpecCheck check) =>
            ViolatedBound(check) is { } bound ? $"{Text($"SpecBound_{bound.Label}")} {FormatNumber(bound.Bound)}" : Dash;

        private void Clear()
            {
            _evaluation = null;
            _loggedStatuses.Clear();
            Rows.Clear();
            Verdict = null;
            VerdictText = string.Empty;
            ProgressText = string.Empty;
            ClearBadges();
            }

        private void Render()
            {
            var evaluation = _evaluation!;

            Rows.Clear();
            foreach (var check in evaluation.Checks.Where(check => !IsCoordinate(check.Key)))
                {
                Rows.Add(new SpecRowViewModel(NameOf(check.Key), FormatNumber(check.Value), FormatBounds(check), check.Status, RowToolTip(check)));
                }

            Verdict = evaluation.Verdict;
            VerdictText = VerdictName(evaluation);
            ProgressText = string.Format(Text("SpecPointsProgress"), _measuredPoints, _totalPoints);
            HintText = string.Empty;
            ApplyBadges(evaluation);
            }

        private string VerdictName(SpecEvaluation evaluation) => evaluation.Verdict switch
            {
            SpecVerdict.Fail => Text("SpecVerdictFail"),
            SpecVerdict.Warn => Text("SpecVerdictWarn"),
            _ => evaluation.Complete ? Text("SpecVerdictPass") : Text("SpecNoIssuesYet")
            };

        private string? RowToolTip(SpecCheck check) => check.Status switch
            {
            SpecStatus.Pending => string.Format(Text("SpecWaitingFor"), string.Join(", ", check.Missing.Select(LocationName))),
            SpecStatus.Warning or SpecStatus.Fail => Describe(check),
            _ => null
            };

        private void ClearBadges()
            {
            foreach (var status in _statusService.AllMeasurementButtonStatuses)
                {
                status.SpecRemark = SpecStatus.Pass;
                status.SpecTooltip = string.Empty;
                }
            }

        private void ApplyBadges(SpecEvaluation evaluation)
            {
            ClearBadges();

            var remarks = evaluation.Checks
                .Where(check => check.Status is SpecStatus.Warning or SpecStatus.Fail && check.Locations.Count is > 0 and <= MaxBadgePoints)
                .SelectMany(check => check.Locations.Select(location => (Location: location, Check: check)))
                .GroupBy(item => item.Location);
            foreach (var group in remarks)
                {
                var status = _statusService.AllMeasurementButtonStatuses.FirstOrDefault(s => s.Location == group.Key);
                if (status == null) continue;

                var ordered = group.Select(item => item.Check).OrderByDescending(check => check.Status).ThenBy(check => check.Key).ToList();
                status.SpecRemark = ordered[0].Status;
                status.SpecTooltip = string.Join(Environment.NewLine, ordered.Select(BadgeLine));
                }
            }

        /// <summary>
        /// A line of a badge tooltip: what is wrong; a check of several points adds the points it comes from, e.g. "Contrast ratio 3000 &lt; min 4125 (White + Black)".
        /// </summary>
        private string BadgeLine(SpecCheck check) =>
            check.Locations.Count > 1 ? $"{Describe(check)} ({string.Join(" + ", check.Locations.Select(LocationName))})" : Describe(check);

        private void LogNewDeviations(SpecEvaluation evaluation)
            {
            foreach (var check in evaluation.Checks)
                {
                bool isRemark = check.Status is SpecStatus.Warning or SpecStatus.Fail;
                var current = (check.Status, Attempts: AttemptsOf(evaluation, check));
                bool isNew = !_loggedStatuses.TryGetValue(check.Key, out var previous) || previous != current;
                if (isRemark && isNew)
                    {
                    _log(LogLine(check, current.Attempts), check.Status == SpecStatus.Fail ? LogSeverity.Error : LogSeverity.Warning);
                    }
                _loggedStatuses[check.Key] = current;
                }
            }

        /// <summary>
        /// Builds the log line of a remark: the point (when the name of the metric does not already carry it), what is wrong,
        /// the attempt and, outside min/max, the advice to repeat, e.g. "Center: Brightness (cd/m²) 251 &lt; min 290 (attempt 1). Repeat the measurement".
        /// </summary>
        private string LogLine(SpecCheck check, int attempts)
            {
            string line = Describe(check);
            if (attempts > 0)
                {
                string point = LocationName(check.Locations[0]);
                string name = NameOf(check.Key);
                line = name.StartsWith(point, StringComparison.Ordinal) ? line : $"{point}: {line}";
                line = $"{line} ({string.Format(Text("SpecAttemptSuffix"), attempts)})";
                }
            return check.Status == SpecStatus.Fail ? $"{line}. {Text("SpecRepeatRecommended")}" : line;
            }

        /// <summary>
        /// Returns the number of attempts of the point a single-point check comes from; 0 for other checks or when unknown.
        /// </summary>
        private static int AttemptsOf(SpecEvaluation evaluation, SpecCheck check) =>
            check.Locations.Count == 1 && evaluation.Attempts.TryGetValue(check.Locations[0], out var info) ? info.Count : 0;

        private string Describe(SpecCheck check)
            {
            var name = NameOf(check.Key);
            var value = FormatNumber(check.Value);
            if (ViolatedBound(check) is not { } bound) return $"{name} {value}";

            string sign = IsLowerBetter(check.Key) || bound.Label == "max" ? ">" : "<";
            return $"{name} {value} {sign} {Text($"SpecBound_{bound.Label}")} {FormatNumber(bound.Bound)}";
            }

        /// <summary>
        /// For a metric where lower is better, finds the bound the value is above that fails it: the largest such bound
        /// (a spec lists them as min 4, typ 3, max 2 for the color difference, so "min" is the worst allowed one).
        /// </summary>
        private static (string Label, double Bound)? WorstBoundBelow(SpecCheck check)
            {
            var exceeded = new[] { ("min", check.Min), ("max", check.Max) }
                .Where(bound => bound.Item2 is double limit && check.Value > limit)
                .OrderByDescending(bound => bound.Item2)
                .ToList();
            return exceeded.Count == 0 ? null : (exceeded[0].Item1, exceeded[0].Item2!.Value);
            }

        private static string FormatBounds(SpecCheck check)
            {
            var parts = new List<string>();
            if (check.Min is double min) parts.Add($"{Text("SpecBound_min")} {FormatNumber(min)}");
            if (check.Typ is double typ) parts.Add($"{Text("SpecBound_typ")} {FormatNumber(typ)}");
            if (check.Max is double max) parts.Add($"{Text("SpecBound_max")} {FormatNumber(max)}");
            return string.Join(" · ", parts);
            }

        private static string FormatNumber(double? value) => value?.ToString("0.###", CultureInfo.InvariantCulture) ?? Dash;

        private static bool IsCoordinate(string key) => CoordinateKey().IsMatch(key);

        [GeneratedRegex("^(Red|Green|Blue|White|Center)_[xy]$")]
        private static partial Regex CoordinateKey();

        [GeneratedRegex(@"\(x\)\s*$")]
        private static partial Regex AxisSuffix();

        [GeneratedRegex("^Cg_(?<space>[a-z0-9]+?)(?<uv>_uv)?(?<area>_area)?$")]
        private static partial Regex GamutKey();

        private static string NameOf(string key)
            {
            var gamut = GamutKey().Match(key);
            if (gamut.Success && GamutSpaces.TryGetValue(gamut.Groups["space"].Value, out var space))
                {
                var diagram = gamut.Groups["uv"].Success ? "CIE 1976" : "CIE 1931";
                return string.Format(Text(gamut.Groups["area"].Success ? "SpecGamutArea" : "SpecGamutCoverage"), space, diagram);
                }

            var name = Resources.Resources.ResourceManager.GetString($"SpecMetric_{key}");
            return string.IsNullOrEmpty(name) ? key : name;
            }

        private static string LocationName(string location)
            {
            var name = Resources.Resources.ResourceManager.GetString($"SpecLocation_{location}");
            return string.IsNullOrEmpty(name) ? location : name;
            }

        private static string Text(string key) => Resources.Resources.ResourceManager.GetString(key) ?? key;
        }
    }
