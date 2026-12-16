// (C) Barjonas LLC 2025

namespace GameshowPro.Common;

public static partial class Utils
{
    /// <summary>
    /// Size a window to fill a given display and configure it to appear without any chrome.
    /// </summary>
    /// <param name="wnd">The Window to size.</param>
    /// <param name="index">The index of the target screen, where zero is always the primary.</param>
    /// <param name="prevState">The previous state of the window, to allow restoring it later.</param>
    public static void SetAsKiosk(this Window wnd, int index, ref WindowRestoreState? prevState)
    {
        WindowRestoreState? restoreTo = prevState;
        prevState = new WindowRestoreState(wnd);
        if (index > -1 && SizeWindowToScreen(wnd, index))
        {
            wnd.Show();
            ApplyKioskChrome(wnd);
            if (!Debugger.IsAttached) //Too annoying otherwise
            {
                wnd.Cursor = Cursors.None;
            }
            wnd.Topmost = true;
            wnd.ShowInTaskbar = true;
        }
        else
        {
            wnd.Show();
            restoreTo?.DoRestore(wnd);
        }
    }

    internal static void ApplyKioskChrome(Window wnd)
    {
        if (wnd is MahApps.Metro.Controls.MetroWindow mw)
        {
            mw.SetCurrentValue(MahApps.Metro.Controls.MetroWindow.ShowTitleBarProperty, false);
            mw.SetCurrentValue(MahApps.Metro.Controls.MetroWindow.ShowCloseButtonProperty, false);

            // MahApps 3 keeps the native frame and glow when its title bar is hidden.
            mw.SetCurrentValue(Window.WindowStyleProperty, WindowStyle.None);
            mw.SetCurrentValue(MahApps.Metro.Controls.MetroWindow.GlowColorProperty, null);
            mw.SetCurrentValue(MahApps.Metro.Controls.MetroWindow.NonActiveGlowColorProperty, null);
            mw.SetCurrentValue(Window.ResizeModeProperty, ResizeMode.NoResize);
            mw.SetCurrentValue(Control.PaddingProperty, default(Thickness));
        }
        else
        {
            wnd.WindowStyle = WindowStyle.None;
            wnd.ResizeMode = ResizeMode.NoResize;
        }
    }

    public class WindowRestoreState
    {
        private Rectangle _rect;
        private readonly WindowStyle _style;
        private readonly bool _showTitleBar;
        private readonly bool _showCloseButton;
        private readonly Color? _glowColor;
        private readonly Color? _nonActiveGlowColor;
        private readonly Thickness _padding;
        private readonly ResizeMode _mode;
        private readonly Cursor _cursor;
        private readonly bool _topMost;
        private readonly bool _taskBar;
        internal WindowRestoreState(Window wnd)
        {
            _rect = new((int)wnd.Left, (int)wnd.Top, (int)wnd.Width, (int)wnd.Height);
            _style = wnd.WindowStyle;
            _mode = wnd.ResizeMode;
            _cursor = wnd.Cursor;
            _topMost = wnd.Topmost;
            _taskBar = wnd.ShowInTaskbar;
            if (wnd is MahApps.Metro.Controls.MetroWindow mw)
            {
                _showTitleBar = mw.ShowTitleBar;
                _showCloseButton = mw.ShowCloseButton;
                _glowColor = mw.GlowColor;
                _nonActiveGlowColor = mw.NonActiveGlowColor;
                _padding = mw.Padding;
            }
        }

        internal void DoRestore(Window wnd)
        {
            wnd.SizeWindowToRect(_rect);
            if (wnd is MahApps.Metro.Controls.MetroWindow)
            {
                wnd.SetCurrentValue(Window.ResizeModeProperty, _mode);
            }
            else
            {
                wnd.ResizeMode = _mode;
            }
            wnd.Cursor = _cursor;
            wnd.Topmost = _topMost;
            wnd.ShowInTaskbar = _taskBar;
            if (wnd is MahApps.Metro.Controls.MetroWindow mw)
            {
                mw.SetCurrentValue(MahApps.Metro.Controls.MetroWindow.ShowTitleBarProperty, _showTitleBar);
                mw.SetCurrentValue(MahApps.Metro.Controls.MetroWindow.ShowCloseButtonProperty, _showCloseButton);
                mw.SetCurrentValue(Window.WindowStyleProperty, _style);
                mw.SetCurrentValue(MahApps.Metro.Controls.MetroWindow.GlowColorProperty, _glowColor);
                mw.SetCurrentValue(MahApps.Metro.Controls.MetroWindow.NonActiveGlowColorProperty, _nonActiveGlowColor);

                // ControlzEx can update padding as the window chrome changes.
                mw.SetCurrentValue(Control.PaddingProperty, _padding);
            }
            else
            {
                wnd.WindowStyle = _style;
            }
        }
    }

    /// <summary>
    /// Size a window to fill a given display.
    /// </summary>
    /// <param name="window">The Window to size.</param>
    /// <param name="index">The index of the target screen, where zero is always the primary.</param>
    public static bool SizeWindowToScreen(this Window window, int index)
    {
        Rectangle? target = null;
        if (index == 0)
        {
            target = System.Windows.Forms.Screen.PrimaryScreen?.Bounds;
        }
        else
        {
            int i = 0;
            foreach (System.Windows.Forms.Screen d in System.Windows.Forms.Screen.AllScreens)
            {
                if (!d.Primary)
                {
                    i++;
                    if (i == index)
                    {
                        target = d.Bounds;
                        break;
                    }
                }
            }
        }
        if (target is { Width: > 0, Height: > 0 } bounds)
        {
            SizeWindowToRect(window, bounds);
            return true;
        }
        else
        {
            return false;
        }
    }

