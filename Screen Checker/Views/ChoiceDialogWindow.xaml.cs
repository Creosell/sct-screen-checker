using System.Windows;
using System.Windows.Controls;

namespace ScreenChecker.Views
    {
    /// <summary>
    /// Modal dialog offering two mutually exclusive options; closing it without a choice yields no result.
    /// </summary>
    public partial class ChoiceDialogWindow : Window
        {
        /// <summary>
        /// Gets the zero-based index of the chosen option, or null when the dialog was closed without a choice.
        /// </summary>
        public int? SelectedOption { get; private set; }

        /// <summary>
        /// Initializes the dialog.
        /// </summary>
        /// <param name="message">Message shown above the buttons.</param>
        /// <param name="caption">Window title.</param>
        /// <param name="firstOption">Caption of the first button.</param>
        /// <param name="secondOption">Caption of the second button.</param>
        public ChoiceDialogWindow(string message, string caption, string firstOption, string secondOption)
            {
            InitializeComponent();
            Title = caption;
            UiMetrics.ScaleDialog(this, MaxWidth, MaxHeight);
            MessageText.Text = message;
            FirstButton.Content = WrappedCaption(firstOption);
            SecondButton.Content = WrappedCaption(secondOption);
            }

        /// <summary>
        /// Builds the content of a button so that a long caption wraps onto further lines instead of running out of the button.
        /// </summary>
        /// <param name="caption">Caption of the button.</param>
        /// <returns>A wrapping, centered text block.</returns>
        private static TextBlock WrappedCaption(string caption) =>
            new() { Text = caption, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center };

        private void FirstButton_Click(object sender, RoutedEventArgs e) => Choose(0);

        private void SecondButton_Click(object sender, RoutedEventArgs e) => Choose(1);

        private void Choose(int option)
            {
            SelectedOption = option;
            DialogResult = true;
            }
        }
    }
