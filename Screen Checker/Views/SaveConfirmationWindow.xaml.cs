using System.Windows;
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
                PointHeader.Text = SaveColPoint;
                ParameterHeader.Text = SaveColParameter;
                ValueHeader.Text = SaveColValue;
                LimitHeader.Text = SaveColLimit;
                RepeatList.ItemsSource = confirmation.Repeat;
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
