using System.IO;
using Velopack;
using Velopack.Sources;

namespace MirrorHub;

/// <summary>
/// Updates of the installed or portable Windows copy (Velopack): the new version is downloaded in the background
/// (only the changed files when possible) and installed when MirrorHub restarts. Only the "current" folder is
/// replaced, so the path of tools\uxplay\bin\uxplay.exe, and with it the firewall rule, stays the same.
/// </summary>
sealed class VelopackUpdater : IUpdater
{
    readonly UpdateManager _um;

    VelopackUpdater(UpdateManager um) => _um = um;

    /// <summary>The updater of this copy, or null when Velopack did not install it (e.g. a build from source).</summary>
    public static VelopackUpdater? TryCreate()
    {
        try
        {
            // MIRRORHUB_UPDATE_SOURCE: a folder or URL with a Velopack feed, to try updates without GitHub.
            var source = Environment.GetEnvironmentVariable("MIRRORHUB_UPDATE_SOURCE");
            var um = string.IsNullOrWhiteSpace(source)
                ? new UpdateManager(new GithubSource(Updates.RepoUrl, accessToken: null, prerelease: false))
                : new UpdateManager(source);
            return um.IsInstalled ? new VelopackUpdater(um) : null;
        }
        catch { return null; }
    }

    public bool CanInstall => true;
    public string Kind => _um.IsPortable ? "portable" : "installed";
    public string? ReadyVersion => _um.UpdatePendingRestart?.Version.ToString();

    public async Task<UpdateFound?> CheckAsync(Action<int>? progress, CancellationToken ct)
    {
        var info = await _um.CheckForUpdatesAsync();
        if (info == null) return null;
        var version = info.TargetFullRelease.Version.ToString();
        if (ReadyVersion != version) await _um.DownloadUpdatesAsync(info, p => progress?.Invoke(p), ct);
        return new UpdateFound(version, Updates.ReleaseUrl(version));
    }

    public void InstallOnExit(string[] restartArgs)
    {
        var pending = _um.UpdatePendingRestart ?? throw new InvalidOperationException("No update has been downloaded.");
        _um.WaitExitThenApplyUpdates(pending, silent: false, restart: true, restartArgs);
    }

    /// <summary>
    /// A version downloaded earlier and not installed yet (MirrorHub was closed instead of restarted) is installed
    /// now, before anything starts; MirrorHub then starts again with the same arguments. Only for the first instance:
    /// a second launch must never close a running mirroring session.
    /// </summary>
    public bool InstallPendingAtStartup(string[] args)
    {
        try
        {
            if (_um.UpdatePendingRestart is not { } pending) return false;
            var version = pending.Version.ToString();
            // A failed install starts the old version again: try a version once every 10 minutes, never in a loop.
            var marker = Path.Combine(AppPaths.DataDir, "update-attempt.txt");
            if (File.Exists(marker) && File.ReadAllText(marker).Trim() == version &&
                DateTime.UtcNow - File.GetLastWriteTimeUtc(marker) < TimeSpan.FromMinutes(10))
                return false;
            File.WriteAllText(marker, version);
            LogFile.AppendToLastSession($"{DateTime.Now:HH:mm:ss}  Installing MirrorHub {version} (downloaded earlier), then starting it.\n");
            _um.WaitExitThenApplyUpdates(pending, silent: false, restart: true, args);
            return true;
        }
        catch (Exception ex)
        {
            LogFile.AppendToLastSession($"{DateTime.Now:HH:mm:ss}  Downloaded update not installed: {ex.Message}\n");
            return false;
        }
    }
}
