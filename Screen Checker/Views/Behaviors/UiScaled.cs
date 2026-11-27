using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ScreenChecker.Views.Behaviors
    {
    /// <summary>
    /// Draws an element at the interface size of the settings. A popup (the list of a combo box, a context menu, a tooltip) is a window
    /// of its own and does not take the scale the window draws its content with, so the root of a popup asks for it here. A menu or a tooltip
    /// is also shrunk like the page of the window it opens over when that window is shrunk to the room (<see cref="MinimumSizeViewbox"/>).
    /// </summary>
    internal static class UiScaled
        {
        private static readonly ConditionalWeakTable<FrameworkElement, Action> Handlers = new();

        /// <summary>Whether the element is drawn <see cref="UiMetrics.UiScale"/> times larger and follows the scale when it changes.</summary>
        public static readonly DependencyProperty EnabledProperty =
            DependencyProperty.RegisterAttached("Enabled", typeof(bool), typeof(UiScaled), new PropertyMetadata(false, OnEnabledChanged));

        /// <summary>Gets whether the element follows the interface size.</summary>
        public static bool GetEnabled(DependencyObject element) => (bool)element.GetValue(EnabledProperty);

        /// <summary>Sets whether the element follows the interface size.</summary>
        public static void SetEnabled(DependencyObject element, bool value) => element.SetValue(EnabledProperty, value);

        private static void OnEnabledChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
            {
            if (sender is not FrameworkElement element) return;

            element.Loaded -= OnLoaded;
            element.Unloaded -= OnUnloaded;
            if ((bool)e.NewValue)
                {
                element.Loaded += OnLoaded;
                element.Unloaded += OnUnloaded;
                if (element.IsLoaded) Attach(element);
                }
            else
                {
                Detach(element);
                }
            }

        private static void OnLoaded(object sender, RoutedEventArgs e) => Attach((FrameworkElement)sender);

        private static void OnUnloaded(object sender, RoutedEventArgs e) => Detach((FrameworkElement)sender);

        private static void Attach(FrameworkElement element)
            {
            void Apply()
                {
                double scale = UiMetrics.UiScale * ShrinkOf(element);
                element.LayoutTransform = scale == 1 ? Transform.Identity : new ScaleTransform(scale, scale);
                }

            Detach(element);
            Apply();
            Handlers.Add(element, Apply);
            UiMetrics.UiScaleChanged += Apply;
            }

        /// <summary>
        /// Gets the factor the window that a menu or a tooltip opens over shrinks its page by (1 for any other element or a window that is not shrunk).
        /// </summary>
        private static double ShrinkOf(FrameworkElement element)
            {
            DependencyObject? target = element switch
                {
                    ContextMenu menu => menu.PlacementTarget,
                    ToolTip tip => tip.PlacementTarget,
                    _ => null
                    };

            // The target may be an item of another menu: follow the menu it belongs to up to the page
            while (target != null && Window.GetWindow(target) == null)
                {
                target = LogicalTreeHelper.GetParent(target) switch
                    {
                        ContextMenu menu => menu.PlacementTarget,
                        DependencyObject parent => parent,
                        _ => null
                        };
                }
            return target != null && Window.GetWindow(target)?.Content is MinimumSizeViewbox viewbox ? viewbox.Scale : 1;
            }

        private static void Detach(FrameworkElement element)
            {
            if (!Handlers.TryGetValue(element, out var apply)) return;
            UiMetrics.UiScaleChanged -= apply;
            Handlers.Remove(element);
            }
        }
    }