    public static void SizeWindowToRect(this Window window, Rectangle target)
    {
        window.Left = target.Left;
        window.Top = target.Top;
        window.Width = target.Width;
        window.Height = target.Height;
    }

    /// <summary>
    /// Returns true if process is currently running with elevated permissions.
    /// </summary>
    public static bool IsElevated
        => WindowsIdentity.GetCurrent().Owner?.IsWellKnown(WellKnownSidType.BuiltinAdministratorsSid) == true;

    public static bool IsAdministrator()
    {
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();

        if (identity is not null)
        {
            WindowsPrincipal principal = new(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }

        return false;
    }

    /// <summary>
    /// Try to convert a given string to a Windows Media Color, based on ColorConverter but with potential added functionality in future.
    /// </summary>
    /// <param name="input"></param>
    /// <param name="color"></param>
    public static bool TryStringToColor(string input, [NotNullWhen(true)] out System.Windows.Media.Color? color)
    {
        try
        {
            if (System.Windows.Media.ColorConverter.ConvertFromString(input) is System.Windows.Media.Color c)
            {
                color = c;
                return true;
            }
        }
        catch (Exception)
        { }
        color = null;
        return false;
    }

    public static string ToRgbHexString(this System.Windows.Media.Color color)
        => $"#{color.R:x2}{color.G:x2}{color.B:x2}";


    /// <summary>
    /// Create a <see cref="System.Windows.Media.Color"/> from an array of 4 bytes representing RGBW. The result will be visually similar to an RGBW LED set to the given values.
    /// </summary>
    public static System.Windows.Media.Color ColorFromRGBW(int[] rgbw)
    {
        if (rgbw.Length != 4)
        {
            throw new ArgumentException("The byte array must contain exactly 4 elements.", nameof(rgbw));
        }
        byte newR = (byte)Math.Min(255, rgbw[0] + rgbw[3]);
        byte newG = (byte)Math.Min(255, rgbw[1] + rgbw[3]);
        byte newB = (byte)Math.Min(255, rgbw[2] + rgbw[3]);

        return System.Windows.Media.Color.FromRgb(newR, newG, newB);
    }

    public static string? FileFromDialog(Uri basePath, string? startPath, string filters, string prompt, bool save)
    {
        string absStartPath = startPath.MakePathAbsolute(basePath);
        string? absStartDir = Path.GetDirectoryName(absStartPath);
        string initDir, defaultFilename;
        if (startPath is not null && Directory.Exists(absStartDir))
        {
            initDir = absStartDir;
            defaultFilename = Path.GetFileName(absStartPath);
        }
        else
        {
            initDir = basePath.LocalPath;
            defaultFilename = "";
        }
        using CommonFileDialog dlg = save ?
            new CommonSaveFileDialog()
            {
                Title = prompt,
                AddToMostRecentlyUsedList = true,
                ShowPlacesList = true,
                DefaultFileName = defaultFilename,
                InitialDirectory = initDir,

            }
        : 
            new CommonOpenFileDialog()
            {
                Title = prompt,
                IsFolderPicker = false,
                AddToMostRecentlyUsedList = true,
                ShowPlacesList = true,
                DefaultFileName = defaultFilename,
                InitialDirectory = initDir,

            };
        {
            string[] filter = filters.Split('|');
            dlg.Filters.Add(new CommonFileDialogFilter(filter[0], filter[1]));
            CommonFileDialogResult result = dlg.ShowDialog();
            if (result == CommonFileDialogResult.Ok)
            {
                return dlg.FileName;
            }
        }
        return startPath;
    }

    public static void WaitForServices(ImmutableList<string> services, TimeSpan serviceRunTimeout, ILogger logger)
    {
        if (services.IsEmpty)
        {
            logger.LogInformation("Configuration does not contain any services to wait for, so no need to wait");
        }
        foreach (string service in services)
        {
            ServiceController? sc = null;
            ServiceControllerStatus? status = null;
            try
            {
                sc = new ServiceController(service);
                status = sc.Status;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Exception while trying to find service {service}, so can't wait on it", service);
            }
            if (status is not null && sc is not null)
            {
                if (status.Value == ServiceControllerStatus.Running)
                {
                    if (logger.IsEnabled(LogLevel.Information))
                    {
                        logger.LogInformation("Service {service} is running, so no need to wait", service);
                    }
                }
                else
                {
                    if (logger.IsEnabled(LogLevel.Information))
                    {
                        logger.LogInformation("Service {service} is {state}, so waiting for it now", service, status.Value);
                    }
                    try
                    {
                        sc.WaitForStatus(ServiceControllerStatus.Running, serviceRunTimeout);
                        if (logger.IsEnabled(LogLevel.Information))
                        {
                            logger.LogInformation("Continuing now that service {service} is running", service);
                        }
                    }
                    catch (System.ServiceProcess.TimeoutException)
                    {
                        logger.LogError("Continuing after giving up waiting for {service} to start running", service);
                    }
                }
            }
        }
    }

    public static IDispatcher WindowsDispatcher { get; } = new DefaultWindowsDispatcher();

    private class DefaultWindowsDispatcher : IDispatcher
    {
        private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

        bool IDispatcher.CheckAccess()
            => _dispatcher.CheckAccess();

        void IDispatcher.BeginInvoke(Delegate method, params object[] args)
            => _ = _dispatcher.BeginInvoke(method, DispatcherPriority.DataBind, args);
    }
}
