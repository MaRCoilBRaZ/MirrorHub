using Avalonia.Interactivity;
using Avalonia.Threading;

namespace MirrorHub;

/// <summary>
/// Updates: a check on GitHub at start and once a day; the installed / portable Windows copy downloads the new
/// version in the background and installs it on "Restart to update" (or at its next start), elsewhere MirrorHub
/// only says that a new version is out and links to its page.
/// </summary>
public partial class MainWindow
{
    readonly IUpdater _updater = Updates.Current;
    readonly DispatcherTimer _updateTimer = new() { Interval = TimeSpan.FromHours(24) };
    readonly CancellationTokenSource _updateCts = new();
    UpdateFound? _update;            // newest version found on GitHub
    string? _readyVersion;           // downloaded, installed on restart (installed / portable Windows copy)
    string? _updateStatus;           // shown in Settings → Updates
    string? _updateAnnounced;        // version already announced in the log and with a notification
    bool _updateChecking;

    void InitUpdates()
    {
        UpdateVersionText.Text = $"MirrorHub {Updates.CurrentVersion} · {_updater.Kind}";
        UpdateHint.Text = _updater.CanInstall
            ? "New versions come from the MirrorHub releases on GitHub. They download in the background (only the changed files " +
              "when possible) and are installed when MirrorHub restarts. Your settings are kept."
            : OperatingSystem.IsWindows()
                ? "This copy was not set up with the MirrorHub installer or portable zip, so it cannot update itself: " +
                  "MirrorHub tells you when a new version is out."
                : "MirrorHub tells you when a new version is out; download it from the release page.";
        LogQuiet($"MirrorHub {Updates.CurrentVersion} ({_updater.Kind})" +
                 (_settings.CheckForUpdates ? "" : " · automatic update check off"));

        _readyVersion = _updater.CanInstall ? _updater.ReadyVersion : null;
        _updateTimer.Tick += (_, _) =>
        {
            if (_settings.CheckForUpdates) _ = CheckForUpdatesAsync(manual: false);
        };
        _updateTimer.Start();
        // Not right at start: the first seconds belong to the devices and the receiver.
        if (_settings.CheckForUpdates)
            DispatcherTimer.RunOnce(() => _ = CheckForUpdatesAsync(manual: false), TimeSpan.FromSeconds(15));
        UpdateUpdateUi();
    }

    async Task CheckForUpdatesAsync(bool manual)
    {
        if (_updateChecking || _exiting) return;
        _updateChecking = true;
        _updateStatus = "Checking for updates…";
        UpdateUpdateUi();
        var lastPercent = -1;
        try
        {
            var found = await _updater.CheckAsync(p => Dispatcher.UIThread.Post(() =>
            {
                if (p == lastPercent || _exiting) return;
                lastPercent = p;
                _updateStatus = $"Downloading the new version… {p}%";
                UpdateUpdateUi();
            }), _updateCts.Token);

            _update = found;
            if (_updater.CanInstall) _readyVersion = _updater.ReadyVersion;
            _updateStatus = found == null
                ? $"MirrorHub is up to date (checked at {DateTime.Now:HH:mm})."
                : _updater.CanInstall
                    ? $"MirrorHub {found.Version} is ready: it is installed when MirrorHub restarts."
                    : $"MirrorHub {found.Version} is available.";
            if (found != null) AnnounceUpdate(found);
            else if (manual) LogQuiet("Updates: MirrorHub is up to date.");
        }
        catch (OperationCanceledException) when (_exiting) { }
        catch (Exception ex)
        {
            // Offline or GitHub unreachable is normal for a background check: shown in Settings, no warning dot.
            _updateStatus = "No answer about updates: " + (ex is HttpRequestException ? "GitHub could not be reached." : ex.Message);
            LogQuiet("Updates: " + _updateStatus);
        }
        finally
        {
            _updateChecking = false;
            if (!_exiting) UpdateUpdateUi();
        }
    }

