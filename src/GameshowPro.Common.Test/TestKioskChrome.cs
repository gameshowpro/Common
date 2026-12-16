namespace GameshowPro.Common.Test;

#if WPF
[OSCondition(OperatingSystems.Windows)]
[TestClass]
public partial class TestKioskChrome
{
    [STATestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void KioskContentFillsWindowAndChromeIsRestored(bool customized)
    {
        MetroWindow window = CreateShownWindow(out Border content);

        try
        {
            if (customized)
            {
                window.GlowColor = Colors.OrangeRed;
                window.NonActiveGlowColor = Colors.DodgerBlue;
                window.Padding = new Thickness(7, 11, 13, 17);
            }
            window.UpdateLayout();
            bool titleBar = window.ShowTitleBar;
            bool closeButton = window.ShowCloseButton;
            WindowStyle style = window.WindowStyle;
            Color? glow = window.GlowColor;
            Color? inactiveGlow = window.NonActiveGlowColor;
            Thickness padding = window.Padding;
            ResizeMode resizeMode = window.ResizeMode;
            ImmutableArray<DependencyProperty> properties =
            [
                MetroWindow.ShowTitleBarProperty, MetroWindow.ShowCloseButtonProperty,
                Window.WindowStyleProperty, MetroWindow.GlowColorProperty, MetroWindow.NonActiveGlowColorProperty,
                Window.ResizeModeProperty, MetroWindow.UseNativeCaptionButtonsProperty, Control.PaddingProperty
            ];
            ImmutableArray<object> locals = [.. properties.Select(window.ReadLocalValue)];
            // ReadLocalValue cannot tell a local value from one applied with SetCurrentValue, as ControlzEx applies Padding.
            ImmutableArray<BaseValueSource> sources = [.. properties.Select(p => DependencyPropertyHelper.GetValueSource(window, p).BaseValueSource)];

            Utils.WindowRestoreState restore = new(window);
            Utils.ApplyKioskChrome(window);
            window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            window.UpdateLayout();

            Assert.IsFalse(window.ShowTitleBar);
            Assert.IsFalse(window.ShowCloseButton);
            Assert.AreEqual(WindowStyle.None, window.WindowStyle);
            Assert.IsNull(window.GlowColor);
            Assert.IsNull(window.NonActiveGlowColor);
            Assert.AreEqual(default(Thickness), window.Padding);
            Assert.AreEqual(ResizeMode.NoResize, window.ResizeMode);
            Assert.IsFalse(window.UseNativeCaptionButtons);
            foreach (DependencyProperty property in properties)
            {
                Assert.AreNotSame(DependencyProperty.UnsetValue, window.ReadLocalValue(property), property.Name);
            }

            NativeRect bounds = AssertNativeClientMatchesWindow(window);
            Point topLeft = content.PointToScreen(new Point());
            Point bottomRight = content.PointToScreen(new Point(content.ActualWidth, content.ActualHeight));
            Assert.AreEqual((double)bounds.Left, topLeft.X, 0.01);
            Assert.AreEqual((double)bounds.Top, topLeft.Y, 0.01);
            Assert.AreEqual((double)bounds.Right, bottomRight.X, 0.01);
            Assert.AreEqual((double)bounds.Bottom, bottomRight.Y, 0.01);

            restore.DoRestore(window);
            window.UpdateLayout();
            Assert.AreEqual(titleBar, window.ShowTitleBar);
            Assert.AreEqual(closeButton, window.ShowCloseButton);
            Assert.AreEqual(style, window.WindowStyle);
            Assert.AreEqual(glow, window.GlowColor);
            Assert.AreEqual(inactiveGlow, window.NonActiveGlowColor);
            Assert.AreEqual(padding, window.Padding);
            Assert.AreEqual(resizeMode, window.ResizeMode);
            foreach ((DependencyProperty property, object local) in properties.Zip(locals))
            {
                Assert.AreEqual(local, window.ReadLocalValue(property), property.Name);
            }
            foreach ((DependencyProperty property, BaseValueSource source) in properties.Zip(sources))
            {
                Assert.AreEqual(source, DependencyPropertyHelper.GetValueSource(window, property).BaseValueSource, property.Name);
            }
        }
        finally
        {
            window.Close();
        }
    }

    [STATestMethod]
    public void KioskSurvivesThemeChange()
    {
        MetroWindow window = CreateShownWindow(out _);
        try
        {
            Color changedAccent = Colors.MediumVioletRed;
            Color changedForeground = Colors.PaleGreen;
            Utils.WindowRestoreState restore = new(window);
            Utils.ApplyKioskChrome(window);
            window.Resources["MahApps.Colors.AccentBase"] = changedAccent;
            window.Resources["MahApps.Colors.ThemeForeground"] = changedForeground;
            window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            window.UpdateLayout();

            Assert.IsNull(window.GlowColor);
            Assert.IsNull(window.NonActiveGlowColor);
            Assert.AreEqual(default(Thickness), window.Padding);
            _ = AssertNativeClientMatchesWindow(window);

            restore.DoRestore(window);
            window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            window.UpdateLayout();
            Assert.AreEqual(changedAccent, window.GlowColor);
            Assert.AreEqual(changedForeground, window.NonActiveGlowColor);

            window.Resources["MahApps.Colors.AccentBase"] = Colors.Purple;
            window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            Assert.AreEqual(Colors.Purple, window.GlowColor);
        }
        finally
        {
            window.Close();
        }
    }

    [STATestMethod]
    [DataRow(System.Windows.Data.BindingMode.OneWay)]
    [DataRow(System.Windows.Data.BindingMode.TwoWay)]
    public void KioskRestoresTitleBarBinding(System.Windows.Data.BindingMode mode)
    {
        MetroWindow window = CreateShownWindow(out _);
        try
        {
            ObservableBoolean source = new() { Value = true };
            System.Windows.Data.Binding binding = new(nameof(ObservableBoolean.Value))
            {
                Source = source,
                Mode = mode
            };
            System.Windows.Data.BindingExpressionBase expression = System.Windows.Data.BindingOperations.SetBinding(window, MetroWindow.ShowTitleBarProperty, binding);
            Assert.AreSame(expression, window.ReadLocalValue(MetroWindow.ShowTitleBarProperty));
            window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            Assert.IsTrue(window.ShowTitleBar);

            Utils.WindowRestoreState restore = new(window);
            Utils.ApplyKioskChrome(window);
            window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            Assert.IsFalse(window.ShowTitleBar);
            Assert.IsNull(System.Windows.Data.BindingOperations.GetBindingExpression(window, MetroWindow.ShowTitleBarProperty));
            Assert.IsTrue(source.Value);
            _ = Assert.Throws<ArgumentException>(() => window.SetValue(MetroWindow.ShowTitleBarProperty, expression));

            restore.DoRestore(window);
            window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            Assert.AreSame(binding, System.Windows.Data.BindingOperations.GetBinding(window, MetroWindow.ShowTitleBarProperty));
            Assert.IsTrue(window.ShowTitleBar);

            source.Value = false;
            window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            Assert.IsFalse(window.ShowTitleBar);
        }
        finally
        {
            window.Close();
        }
    }

    [STATestMethod]
    public void KioskPaddingStaysZeroAcrossWindowStates()
    {
        MetroWindow window = CreateShownWindow(out _);
        try
        {
            window.UseNativeCaptionButtons = true;
            window.IgnoreTaskbarOnMaximize = false;
            window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            object localNativeCaptionButtons = window.ReadLocalValue(MetroWindow.UseNativeCaptionButtonsProperty);
            bool nativeCaptionButtons = window.UseNativeCaptionButtons;

            Utils.WindowRestoreState restore = new(window);
            Utils.ApplyKioskChrome(window);
            window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            Assert.AreEqual(default(Thickness), window.Padding);

            ImmutableArray<WindowState> states = [WindowState.Maximized, WindowState.Normal, WindowState.Minimized, WindowState.Normal];
            foreach (WindowState state in states)
            {
                window.WindowState = state;
                window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
                Assert.AreEqual(state, window.WindowState);
                Assert.AreEqual(default(Thickness), window.Padding);
            }

            restore.DoRestore(window);
            window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            Assert.AreEqual(nativeCaptionButtons, window.UseNativeCaptionButtons);
            window.WindowState = WindowState.Minimized;
            window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            Assert.AreEqual(default(Thickness), window.Padding);
            window.WindowState = WindowState.Normal;
            window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            Assert.AreEqual(new Thickness(0, 1, 0, 0), window.Padding);
            Assert.AreEqual(localNativeCaptionButtons, window.ReadLocalValue(MetroWindow.UseNativeCaptionButtonsProperty));
        }
        finally
        {
            window.Close();
        }
    }

    [STATestMethod]
    public void KioskRestoresDynamicResourceReference()
    {
        MetroWindow window = CreateShownWindow(out _);
        try
        {
            Color firstAccent = Colors.CornflowerBlue;
            Color secondAccent = Colors.Goldenrod;
            window.Resources["KioskTestAccent"] = firstAccent;
            window.SetResourceReference(MetroWindow.GlowColorProperty, "KioskTestAccent");
            object reference = window.ReadLocalValue(MetroWindow.GlowColorProperty);
            window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            Assert.AreEqual(firstAccent, window.GlowColor);

            Utils.WindowRestoreState restore = new(window);
            Utils.ApplyKioskChrome(window);
            window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            Assert.IsNull(window.GlowColor);

            restore.DoRestore(window);
            window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            Assert.AreEqual(firstAccent, window.GlowColor);

            Assert.AreSame(reference, window.ReadLocalValue(MetroWindow.GlowColorProperty));
            window.Resources["KioskTestAccent"] = secondAccent;
            window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            Assert.AreEqual(secondAccent, window.GlowColor);
        }
        finally
        {
            window.Close();
        }
    }

    private static MetroWindow CreateShownWindow(out Border content)
    {
        content = new();
        MetroWindow window = new()
        {
            Width = 480,
            Height = 300,
            ShowActivated = false,
            WindowTransitionsEnabled = false,
            Content = content
        };
        window.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/GameshowPro.Common;component/View/MahAppsHost.xaml")
        });
        window.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/MahApps.Metro;component/Styles/Themes/Dark.Steel.xaml")
        });
        window.Show();
        window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
        window.UpdateLayout();
        return window;
    }

    private static NativeRect AssertNativeClientMatchesWindow(MetroWindow window)
    {
        IntPtr handle = new WindowInteropHelper(window).Handle;
        Assert.IsTrue(WindowNativeMethods.GetWindowRect(handle, out NativeRect bounds));
        Assert.IsTrue(WindowNativeMethods.GetClientRect(handle, out NativeRect client));
        NativePoint origin = new() { X = client.Left, Y = client.Top };
        Assert.IsTrue(WindowNativeMethods.ClientToScreen(handle, ref origin));
        Assert.AreEqual(bounds.Left, origin.X);
        Assert.AreEqual(bounds.Top, origin.Y);
        Assert.AreEqual(bounds.Right - bounds.Left, client.Right - client.Left);
        Assert.AreEqual(bounds.Bottom - bounds.Top, client.Bottom - client.Top);
        return bounds;
    }

    private sealed class ObservableBoolean : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public bool Value
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
            }
        }
    }

    internal struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    internal struct NativePoint
    {
        public int X;
        public int Y;
    }

    private static partial class WindowNativeMethods
    {
        [LibraryImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool GetWindowRect(IntPtr handle, out NativeRect rect);

        [LibraryImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool GetClientRect(IntPtr handle, out NativeRect rect);

        [LibraryImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool ClientToScreen(IntPtr handle, ref NativePoint point);
    }
}
#endif
