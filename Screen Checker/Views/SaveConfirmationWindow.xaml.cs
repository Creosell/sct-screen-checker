using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using ScreenChecker.Models;
using static ScreenChecker.Resources.Resources;

namespace ScreenChecker.Views
    {
    /// <summary>
    /// Modal confirmation of saving a device that has remarks against the specification: the remarks that a repeat may fix come first,
    /// then those that stay, then the question with the Yes/No buttons. Like <see cref="MessageDialogWindow"/> it runs on the WPF
    /// dispatcher, so animations of the owner window keep playing while it is open.
    /// </summary>
    public partial class SaveConfirmationWindow : Window
        {
        /// <summary>The tallest the dialog gets, so it fits a full HD screen: more remarks scroll.</summary>
        private const double MaxDialogHeight = 900;

        /// <summary>
        /// Gets whether the operator chose to save; closing the dialog by the window button equals No.
        /// </summary>
        public bool Confirmed { get; private set; }

        /// <summary>
        /// Initializes the dialog.
        /// </summary>
        /// <param name="confirmation">What to confirm.</param>
        /// <param name="caption">Window title.</param>
        public SaveConfirmationWindow(SaveConfirmation confirmation, string caption)
            {
            InitializeComponent();
            Title = caption;
            UiMetrics.ScaleDialog(this, MaxWidth, Math.Min(UiMetrics.WorkArea.Height - 40, MaxDialogHeight));

            if (confirmation.Incomplete)
                {
                IncompleteNote.Text = SaveNotFullNote;
                IncompleteNote.Visibility = Visibility.Visible;
                }

            if (confirmation.Repeat.Count > 0)
                {
                RepeatHeader.Text = $"\u26A0 {SaveRepeatHeader}";
                RepeatHint.Text = SaveRepeatHint;
                BuildRepeatTable(confirmation.Repeat);
                RepeatSection.Visibility = Visibility.Visible;
                }

            if (confirmation.Remarks.Count > 0)
                {
                RemarksNote.Text = confirmation.Repeat.Count > 0 ? SaveRemarksRest : SaveRemarksOnly;
                RemarkList.ItemsSource = confirmation.Remarks;
                RemarksSection.Visibility = Visibility.Visible;
                }

            QuestionText.Text = SaveSpecQuestion;
            PrimaryButton.Content = Caption("DialogYes", "Yes");
            SecondaryButton.Content = Caption("DialogNo", "No");
            }

        /// <summary>
        /// Fills the grid of the repeats: a header row, then a row per remark with the bar of its status on the left. A point has a line of its own,
        /// so the rows differ in height only by the number of points; the value and the bound take what they need.
        /// </summary>
        /// <param name="repeats">Remarks of points that were measured fewer than three times.</param>
        private void BuildRepeatTable(IReadOnlyList<SaveRepeat> repeats)
            {
            string[] headers = [SaveColPoint, SaveColParameter, SaveColValue, SaveColLimit];
            RepeatGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int column = 0; column < headers.Length; column++)
                {
                var header = Cell(headers[column], 0, column);
                header.FontSize = (double)FindResource("FontSizeCaption");
                header.Foreground = Brush("AppTextMuted");
                header.Margin = new Thickness(header.Margin.Left, 0, header.Margin.Right, 4);
                RepeatGrid.Children.Add(header);
                }
            var line = new Border { BorderBrush = Brush("AppPanelBorder"), BorderThickness = new Thickness(0, 0, 0, 1) };
            Grid.SetColumnSpan(line, headers.Length);
            RepeatGrid.Children.Add(line);

            for (int index = 0; index < repeats.Count; index++)
                {
                var repeat = repeats[index];
                int row = index + 1;
                RepeatGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var bar = new Border
                    {
                    BorderBrush = Brush(repeat.Status == SpecStatus.Warning ? "StatusWarnDot" : "StatusErrDot"),
                    BorderThickness = new Thickness(3, 0, 0, 0),
                    Margin = new Thickness(0, 1, 0, 1)
                    };
                Grid.SetRow(bar, row);
                Grid.SetColumnSpan(bar, headers.Length);
                RepeatGrid.Children.Add(bar);

                var points = new StackPanel { Margin = new Thickness(11, 4, 14, 4) };
                foreach (var point in repeat.Points)
                    {
                    var label = new TextBlock();
                    label.Inlines.Add(new Run($"{point.Attempts}\u00D7") { Foreground = Brush("StatusWarnText") });
                    label.Inlines.Add(new Run($" {point.Name}"));
                    points.Children.Add(label);
                    }
                Grid.SetRow(points, row);
                RepeatGrid.Children.Add(points);

                RepeatGrid.Children.Add(Cell(repeat.Parameter, row, 1));
                RepeatGrid.Children.Add(Cell(repeat.Value, row, 2));
                RepeatGrid.Children.Add(Cell(repeat.Limit, row, 3));
                }
            }

        /// <summary>
        /// Creates a text cell of the repeats grid; every cell is aligned to the left edge of its column, like its header, and wraps.
        /// </summary>
        private static TextBlock Cell(string text, int row, int column)
            {
            var cell = new TextBlock
                {
                Text = text,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(column == 0 ? 11 : 0, 4, column < 3 ? 14 : 0, 4)
                };
            Grid.SetRow(cell, row);
            Grid.SetColumn(cell, column);
            return cell;
            }

        private Brush Brush(string key) => (Brush)FindResource(key);

        private static string Caption(string resourceKey, string fallback) =>
            Application.Current?.TryFindResource(resourceKey) is string text ? text.Trim() : fallback;

        private void PrimaryButton_Click(object sender, RoutedEventArgs e) => Close(true);

        private void SecondaryButton_Click(object sender, RoutedEventArgs e) => Close(false);

        private void Close(bool confirmed)
            {
            Confirmed = confirmed;
            DialogResult = true;
            }
        }
    }
