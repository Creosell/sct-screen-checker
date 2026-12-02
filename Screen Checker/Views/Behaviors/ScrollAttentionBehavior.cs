using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ScreenChecker.Models;

namespace ScreenChecker.Views.Behaviors
{
    /// <summary>
    /// Attached behavior of a <see cref="ScrollViewer"/> that hosts an <see cref="ItemsControl"/>: it reports the strongest
    /// attention level of the rows that are scrolled out of view above and below, so the page can hint at them
    /// (<c>behaviors:ScrollAttentionBehavior.IsEnabled="True"</c>, rows carry the level through <see cref="LevelProperty"/>).
    /// </summary>
    public static class ScrollAttentionBehavior
    {
        private static readonly ConditionalWeakTable<ScrollViewer, Action> Updaters = new();

        /// <summary>Turns the tracking on for a scroll viewer.</summary>
        public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
            "IsEnabled", typeof(bool), typeof(ScrollAttentionBehavior), new PropertyMetadata(false, OnIsEnabledChanged));

        /// <summary>The attention level of a row container: only <see cref="SpecStatus.Warning"/> and <see cref="SpecStatus.Fail"/> count, any other status asks for nothing.</summary>
        public static readonly DependencyProperty LevelProperty = DependencyProperty.RegisterAttached(
            "Level", typeof(SpecStatus), typeof(ScrollAttentionBehavior), new PropertyMetadata(SpecStatus.Pass, OnLevelChanged));

        /// <summary>The strongest level among the rows above the visible area.</summary>
        public static readonly DependencyProperty AttentionAboveProperty = DependencyProperty.RegisterAttached(
            "AttentionAbove", typeof(SpecStatus), typeof(ScrollAttentionBehavior), new PropertyMetadata(SpecStatus.Pass));

        /// <summary>The strongest level among the rows below the visible area.</summary>
        public static readonly DependencyProperty AttentionBelowProperty = DependencyProperty.RegisterAttached(
            "AttentionBelow", typeof(SpecStatus), typeof(ScrollAttentionBehavior), new PropertyMetadata(SpecStatus.Pass));

        public static bool GetIsEnabled(DependencyObject element) => (bool)element.GetValue(IsEnabledProperty);

        public static void SetIsEnabled(DependencyObject element, bool value) => element.SetValue(IsEnabledProperty, value);

        public static SpecStatus GetLevel(DependencyObject element) => (SpecStatus)element.GetValue(LevelProperty);

        public static void SetLevel(DependencyObject element, SpecStatus value) => element.SetValue(LevelProperty, value);

        public static SpecStatus GetAttentionAbove(DependencyObject element) => (SpecStatus)element.GetValue(AttentionAboveProperty);

        public static void SetAttentionAbove(DependencyObject element, SpecStatus value) => element.SetValue(AttentionAboveProperty, value);

        public static SpecStatus GetAttentionBelow(DependencyObject element) => (SpecStatus)element.GetValue(AttentionBelowProperty);

        public static void SetAttentionBelow(DependencyObject element, SpecStatus value) => element.SetValue(AttentionBelowProperty, value);

        private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not ScrollViewer scroll) return;

            Updaters.Remove(scroll);
            if (e.NewValue is not true) return;

            var pending = false;
            Action schedule = () =>
            {
                if (pending) return;
                pending = true;
                scroll.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
                {
                    pending = false;
                    Update(scroll);
                });
            };
            Updaters.Add(scroll, schedule);
            scroll.ScrollChanged += (_, _) => schedule();
            scroll.Loaded += (_, _) => schedule();
        }

        private static void OnLevelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (FindScrollViewer(d) is { } scroll && Updaters.TryGetValue(scroll, out var schedule)) schedule();
        }

        private static ScrollViewer? FindScrollViewer(DependencyObject element)
        {
            for (var parent = VisualTreeHelper.GetParent(element); parent != null; parent = VisualTreeHelper.GetParent(parent))
                if (parent is ScrollViewer scroll) return scroll;

            return null;
        }

        /// <summary>
        /// Finds the strongest level among the rows that count as scrolled out of view above or below the visible area
        /// (see <see cref="Classify"/>).
        /// </summary>
        private static void Update(ScrollViewer scroll)
        {
            if (scroll.Content is not ItemsControl items) return;

            var above = SpecStatus.Pass;
            var below = SpecStatus.Pass;
            for (var i = 0; i < items.Items.Count; i++)
            {
                if (items.ItemContainerGenerator.ContainerFromIndex(i) is not FrameworkElement row || !row.IsVisible || row.ActualHeight == 0) continue;

                var level = GetLevel(row);
                if (level is not (SpecStatus.Warning or SpecStatus.Fail)) continue;

                var top = row.TranslatePoint(new Point(0, 0), scroll).Y;
                switch (Classify(top, row.ActualHeight, scroll.ViewportHeight))
                {
                    case RowPlacement.Above: above = Max(above, level); break;
                    case RowPlacement.Below: below = Max(below, level); break;
                }
            }

            SetAttentionAbove(scroll, above);
            SetAttentionBelow(scroll, below);
        }

        /// <summary>
        /// Tells where a row lies relative to the visible area. A row counts as out of view when less than
        /// <see cref="MinVisibleShare"/> of its height is visible, so a sliver of pixels at the edge does not keep the hint
        /// away, while the hint still changes at a single scroll position instead of flickering on every pixel.
        /// </summary>
        /// <param name="top">Top edge of the row relative to the top of the viewport.</param>
        /// <param name="height">Height of the row; a row without height is always <see cref="RowPlacement.Visible"/>.</param>
        /// <param name="viewportHeight">Height of the visible area.</param>
        /// <returns><see cref="RowPlacement.Above"/> or <see cref="RowPlacement.Below"/> when the row is mostly out of view, otherwise <see cref="RowPlacement.Visible"/>.</returns>
        internal static RowPlacement Classify(double top, double height, double viewportHeight)
        {
            if (height <= 0) return RowPlacement.Visible;

            var visible = Math.Min(top + height, viewportHeight) - Math.Max(top, 0);
            if (visible >= height * MinVisibleShare) return RowPlacement.Visible;

            return top < 0 ? RowPlacement.Above : RowPlacement.Below;
        }

        /// <summary>The share of its height a row must show to count as visible.</summary>
        internal const double MinVisibleShare = 0.5;

        /// <summary>Where a row lies relative to the visible area of its scroll viewer.</summary>
        public enum RowPlacement
        {
            Visible,
            Above,
            Below
        }

        private static SpecStatus Max(SpecStatus first, SpecStatus second) => first >= second ? first : second;
    }
}
