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
        Border content = new();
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

        try
        {
            window.Show();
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
            object localPadding = window.ReadLocalValue(Control.PaddingProperty);
            ResizeMode resizeMode = window.ResizeMode;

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

            IntPtr handle = new WindowInteropHelper(window).Handle;
            Assert.IsTrue(WindowNativeMethods.GetWindowRect(handle, out NativeRect bounds));
            Assert.IsTrue(WindowNativeMethods.GetClientRect(handle, out NativeRect client));
            NativePoint origin = new() { X = client.Left, Y = client.Top };
            Assert.IsTrue(WindowNativeMethods.ClientToScreen(handle, ref origin));
            Assert.AreEqual(bounds.Left, origin.X);
            Assert.AreEqual(bounds.Top, origin.Y);
            Assert.AreEqual(bounds.Right - bounds.Left, client.Right - client.Left);
            Assert.AreEqual(bounds.Bottom - bounds.Top, client.Bottom - client.Top);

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
            Assert.AreEqual(localPadding, window.ReadLocalValue(Control.PaddingProperty));
            Assert.AreEqual(resizeMode, window.ResizeMode);
        }
        finally
        {
            window.Close();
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
