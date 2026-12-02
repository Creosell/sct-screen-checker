using System.Windows;
using System.Windows.Controls;

namespace ScreenChecker.Views
    {
    /// <summary>
    /// Modal message dialog with OK or Yes/No buttons. Unlike the native message box it runs on the WPF dispatcher,
    /// so animations of the owner window (the button feedback) keep playing while it is open.
    /// </summary>
    public partial class MessageDialogWindow : Window
        {
        /// <summary>The tallest the dialog gets, so it fits a full HD screen: a longer message scrolls.</summary>
        private const double MaxDialogHeight = 900;

        private readonly MessageBoxResult _primaryResult;
        private readonly MessageBoxResult _secondaryResult;

        /// <summary>
        /// Gets the button the operator chose; closing the dialog by the window button equals the cancel button.
        /// </summary>
        public MessageBoxResult Result { get; private set; }

        /// <summary>
        /// Initializes the dialog.
        /// </summary>
        /// <param name="message">Message text.</param>
        /// <param name="caption">Window title.</param>
        /// <param name="buttons">OK or YesNo; other sets are shown as OK.</param>
        /// <param name="icon">The kind of the message: Error and Warning color the bar on the left, any other kind keeps it neutral.</param>
        public MessageDialogWindow(string message, string caption, MessageBoxButton buttons, MessageBoxImage icon = MessageBoxImage.None)
            {
            InitializeComponent();
            Title = caption;
            UiMetrics.ScaleDialog(this, MaxWidth, Math.Min(UiMetrics.WorkArea.Height - 40, MaxDialogHeight));
            AccentBar.SetResourceReference(Border.BorderBrushProperty, DialogText.AccentKey(icon));
            DialogText.Show(TitleText, MessageText, message);

            if (buttons == MessageBoxButton.YesNo)
                {
                _primaryResult = MessageBoxResult.Yes;
                _secondaryResult = MessageBoxResult.No;
                PrimaryButton.Content = Caption("DialogYes", "Yes");
                SecondaryButton.Content = Caption("DialogNo", "No");
                }
            else
                {
                _primaryResult = _secondaryResult = MessageBoxResult.OK;
                PrimaryButton.Content = Caption("DialogOk", "OK");
                SecondaryButton.Visibility = Visibility.Collapsed;
                }

            Result = _secondaryResult;
            }

        private static string Caption(string resourceKey, string fallback) =>
            Application.Current?.TryFindResource(resourceKey) is string text ? text.Trim() : fallback;

        private void PrimaryButton_Click(object sender, RoutedEventArgs e) => Close(_primaryResult);

        private void SecondaryButton_Click(object sender, RoutedEventArgs e) => Close(_secondaryResult);

        private void Close(MessageBoxResult result)
            {
            Result = result;
            DialogResult = true;
            }
        }
    }
