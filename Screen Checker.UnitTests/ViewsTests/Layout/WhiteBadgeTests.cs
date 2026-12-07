using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Moq;
using ScreenChecker.Interfaces;
using ScreenChecker.Models;
using ScreenChecker.Views;

namespace ScreenChecker.UnitTests.ViewsTests.Layout
    {
    /// <summary>
    /// The white point exists only for a TV: its button goes with the TV check box, and so must the badge with the remark of its measurement.
    /// </summary>
    [TestFixture]
    [Category("Ui")]
    public class WhiteBadgeTests : UiTestHost
        {
        private static IEnumerable<T> Descendants<T>(DependencyObject parent) where T : DependencyObject
            {
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
                {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T match) yield return match;
                foreach (var nested in Descendants<T>(child)) yield return nested;
                }
            }

        [Test]
        public void WhiteBadge_FollowsTheTvCheckBox_WhateverRemarkTheMeasurementKeeps()
            {
            Ui(() =>
                {
                UseLanguage("");
                using var page = CreatePage();
                var statuses = page.Statuses.AllMeasurementButtonStatuses.ToDictionary(s => Enum.Parse<MeasurementLocation>(s.Location));
                Mock.Get(page.Statuses).Setup(s => s.Statuses).Returns(statuses);
                var white = statuses[MeasurementLocation.WhiteColor];

                var view = new MeasurementView { DataContext = page.ViewModel };
                var window = ShowPage(view, widthFactor: 2, heightFactor: 2);
                try
                    {
                    var badgeStyle = view.FindResource("WhiteSpecBadgeStyle");
                    Visibility BadgeVisibility()
                        {
                        Flush(window);
                        return Descendants<ContentControl>(view).Single(c => ReferenceEquals(c.Style, badgeStyle)).Visibility;
                        }

                    void KeepRemark()
                        {
                        white.IsPassed = true;
                        white.SpecRemark = SpecStatus.Warning;
                        }

                    page.ViewModel.IsTvCheckboxChecked = true;
                    KeepRemark();
                    Assert.That(BadgeVisibility(), Is.EqualTo(Visibility.Visible), "a TV shows the remark of its white point");

                    page.ViewModel.IsTvCheckboxChecked = false;
                    KeepRemark();
                    Assert.That(BadgeVisibility(), Is.EqualTo(Visibility.Collapsed), "the button is gone, so is its badge");

                    page.ViewModel.IsTvCheckboxChecked = true;
                    KeepRemark();
                    Assert.That(BadgeVisibility(), Is.EqualTo(Visibility.Visible), "the badge returns with the check box");
                    }
                finally
                    {
                    window.Close();
                    }
                });
            }
        }
    }
