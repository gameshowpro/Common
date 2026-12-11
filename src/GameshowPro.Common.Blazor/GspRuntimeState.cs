namespace GameshowPro.Common.Blazor;

/// <summary>
/// The facts only the running app knows, in one injected place that the header, the footer and the About dialog read:
/// the host name, the platform, the connection state and any extra About rows. The app sets them as it learns them; the
/// components re-render. It also carries the request that opens the About dialog, so the header's version pill and the
/// footer need no wiring.
/// </summary>
public sealed class GspRuntimeState
{
    private string? _hostName;
    private string? _platform;
    private RemoteServiceStates? _connection;
    private string? _connectionTitle;
    private string? _connectionDetail;
    private ServiceState? _serviceState;
    private readonly List<GspAboutRow> _aboutRows = [];

    /// <summary>Raised on the caller's thread after any value changes; components re-render on it.</summary>
    public event Action? Changed;

    /// <summary>Raised by <see cref="RequestAbout"/>; <c>GspAboutDialog</c> opens on it.</summary>
    public event Action? AboutRequested;

    /// <summary>
    /// Raised after the About dialog closes. The argument is true when the dialog had been opened as a notice by
    /// <see cref="RequestAboutNotice"/>, false when someone opened it deliberately.
    /// </summary>
    public event Action<bool>? AboutClosed;

    /// <summary>Raised by <see cref="RequestAboutNotice"/>; <c>GspAboutDialog</c> opens as a notice on it.</summary>
    internal event Action<TimeSpan>? AboutNoticeRequested;

    /// <summary>Raised by <see cref="ReleaseAboutLock"/>; <c>GspAboutDialog</c> ends the lock on it.</summary>
    internal event Action? AboutLockReleased;

    /// <summary>The server's host name, shown in the header (right) and the About table. <c>null</c> hides it.</summary>
    public string? HostName { get => _hostName; set => Set(ref _hostName, value); }

    /// <summary>The platform, for example <c>Windows</c> or <c>ESP32</c>; shown before the version in the header pill and in the About table.</summary>
    public string? Platform { get => _platform; set => Set(ref _platform, value); }

    /// <summary>
    /// The connection to the service, shown as a pill in the header: <see cref="RemoteServiceStates.Connected"/> reads "Connected"
    /// (ok), <see cref="RemoteServiceStates.Warning"/> "Reconnecting" (warn), <see cref="RemoteServiceStates.Disconnected"/>
    /// "Disconnected" (bad). <c>null</c> (not reported) shows no pill. While it is anything but Connected, <c>GspAppShell</c>
    /// covers the page with the reconnect overlay.
    /// </summary>
    public RemoteServiceStates? Connection { get => _connection; set => Set(ref _connection, value); }

    /// <summary>Optional title for the shell's reconnect overlay; null uses the overlay's product-based title.</summary>
    public string? ConnectionTitle { get => _connectionTitle; set => Set(ref _connectionTitle, value); }

    /// <summary>Optional detail line for the shell's reconnect overlay, such as the retry attempt.</summary>
    public string? ConnectionDetail { get => _connectionDetail; set => Set(ref _connectionDetail, value); }

    /// <summary>The app's service-state tree, shown inside the shell's reconnect overlay so the operator sees what is wrong. Optional.</summary>
    public ServiceState? ServiceState { get => _serviceState; set => Set(ref _serviceState, value); }

    /// <summary>Extra rows for the About table, after the standard ones.</summary>
    public IReadOnlyList<GspAboutRow> AboutRows => _aboutRows;

    /// <summary>True once a <c>GspAboutDialog</c> is on the page; the header pill and the footer link only act then.</summary>
    public bool AboutAvailable { get; private set; }

    /// <summary>True while the About dialog is open, however it was opened.</summary>
    public bool AboutOpen { get; private set; }

    /// <summary>Adds or replaces an extra About row.</summary>
    public void SetAboutRow(string label, string value)
    {
        int i = _aboutRows.FindIndex(r => r.Label == label);
        GspAboutRow row = new(label, value);
        if (i >= 0)
        {
            if (_aboutRows[i] == row)
            {
                return;
            }
            _aboutRows[i] = row;
        }
        else
        {
            _aboutRows.Add(row);
        }
        Changed?.Invoke();
    }

    /// <summary>Opens the About dialog, if one is on the page.</summary>
    public void RequestAbout() => AboutRequested?.Invoke();

    /// <summary>
    /// Opens the About dialog by itself as a notice (the app's <c>GspAppShell.AboutNotice</c> content is shown under the
    /// brand) and locks its dismiss button for <paramref name="lockFor"/>: the button reads "OK" with the seconds left,
    /// and Escape and a click on the backdrop do nothing until the time has passed or <see cref="ReleaseAboutLock"/> is
    /// called. If the dialog is already open, it becomes a locked notice in place. Does nothing if no About dialog is on the
    /// page. A zero or negative <paramref name="lockFor"/> opens the notice unlocked.
    /// </summary>
    public void RequestAboutNotice(TimeSpan lockFor) => AboutNoticeRequested?.Invoke(lockFor);

    /// <summary>Ends the lock set by <see cref="RequestAboutNotice"/> early; the dialog can then be dismissed. Does nothing if it is not locked.</summary>
    public void ReleaseAboutLock() => AboutLockReleased?.Invoke();

    internal void SetAboutOpen(bool open, bool wasNotice)
    {
        if (AboutOpen == open)
        {
            return;
        }
        AboutOpen = open;
        if (!open)
        {
            AboutClosed?.Invoke(wasNotice);
        }
    }

    internal void SetAboutAvailable(bool available)
    {
        if (AboutAvailable != available)
        {
            AboutAvailable = available;
            Changed?.Invoke();
        }
    }

    private void Set<T>(ref T field, T value)
    {
        if (!EqualityComparer<T>.Default.Equals(field, value))
        {
            field = value;
            Changed?.Invoke();
        }
    }
}