    void AnnounceUpdate(UpdateFound found)
    {
        if (_updateAnnounced == found.Version) return;
        _updateAnnounced = found.Version;
        if (_updater.CanInstall)
        {
            Log($"Updates: MirrorHub {found.Version} downloaded. Click \"Restart to update\", or it is installed the next time MirrorHub starts.");
            Notify(_settings.Notify.UpdateReady, $"MirrorHub {found.Version} is ready",
                "Click \"Restart to update\" in MirrorHub, or it is installed the next time MirrorHub starts.", ShowFromTray);
        }
        else
        {
            Log($"Updates: MirrorHub {found.Version} is available: {found.PageUrl}");
            Notify(_settings.Notify.UpdateReady, $"MirrorHub {found.Version} is available",
                "Click to open the download page.", () => OpenFile(found.PageUrl));
        }
    }

    void UpdateUpdateUi()
    {
        var available = _updater.CanInstall ? null : _update;
        UpdateCard.IsVisible = _readyVersion != null || available != null;
        UpdateCardTitle.Text = _readyVersion != null ? "Update ready" : "Update available";
        UpdateCardText.Text = $"MirrorHub {_readyVersion ?? available?.Version}";
        var action = _readyVersion != null ? "Restart to update" : "Download…";
        UpdateCardBtn.Content = action;
        UpdateActionBtn.Content = action;
        UpdateActionBtn.IsVisible = UpdateCard.IsVisible;
        CheckUpdatesBtn.IsEnabled = !_updateChecking;
        UpdateStatusText.Text = _updateStatus ?? "";
        UpdateStatusText.IsVisible = _updateStatus != null;
        InvalidateTray();
    }

    /// <summary>Tray menu entry for a downloaded or available version, if any.</summary>
    TrayItem? UpdateTrayItem() =>
        _readyVersion != null ? new TrayItem($"Restart to update (v{_readyVersion})", () => _ = RestartToUpdateAsync())
        : !_updater.CanInstall && _update is { } u ? new TrayItem($"Download MirrorHub {u.Version}…", () => OpenFile(u.PageUrl))
        : null;

    /// <summary>Closes MirrorHub, installs the downloaded version and opens it again as it is now.</summary>
    async Task RestartToUpdateAsync()
    {
        if (_readyVersion is not { } version || _exiting) return;
        var stops = new List<string>();
        if (_sessions.Count > 0) stops.Add("Android mirroring");
        if (CameraRunning) stops.Add("the phone camera");
        if (_air.Any(r => r.Client != null)) stops.Add("iPhone/iPad mirroring");
        if (stops.Count > 0 && !await MessageDialog.ShowAsync(this,
                $"MirrorHub closes for a few seconds to install version {version}, then opens again by itself.\n\n" +
                $"This stops {string.Join(" and ", stops)}. The AirPlay receiver starts again by itself.\n\n" +
                "Restart and update now?",
                "MirrorHub", yesNo: true))
            return;
        try { _updater.InstallOnExit(RestartArgs()); }
        catch (Exception ex)
        {
            Log("The update could not start: " + ex.Message);
            return;
        }
        // Straight to the file: the window's log is not written any more once MirrorHub is closing.
        LogFile.Append($"{DateTime.Now:HH:mm:ss}  Installing MirrorHub {version}: MirrorHub closes and opens again by itself.\n");
        ExitApp();
    }

    void StopUpdates()
    {
        _updateTimer.Stop();
        _updateCts.Cancel();
    }

    void UpdateAction_Click(object? sender, RoutedEventArgs e)
    {
        if (_readyVersion != null) _ = RestartToUpdateAsync();
        else if (_update != null) OpenFile(_update.PageUrl);
    }

    void CheckUpdates_Click(object? sender, RoutedEventArgs e) => _ = CheckForUpdatesAsync(manual: true);

    void AutoUpdate_Click(object? sender, RoutedEventArgs e)
    {
        SaveSettings();
        if (_settings.CheckForUpdates && _update == null) _ = CheckForUpdatesAsync(manual: false);
    }

    void ReleaseNotes_Click(object? sender, RoutedEventArgs e) => OpenFile(_update?.PageUrl ?? Updates.ReleasesUrl);
}
