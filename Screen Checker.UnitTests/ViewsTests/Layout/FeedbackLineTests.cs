using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ScreenChecker.Views;
using ScreenChecker.Views.Behaviors;

namespace ScreenChecker.UnitTests.ViewsTests.Layout
    {
    /// <summary>
    /// The feedback line of the serial number and of the configuration lies over the underline of its field: it has to span exactly
    /// the width of the field (its hover line fills the template of the field), so the success highlight is not narrower or wider than the highlight of the hover.
    /// </summary>
    [TestFixture]
    [Category("Ui")]
    public class FeedbackLineTests : UiTestHost
        {
        [TestCase("", TestName = "FeedbackLine_HasTheWidthOfTheHoverLine_English")]
        [TestCase("ru", TestName = "FeedbackLine_HasTheWidthOfTheHoverLine_Russian")]
        [TestCase("zh-Hans", TestName = "FeedbackLine_HasTheWidthOfTheHoverLine_Chinese")]
        public void FeedbackLine_HasTheWidthOfTheHoverLine(string culture)
            {
            Ui(() =>
                {
                UseLanguage(culture);
                using var page = CreatePage();
                page.ViewModel.SelectedDeviceConfiguration = "SDNB-M16iA_GW04_CH19";
                page.ViewModel.SerialNumber = "12345678901234567890";

                var view = new MeasurementView { DataContext = page.ViewModel };
                var window = ShowPage(view);
                try
                    {
                    Flush(window);
                    Pump(80);

                    var overlays = Descendants<Border>(view).Where(border => ActionFeedbackBehavior.GetMode(border) == ActionFeedbackMode.Overlay).ToList();
                    Assert.That(overlays, Has.Count.EqualTo(2), "serial number and configuration lines");

                    foreach (var overlay in overlays)
                        {
                        var field = overlay.Parent is Panel panel ? panel.Children.OfType<Control>().Single() : throw new AssertionException("overlay without a field");

                        var overlayBox = overlay.TransformToAncestor(view).TransformBounds(new Rect(overlay.RenderSize));
                        var fieldBox = field.TransformToAncestor(view).TransformBounds(new Rect(field.RenderSize));
                        Assert.That(overlayBox.Left, Is.EqualTo(fieldBox.Left).Within(0.5), $"{field.GetType().Name} left");
                        Assert.That(overlayBox.Width, Is.EqualTo(fieldBox.Width).Within(0.5), $"{field.GetType().Name} width");
                        Assert.That(overlayBox.Bottom, Is.EqualTo(fieldBox.Bottom).Within(0.5), $"{field.GetType().Name} bottom");
                        }
                    }
                finally
                    {
                    window.Close();
                    }
                });
            }

        private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
            {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
                {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is T match) yield return match;
                foreach (var nested in Descendants<T>(child)) yield return nested;
                }
            }
        }
    }
