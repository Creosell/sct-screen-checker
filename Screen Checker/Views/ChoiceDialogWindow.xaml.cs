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
        /// <param name="message">Message shown above the buttons: its first short line is the title, the rest explains it.</param>
        /// <param name="caption">Window title.</param>
        /// <param name="firstOption">Caption of the first button: the first line is the choice, the rest says what it does.</param>
        /// <param name="secondOption">Caption of the second button, written like the first.</param>
        public ChoiceDialogWindow(string message, string caption, string firstOption, string secondOption)
            {
            InitializeComponent();
            Title = caption;
            UiMetrics.ScaleDialog(this, MaxWidth, MaxHeight);
            DialogText.Show(TitleText, MessageText, message);
            FirstButton.Content = OptionContent(firstOption);
            SecondButton.Content = OptionContent(secondOption);
            }

        /// <summary>
        /// Builds the content of a button: the choice in bold and, under it, what it does in a quieter line; a long text wraps onto
        /// further lines instead of running out of the button.
        /// </summary>
        /// <param name="option">Caption of the button.</param>
        /// <returns>A panel of one or two wrapping text blocks aligned to the left.</returns>
        private static StackPanel OptionContent(string option)
            {
            var (title, details) = DialogText.Split(option);
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = title ?? details, FontWeight = title == null ? FontWeights.Normal : FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
            if (title != null && details.Length > 0)
                {
                var note = new TextBlock { Text = details, Opacity = 0.8, TextWrapping = TextWrapping.Wrap };
                DialogText.Quiet(note);
                note.ClearValue(TextBlock.ForegroundProperty);
                panel.Children.Add(note);
                }

            return panel;
            }

        private void FirstButton_Click(object sender, RoutedEventArgs e) => Choose(0);

        private void SecondButton_Click(object sender, RoutedEventArgs e) => Choose(1);

        private void Choose(int option)
            {
            SelectedOption = option;
            DialogResult = true;
            }
        }
    }
