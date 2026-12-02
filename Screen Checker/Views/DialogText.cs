using System.Windows;
using System.Windows.Controls;

namespace ScreenChecker.Views
    {
    /// <summary>
    /// How the dialogs write a text: the first short line is the title, the rest explains it in a quieter color, and the bar on the
    /// left of the text has the color of the kind of the message.
    /// </summary>
    internal static class DialogText
        {
        /// <summary>The longest first line that is shown as the title; a longer one (a system message) stays plain text.</summary>
        internal const int MaxTitleLength = 80;

        /// <summary>
        /// Resource key of the brush of the bar: red for an error, yellow for a warning, the border color otherwise.
        /// </summary>
        /// <param name="icon">The kind of the message.</param>
        internal static string AccentKey(MessageBoxImage icon) => icon switch
            {
            MessageBoxImage.Error => "StatusErrDot",
            MessageBoxImage.Warning => "StatusWarnDot",
            _ => "AppPanelBorder"
            };

        /// <summary>
        /// Splits a text into the title (its first line, when it is short) and the details (the rest); a text without a short
        /// first line has no title and is all details.
        /// </summary>
        /// <param name="text">The text of the message.</param>
        internal static (string? Title, string Details) Split(string text)
            {
            var lines = text.Replace("\r\n", "\n").Trim().Split('\n', 2);
            string first = lines[0].Trim();
            return first.Length is > 0 and <= MaxTitleLength
                ? (first, lines.Length > 1 ? lines[1].Trim() : "")
                : (null, text.Trim());
            }

        /// <summary>
        /// Fills a pair of text blocks: the title in bold with the details under it in a quieter color; without a title the details are plain text.
        /// </summary>
        /// <param name="title">Block of the title; collapsed when the text has none.</param>
        /// <param name="details">Block of the details; collapsed when there are none.</param>
        /// <param name="text">The text of the message.</param>
        internal static void Show(TextBlock title, TextBlock details, string text)
            {
            var (head, rest) = Split(text);
            if (head == null)
                {
                details.Text = rest;
                return;
                }

            title.Text = head;
            title.Visibility = Visibility.Visible;
            if (rest.Length == 0)
                {
                details.Visibility = Visibility.Collapsed;
                return;
                }

            details.Text = rest;
            Quiet(details);
            details.Margin = new Thickness(0, 4, 0, 0);
            }

        /// <summary>
        /// Gives a text block the look of an explanation: the caption size and the secondary color.
        /// </summary>
        /// <param name="block">The text block.</param>
        internal static void Quiet(TextBlock block)
            {
            block.SetResourceReference(TextBlock.FontSizeProperty, "FontSizeCaption");
            block.SetResourceReference(TextBlock.ForegroundProperty, "AppTextSecondary");
            }
        }
    }
