using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using ScreenChecker.Models;
using ScreenChecker.ViewModels;
using ScreenChecker.ViewModels.SettingsPage;

namespace ScreenChecker.UnitTests.ViewsTests.Layout
    {
    /// <summary>
    /// A drop-down list and a context menu are windows of their own and do not take the scale the window draws its content with: for every
    /// interface size of the settings the lists must be drawn at that size, like the page they belong to.
    /// </summary>
    [TestFixture]
    [Category("Ui")]
    public class PopupScaleTests : UiTestHost
        {
        private static IEnumerable<SettingsViewModel.InterfaceScaleOption> InterfaceSizes => SettingsViewModel.AvailableInterfaceScales;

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

        /// <summary>The scale a popup root draws its content with (1 without a transform).</summary>
        private static double ScaleOf(FrameworkElement element) => (element.LayoutTransform as ScaleTransform)?.ScaleX ?? 1;

        private static IEnumerable<MenuItem> Containers(ItemsControl owner) =>
            owner.Items.Cast<object>().Select(owner.ItemContainerGenerator.ContainerFromItem).OfType<MenuItem>();

        /// <summary>The height of an element in device pixels, whatever transforms its popup is drawn with.</summary>
        private static double OnScreenHeight(FrameworkElement element) =>
            element.PointToScreen(new Point(0, element.ActualHeight)).Y - element.PointToScreen(new Point(0, 0)).Y;

        [Test]
        public void DropDownListsAndMenus_AreDrawnAtTheInterfaceSize()
            {
            Ui(() =>
                {
                UseLanguage("");
                var problems = new List<string>();
                using var page = CreatePage();
                var settings = CreateSettings(page.Analyzer);
                CalibrateAnalyzer(page, "WWWWWWWWWW");
                var folderNode = new DeviceConfigTreeNode { DisplayName = "EL33", IsFolder = true };
                folderNode.Children.Add(new DeviceConfigTreeNode { DisplayName = "SDX-32F3000MBB_EL33", RelativePath = "EL33/a" });
                page.ViewModel.DeviceConfigurationTree.Add(folderNode);
                page.ViewModel.DeviceConfigurationTree.Add(new DeviceConfigTreeNode { DisplayName = "SDMN-M27-IP01", RelativePath = "b" });
                UiMetrics.WorkAreaOverride = new Size(6000, 4000);
                var window = ShowMainWindow(page, settings, sizeFromScreen: true);
                try
                    {
                    var root = (FrameworkElement)window.Content;
                    var navigate = ((MainWindowViewModel)window.DataContext).NavigateCommand;

                    foreach (var size in InterfaceSizes)
                        {
                        settings.SelectedInterfaceScale = size;
                        double factor = size.Factor;

                        navigate.Execute("Settings");
                        Flush(window);
                        navigate.Execute("Measurement");
                        Flush(window);
                        var configurationButton = Descendants<Button>(root).FirstOrDefault(b => b.ContextMenu != null);
                        if (configurationButton == null)
                            {
                            problems.Add($"[interface {size.DisplayName}]: the button of the device configuration is not found");
                            continue;
                            }
                        var menu = configurationButton.ContextMenu!;
                        menu.PlacementTarget = configurationButton;
                        menu.IsOpen = true;
                        Flush(window);
                        if (Math.Abs(ScaleOf(menu) - factor) > 0.001)
                            problems.Add($"[interface {size.DisplayName}]: the menu of the device configurations is drawn at {ScaleOf(menu):F2}, not {factor:F2}");
                        var folder = Containers(menu).FirstOrDefault(i => i.HasItems);
                        if (folder == null) problems.Add("no folder item"); else
                            {
                            var firstLevel = Containers(menu).First(i => !i.HasItems);
                            folder.IsSubmenuOpen = true;
                            Flush(window);
                            var nested = Containers(folder).FirstOrDefault(i => !i.HasItems);
                            if (nested == null) problems.Add("no nested item"); else
                                {
                                double outer = OnScreenHeight(firstLevel), inner = OnScreenHeight(nested);
                                if (Math.Abs(outer - inner) > 1)
                                    problems.Add($"[interface {size.DisplayName}]: an item of a submenu is {inner:F1} px high on the screen, an item of the menu {outer:F1}");
                                }
                            }
                        menu.IsOpen = false;
                        }
                    }
                finally
                    {
                    window.Close();
                    settings.SelectedInterfaceScale = SettingsViewModel.AvailableInterfaceScales[0];
                    UiMetrics.WorkAreaOverride = null;
                    }

                Assert.That(problems, Is.Empty, Environment.NewLine + string.Join(Environment.NewLine, problems));
                });
            }

        /// <summary>
        /// Whatever opens above the page (a drop-down list, a tooltip, a menu and the submenu of a menu) must be drawn at the very scale of the
        /// page: the popups of a popup used to take the scale of their parent once more.
        /// </summary>
        [TestCase(6000, 4000)]
        [TestCase(800, 450)]
        public void EveryPopup_IsDrawnAtTheScaleOfThePage(int workWidth, int workHeight)
            {
            Ui(() =>
                {
                UseLanguage("");
                var problems = new List<string>();
                using var page = CreatePage();
                var settings = CreateSettings(page.Analyzer);
                CalibrateAnalyzer(page, "WWWWWWWWWW");
                var folderNode = new DeviceConfigTreeNode { DisplayName = "EL33", IsFolder = true };
                folderNode.Children.Add(new DeviceConfigTreeNode { DisplayName = "SDX-32F3000MBB_EL33", RelativePath = "EL33/a" });
                page.ViewModel.DeviceConfigurationTree.Add(folderNode);
                page.ViewModel.DeviceConfigurationTree.Add(new DeviceConfigTreeNode { DisplayName = "SDMN-M27-IP01", RelativePath = "b" });
                UiMetrics.WorkAreaOverride = new Size(workWidth, workHeight);
                var window = ShowMainWindow(page, settings, sizeFromScreen: true);
                try
                    {
                    var root = (FrameworkElement)window.Content;
                    var navigate = ((MainWindowViewModel)window.DataContext).NavigateCommand;

                    foreach (var size in InterfaceSizes)
                        {
                        settings.SelectedInterfaceScale = size;

                        void Compare(string what, FrameworkElement shown, FrameworkElement reference)
                            {
                            double expected = OnScreenHeight(reference) / reference.ActualHeight, actual = OnScreenHeight(shown) / shown.ActualHeight;
                            if (Math.Abs(expected - actual) > (0.05 * expected) + (2.0 / Math.Min(shown.ActualHeight, reference.ActualHeight)))
                                problems.Add($"[interface {size.DisplayName}, work area {workWidth}x{workHeight}]: {what} is drawn at {actual:F2} of its layout size, the page at {expected:F2}");
                            }

                        navigate.Execute("Settings");
                        Flush(window);
                        var combo = Descendants<ComboBox>(root).First(c => c.IsVisible);
                        combo.IsDropDownOpen = true;
                        Flush(window);
                        var item = Descendants<ComboBoxItem>(combo).FirstOrDefault(i => i.IsVisible) ?? (ComboBoxItem?)combo.ItemContainerGenerator.ContainerFromIndex(0);
                        if (item != null) Compare("an item of a drop-down list", item, combo);
                        combo.IsDropDownOpen = false;

                        var label = new TextBlock { Text = "tip" };
                        var tip = new ToolTip { Content = label, PlacementTarget = combo, IsOpen = true };
                        Flush(window);
                        Compare("a tooltip", label, combo);
                        tip.IsOpen = false;

                        navigate.Execute("Measurement");
                        Flush(window);
                        var button = Descendants<Button>(root).First(b => b.ContextMenu != null);
                        var menu = button.ContextMenu!;
                        menu.PlacementTarget = button;
                        menu.IsOpen = true;
                        Flush(window);
                        var entry = Containers(menu).First(i => !i.HasItems);
                        Compare("an item of the menu", entry, button);
                        var entryLabel = new TextBlock { Text = "tip" };
                        var entryTip = new ToolTip { Content = entryLabel, PlacementTarget = entry, IsOpen = true };
                        Flush(window);
                        Compare("a tooltip of a menu item", entryLabel, button);
                        entryTip.IsOpen = false;
                        var folder = Containers(menu).First(i => i.HasItems);
                        folder.IsSubmenuOpen = true;
                        Flush(window);
                        Compare("an item of the submenu", Containers(folder).First(), button);
                        menu.IsOpen = false;
                        }
                    }
                finally
                    {
                    window.Close();
                    settings.SelectedInterfaceScale = SettingsViewModel.AvailableInterfaceScales[0];
                    UiMetrics.WorkAreaOverride = null;
                    }

                Assert.That(problems, Is.Empty, Environment.NewLine + string.Join(Environment.NewLine, problems));
                });
            }

        [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern nint GetDC(nint window);
        [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern int ReleaseDC(nint window, nint dc);
        [System.Runtime.InteropServices.DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint dc);
        [System.Runtime.InteropServices.DllImport("gdi32.dll")] private static extern nint CreateCompatibleBitmap(nint dc, int width, int height);
        [System.Runtime.InteropServices.DllImport("gdi32.dll")] private static extern nint SelectObject(nint dc, nint handle);
        [System.Runtime.InteropServices.DllImport("gdi32.dll")] private static extern bool BitBlt(nint target, int x, int y, int width, int height, nint source, int sourceX, int sourceY, int operation);
        [System.Runtime.InteropServices.DllImport("gdi32.dll")] private static extern bool DeleteObject(nint handle);
        [System.Runtime.InteropServices.DllImport("gdi32.dll")] private static extern bool DeleteDC(nint dc);

        /// <summary>Saves a rectangle of the screen (device pixels, popups included) as a PNG.</summary>
        private static void SaveScreen(int x, int y, int width, int height, string file)
            {
            nint screen = GetDC(0), memory = CreateCompatibleDC(screen), bitmap = CreateCompatibleBitmap(screen, width, height);
            var previous = SelectObject(memory, bitmap);
            BitBlt(memory, 0, 0, width, height, screen, x, y, 0x00CC0020 | 0x40000000);
            SelectObject(memory, previous);
            var source = System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
            var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(source));
            using (var stream = File.Create(file)) encoder.Save(stream);
            DeleteObject(bitmap);
            DeleteDC(memory);
            ReleaseDC(0, screen);
            }

        /// <summary>
        /// Saves screenshots of the real screen (popups are separate windows and are not in a rendered picture) of a window that is shrunk
        /// to the room, with the menu of the device configurations, its submenu and a tooltip open. Run by hand with the folder in <c>SCT_UI_SHOTS</c>.
        /// </summary>
        [Test]
        [Explicit("Writes screenshots of the screen to the folder of SCT_UI_SHOTS")]
        public void ScreenShots_OfPopupsInAShrunkWindow()
            {
            string folder = Environment.GetEnvironmentVariable("SCT_UI_SHOTS") ?? throw new InvalidOperationException("SCT_UI_SHOTS is not set");
            string suffix = Environment.GetEnvironmentVariable("SCT_UI_SHOTS_NAME") ?? "shot";
            Ui(() =>
                {
                UseLanguage("");
                using var page = CreatePage();
                var settings = CreateSettings(page.Analyzer);
                CalibrateAnalyzer(page, "WWWWWWWWWW");
                var folderNode = new DeviceConfigTreeNode { DisplayName = "EL33", IsFolder = true };
                folderNode.Children.Add(new DeviceConfigTreeNode { DisplayName = "SDX-32F3000MBB_EL33", RelativePath = "EL33/a" });
                folderNode.Children.Add(new DeviceConfigTreeNode { DisplayName = "SDX-43F3100MBA_EL33", RelativePath = "EL33/b" });
                page.ViewModel.DeviceConfigurationTree.Add(new DeviceConfigTreeNode { DisplayName = "CH33", IsFolder = true });
                page.ViewModel.DeviceConfigurationTree.Add(folderNode);
                page.ViewModel.DeviceConfigurationTree.Add(new DeviceConfigTreeNode { DisplayName = "SDMN-M27-IP01", RelativePath = "b" });
                UiMetrics.WorkAreaOverride = new Size(1280, 720);
                settings.SelectedInterfaceScale = SettingsViewModel.AvailableInterfaceScales.First(s => s.Factor == 2);
                var window = ShowMainWindow(page, settings, sizeFromScreen: true);
                try
                    {
                    window.Left = 0;
                    window.Top = 0;
                    Flush(window);
                    var root = (FrameworkElement)window.Content;
                    ((MainWindowViewModel)window.DataContext).NavigateCommand.Execute("Measurement");
                    Flush(window);
                    var button = Descendants<Button>(root).First(b => b.ContextMenu != null);
                    var menu = button.ContextMenu!;
                    menu.PlacementTarget = button;
                    menu.IsOpen = true;
                    Flush(window);
                    var tip = new ToolTip { Content = new TextBlock { Text = "A tooltip of the page" }, PlacementTarget = Containers(menu).First(i => !i.HasItems), Placement = PlacementMode.Left, IsOpen = true };
                    var folder2 = Containers(menu).First(i => (i.DataContext as DeviceConfigTreeNode)?.DisplayName == "EL33");
                    folder2.IsSubmenuOpen = true;
                    Flush(window);
                    Pump(300);

                    var topLeft = window.PointToScreen(new Point(0, 0));
                    var bottomRight = window.PointToScreen(new Point(window.ActualWidth, window.ActualHeight));
                    int x = (int)topLeft.X, y = (int)topLeft.Y, w = (int)(bottomRight.X - topLeft.X), h = (int)(bottomRight.Y - topLeft.Y);
                    Directory.CreateDirectory(folder);
                    SaveScreen(x, y, w, h, Path.Combine(folder, $"popups_{suffix}.png"));
                    tip.IsOpen = false;
                    menu.IsOpen = false;
                    }
                finally
                    {
                    window.Close();
                    settings.SelectedInterfaceScale = SettingsViewModel.AvailableInterfaceScales[0];
                    UiMetrics.WorkAreaOverride = null;
                    }
                });
            }

        [Test]
        public void ToolTips_AreDrawnAtTheInterfaceSize()
            {
            Ui(() =>
                {
                UseLanguage("");
                var problems = new List<string>();
                var window = new Window { Width = 200, Height = 100, WindowStyle = WindowStyle.None, ShowInTaskbar = false, Left = -20000, Top = -20000, Content = new Button { Content = "x", ToolTip = "tip" } };
                window.Show();
                try
                    {
                    foreach (var size in InterfaceSizes)
                        {
                        UiMetrics.UiScale = size.Factor;
                        var tip = new ToolTip { Content = "tip", PlacementTarget = (UIElement)window.Content, IsOpen = true };
                        Flush(window);
                        if (Math.Abs(ScaleOf(tip) - size.Factor) > 0.001)
                            problems.Add($"[interface {size.DisplayName}]: a tooltip is drawn at {ScaleOf(tip):F2}, not {size.Factor:F2}");
                        tip.IsOpen = false;
                        }
                    }
                finally
                    {
                    window.Close();
                    UiMetrics.UiScale = 1;
                    }

                Assert.That(problems, Is.Empty, Environment.NewLine + string.Join(Environment.NewLine, problems));
                });
            }
        }
    }
