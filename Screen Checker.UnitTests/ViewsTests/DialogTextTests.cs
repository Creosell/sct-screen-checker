using System.Windows;
using ScreenChecker.Views;

namespace ScreenChecker.UnitTests.ViewsTests
    {
    /// <summary>
    /// How a dialog writes a text: the first short line is the title, the rest explains it, and the bar on the left has the color of the kind.
    /// </summary>
    [TestFixture]
    public class DialogTextTests
        {
        [Test]
        public void Split_OneShortLine_IsTheTitleWithoutDetails()
            {
            Assert.That(DialogText.Split("Serial number is empty"), Is.EqualTo(("Serial number is empty", "")));
            }

        [TestCase("Serial number is empty\nEnter it before measuring.")]
        [TestCase("Serial number is empty\r\nEnter it before measuring.\r\n")]
        public void Split_SeveralLines_FirstIsTheTitleAndTheRestIsTheDetails(string message)
            {
            Assert.That(DialogText.Split(message), Is.EqualTo(("Serial number is empty", "Enter it before measuring.")));
            }

        [Test]
        public void Split_FirstLineLongerThanTheLimit_HasNoTitle()
            {
            string longLine = new('x', DialogText.MaxTitleLength + 1);

            Assert.That(DialogText.Split(longLine + "\nmore"), Is.EqualTo(((string?)null, longLine + "\nmore")));
            }

        [Test]
        public void Split_FirstLineAtTheLimit_IsTheTitle()
            {
            string line = new('x', DialogText.MaxTitleLength);

            Assert.That(DialogText.Split(line).Title, Is.EqualTo(line));
            }

        [Test]
        public void Split_EmptyMessage_HasNoTitle()
            {
            Assert.That(DialogText.Split("  "), Is.EqualTo(((string?)null, "")));
            }

        [TestCase(MessageBoxImage.Error, "StatusErrDot")]
        [TestCase(MessageBoxImage.Warning, "StatusWarnDot")]
        [TestCase(MessageBoxImage.Question, "AppPanelBorder")]
        [TestCase(MessageBoxImage.None, "AppPanelBorder")]
        public void AccentKey_ColorsTheBarByTheKind(MessageBoxImage icon, string expected)
            {
            Assert.That(DialogText.AccentKey(icon), Is.EqualTo(expected));
            }
        }
    }
