using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;

namespace MirrorHub;

/// <summary>A newer version found on GitHub.</summary>
public sealed record UpdateFound(string Version, string PageUrl);

/// <summary>
/// New versions come from the GitHub releases. The Windows installer and portable zip (Velopack) download and
/// install them by themselves; elsewhere (Linux, a build from source) MirrorHub only says that one is out.
/// </summary>
public interface IUpdater
{
    /// <summary>True when this copy downloads and installs updates by itself.</summary>
    bool CanInstall { get; }

    /// <summary>How this copy runs, for Settings and the log ("installed", "portable", ...).</summary>
    string Kind { get; }

    /// <summary>The version downloaded and waiting for a restart, if any.</summary>
    string? ReadyVersion { get; }

    /// <summary>Looks for a newer version; when <see cref="CanInstall"/> it also downloads it (progress 0-100).</summary>
    Task<UpdateFound?> CheckAsync(Action<int>? progress, CancellationToken ct);

    /// <summary>Installs the downloaded version once this process has exited, then starts it with these arguments.</summary>
    void InstallOnExit(string[] restartArgs);
}

static class Updates
{
    public const string RepoUrl = "https://github.com/MaRCoilBRaZ/MirrorHub";
    public const string ReleasesUrl = RepoUrl + "/releases";
    const string LatestApiUrl = "https://api.github.com/repos/MaRCoilBRaZ/MirrorHub/releases/latest";

    public static string ReleaseUrl(string version) => $"{ReleasesUrl}/tag/v{version}";

    public static string CurrentVersion { get; } =
        typeof(Updates).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    static IUpdater? _current;
    public static IUpdater Current => _current ??= Os.CreateUpdater();

    /// <summary>
    /// Asks GitHub for the latest release (pre-releases excluded) and returns it if it is newer than this copy.
    /// One anonymous request: GitHub allows 60 an hour, MirrorHub makes one at start and one a day.
    /// </summary>
    public static async Task<UpdateFound?> LatestOnGitHubAsync(CancellationToken ct)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("MirrorHub", CurrentVersion));
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        using var response = await http.GetAsync(LatestApiUrl, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;   // no release yet
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var tag = doc.RootElement.GetProperty("tag_name").GetString();
        if (!TryParse(tag, out var latest) || !TryParse(CurrentVersion, out var mine) || latest <= mine) return null;
        var page = doc.RootElement.TryGetProperty("html_url", out var url) ? url.GetString() : null;
        return new UpdateFound(latest.ToString(3), page ?? ReleasesUrl);
    }

    /// <summary>"v1.2.3" or "1.2.3" → 1.2.3 (always three parts, so 1.2.3 equals 1.2.3.0).</summary>
    static bool TryParse(string? s, out Version version)
    {
        version = new Version(0, 0, 0);
        if (string.IsNullOrWhiteSpace(s) || !Version.TryParse(s.Trim().TrimStart('v', 'V'), out var v)) return false;
        version = new Version(v.Major, v.Minor, Math.Max(v.Build, 0));
        return true;
    }
}

/// <summary>Notice only: tells that a newer release is out and links to its page.</summary>
sealed class GitHubReleaseNotice(string kind) : IUpdater
{
    public bool CanInstall => false;
    public string Kind => kind;
    public string? ReadyVersion => null;

    public Task<UpdateFound?> CheckAsync(Action<int>? progress, CancellationToken ct) => Updates.LatestOnGitHubAsync(ct);

    public void InstallOnExit(string[] restartArgs) => throw new NotSupportedException("This copy cannot install updates.");
}
