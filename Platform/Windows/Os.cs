using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Microsoft.Win32;
using Velopack;

namespace MirrorHub;

/// <summary>Windows-specific platform integration.</summary>
static class Os
{
    public static string Name => "Windows";
    public static string Exe(string name) => name + ".exe";
    public static string StartAtLoginLabel => "Start MirrorHub when Windows starts";
    public static string ConfigDir => Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    public static bool HasFirewallSetup => true;
    public static string SettingsPathHint => @"%AppData%\MirrorHub\settings.json";
    public static string AirPlayAdvancedHint =>
        "Renderer \"auto\" works everywhere; d3d12videosink can be smoother on recent graphics cards. " +
        "Guest Wi-Fi networks that keep devices apart (client isolation) do not work. " +
        "With no PIN set, on a Public network (café, hotel…) the receiver asks for an automatic PIN, shown in the status. " +
        "Changing a value here turns the quality into \"Custom\".";

    public static IReadOnlyList<string> HwDecoders { get; } = ["auto", "d3d11va", "disabled"];
    public static IReadOnlyList<string> AirPlaySinks { get; } = ["auto", "d3d11videosink", "d3d12videosink"];

    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RunValueName = "MirrorHub";

    public static void ApplyAutostart(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled) key.SetValue(RunValueName, $"\"{Environment.ProcessPath}\" {Startup.AutostartArg}");
        else key.DeleteValue(RunValueName, throwOnMissingValue: false);
    }

    // ---------- installer and updates (Velopack) ----------

    /// <summary>Velopack setup for Main, which then calls Run() first thing.</summary>
    public static VelopackApp ConfigureInstallerEvents(VelopackApp app) =>
        app
            // A second launch (Start menu, --command) must not restart the running instance to install an update:
            // Program installs a downloaded one only when it is the first instance (InstallPendingUpdate).
            .SetAutoApplyOnStartup(false)
            .OnBeforeUninstallFastCallback(_ => RemoveAutostartOf(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory))!));

    public static IUpdater CreateUpdater() =>
        (IUpdater?)VelopackUpdater.TryCreate() ?? new GitHubReleaseNotice("not installed");

    public static bool InstallPendingUpdate(string[] args) =>
        Updates.Current is VelopackUpdater v && v.InstallPendingAtStartup(args);

    // Uninstall: "Start with Windows" would otherwise run a program that is gone at every logon.
    static void RemoveAutostartOf(string installDir)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (key?.GetValue(RunValueName) is string cmd && cmd.Contains(installDir, StringComparison.OrdinalIgnoreCase))
                key.DeleteValue(RunValueName, throwOnMissingValue: false);
        }
        catch { }
    }

    public static void OpenFolder(string path, Action<string>? log = null) =>
        Process.Start("explorer.exe", path)?.Dispose();

    public static void OpenFile(string path, Action<string>? log = null) =>
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();

    public static string? FindWinGetScrcpy()
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                "Microsoft", "WinGet", "Packages");
        if (!Directory.Exists(root)) return null;
        foreach (var d in Directory.EnumerateDirectories(root, "Genymobile.scrcpy*"))
        {
            var f = Directory.EnumerateFiles(d, "scrcpy.exe", SearchOption.AllDirectories).FirstOrDefault();
            if (f != null) return f;
        }
        return null;
    }

    public static ITray CreateTray(Func<IReadOnlyList<TrayItem>> buildMenu, Action<string> log) => new WinFormsTray(buildMenu);

    public static IGlobalHotkeys CreateHotkeys() => new WinHotkeys();

    public static IDisposable? RegisterShutdownSignals(Action onShutdown) => null;

    public static string? NoUsbPermissionHint(string serial) => null;

    public static IDisposable? TryAcquireInstanceLock(bool waitForRestart)
    {
        var mutex = new Mutex(true, @"Local\MirrorHub.SingleInstance", out var isFirst);
        if (!isFirst && waitForRestart)
        {
            try { isFirst = mutex.WaitOne(TimeSpan.FromSeconds(20)); }
            catch (AbandonedMutexException) { isFirst = true; }
        }
        if (isFirst) return mutex;
        mutex.Dispose();
        return null;
    }

    // ---------- Windows shutdown ----------

    [DllImport("kernel32.dll")]
    static extern uint GetErrorMode();

    [DllImport("kernel32.dll")]
    static extern uint SetErrorMode(uint mode);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool SetProcessShutdownParameters(uint level, uint flags);

    [DllImport("user32.dll")]
    static extern int GetSystemMetrics(int index);

    const uint SEM_FAILCRITICALERRORS = 0x1;
    const uint FirstShutdownLevel = 0x3FF;   // top of the range for applications to close first (default 0x280)
    const int SM_SHUTTINGDOWN = 0x2000;

    /// <summary>Keeps MirrorHub and the tools it starts from holding up a Windows shutdown.</summary>
    public static void PrepareForWindowsShutdown()
    {
        // adb runs every 2 seconds. Started while Windows shuts down it can fail with 0xc0000142, and the error box
        // waits for an OK that nobody gives. Child processes inherit this mode: they just exit with the error code.
        SetErrorMode(GetErrorMode() | SEM_FAILCRITICALERRORS);
        // Close before the other applications, so that adb is no longer started while they are closing.
        SetProcessShutdownParameters(FirstShutdownLevel, 0);
    }

    /// <summary>True while Windows is shutting down, restarting or signing out.</summary>
    public static bool SessionEnding => GetSystemMetrics(SM_SHUTTINGDOWN) != 0;

    // ---------- job object for child processes ----------

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr CreateJobObject(IntPtr attributes, string? name);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool SetInformationJobObject(IntPtr job, int infoClass, ref ExtendedLimitInformation info, int length);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

    const int JobObjectExtendedLimitInformation = 9;
    const uint JOB_OBJECT_LIMIT_BREAKAWAY_OK = 0x800;
    const uint JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE = 0x2000;

    [StructLayout(LayoutKind.Sequential)]
    struct BasicLimitInformation
    {
        public long PerProcessUserTimeLimit, PerJobUserTimeLimit;
        public uint LimitFlags;
        public UIntPtr MinimumWorkingSetSize, MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public UIntPtr Affinity;
        public uint PriorityClass, SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct ExtendedLimitInformation
    {
        public BasicLimitInformation Basic;
        public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount;
        public ulong ReadTransferCount, WriteTransferCount, OtherTransferCount;
        public UIntPtr ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemoryUsed, PeakJobMemoryUsed;
    }

    // The handle is never closed by code: the OS closes it when MirrorHub's process ends.
    static readonly IntPtr Job = CreateJob();

    static IntPtr CreateJob()
    {
        var job = CreateJobObject(IntPtr.Zero, null);
        if (job == IntPtr.Zero) return IntPtr.Zero;
        var info = new ExtendedLimitInformation
        {
            // BREAKAWAY_OK: a tool that explicitly asks to outlive us still can, instead of failing to start.
            Basic = { LimitFlags = JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE | JOB_OBJECT_LIMIT_BREAKAWAY_OK },
        };
        SetInformationJobObject(job, JobObjectExtendedLimitInformation, ref info, Marshal.SizeOf<ExtendedLimitInformation>());
        return job;
    }

    /// <summary>Ties a just-started process (and the processes it starts from now on) to MirrorHub's lifetime.</summary>
    public static void TrackChild(Process p)
    {
        if (Job == IntPtr.Zero) return;
        try { AssignProcessToJobObject(Job, p.Handle); } catch { }
    }

    public static void KillChildren() { }

    // ---------- UxPlay & AirPlay network / firewall preflight ----------

    public static void ConfigureUxPlayEnv(Dictionary<string, string> env, string receiverDir) =>
        env["HOME"] = receiverDir;

    public static IEnumerable<string> UxPlayExtraArgs(int slot, string receiverDir, bool hasValidPin) => [];

    public static (Version Version, string Text)? GetUxPlayVersion() => null;

    static string Q(string s) => "'" + s.Replace("'", "''") + "'";

    // Firewall profile bits (NET_FW_PROFILE_TYPE2).
    const int FwDomain = 1, FwPrivate = 2, FwPublic = 4;

    // Network settings are never changed: the receiver only needs our firewall rule, covering the type
    // (Public/Private/Domain) of every network the iPhone can be on. Rules made by older versions cover Private only.
    // The check uses the Windows APIs directly (tens of ms); the PowerShell cmdlets took 4-8 s per start.
    public static Task<UxPlay.Preflight> CheckAirPlayNetworkAsync() => Task.Run(() =>
    {
        try
        {
            var nets = ConnectedNetworks();
            var needed = nets.Aggregate(0, (p, n) => p | n.Category switch
            {
                "Public" => FwPublic, "Private" => FwPrivate, "DomainAuthenticated" => FwDomain, _ => 0,
            });
            var (allowed, block) = UxPlayFirewallRules();
            var ok = block == 0 && (needed == 0 ? allowed != 0 : (allowed & needed) == needed);
            return new UxPlay.Preflight(ok, string.Join("; ", nets.Select(n => $"{n.Alias}: {n.Category}")),
                                        nets.Count == 0 ? null : (needed & FwPublic) != 0);
        }
        catch (Exception ex) { return new UxPlay.Preflight(true, "unknown (" + ex.Message + ")", null); }
    });

    static readonly Guid NetworkListManagerClsid = new("DCB00C01-570F-4A9B-8D69-199FDBA5723B");

    /// <summary>
    /// Category (Public/Private/DomainAuthenticated) of the adapters with an IPv4 default gateway, by adapter
    /// name ("Wi-Fi"), as Get-NetIPConfiguration did: VPN adapters such as Tailscale have no gateway and are
    /// left out: the iPhone finds the receiver on the local network.
    /// </summary>
    static List<(string Alias, string Category)> ConnectedNetworks()
    {
        var withGateway = new Dictionary<Guid, string>();
        foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (n.OperationalStatus != OperationalStatus.Up || !Guid.TryParse(n.Id, out var id)) continue;
            if (n.GetIPProperties().GatewayAddresses.Any(g =>
                    g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)))
                withGateway[id] = n.Name;
        }

        var result = new List<(string Alias, string Category)>();
        dynamic nlm = Activator.CreateInstance(Type.GetTypeFromCLSID(NetworkListManagerClsid, throwOnError: true)!)!;
        try
        {
            foreach (dynamic c in nlm.GetNetworkConnections())
            {
                // GetAdapterId returns a GUID, which late binding (IDispatch) cannot pass: typed interface.
                var adapter = ((INetworkConnection)c).GetAdapterId();
                if (!withGateway.TryGetValue(adapter, out var alias) || result.Any(r => r.Alias == alias)) continue;
                int category = c.GetNetwork().GetCategory();
                result.Add((alias, category switch
                {
                    0 => "Public", 1 => "Private", 2 => "DomainAuthenticated", _ => category.ToString(),
                }));
            }
        }
        finally { Marshal.FinalReleaseComObject(nlm); }
        return result;
    }

    /// <summary>
    /// Enabled firewall rules for uxplay.exe: the network types (profile bits) our Allow rule covers,
    /// and the Block rules (e.g. made by Windows when its own "allow access" prompt was dismissed).
    /// </summary>
    static (int AllowedProfiles, int Block) UxPlayFirewallRules()
    {
        if (Tools.UxPlay == null) return (0, 0);
        var exe = Path.GetFullPath(Tools.UxPlay);
        int allowed = 0, block = 0;
        dynamic fw = Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FwPolicy2", throwOnError: true)!)!;
        try
        {
            foreach (dynamic r in fw.Rules)
            {
                string? app = r.ApplicationName;
                if (string.IsNullOrEmpty(app) || !(bool)r.Enabled) continue;
                if (!string.Equals(Environment.ExpandEnvironmentVariables(app), exe, StringComparison.OrdinalIgnoreCase)) continue;
                if ((int)r.Action == 1) { if ((string)r.Name == UxPlay.FirewallRule) allowed |= (int)r.Profiles; }   // 1 = allow
                else block++;
            }
        }
        finally { Marshal.FinalReleaseComObject(fw); }
        return (allowed, block);
    }

    // Only the vtable slots before GetAdapterId matter: the placeholders are never called.
    [ComImport, Guid("DCB00005-570F-4A9B-8D69-199FDBA5723B"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    interface INetworkConnection
    {
        void GetNetwork();
        void IsConnectedToInternet();
        void IsConnected();
        void GetConnectivity();
        void GetConnectionId();
        Guid GetAdapterId();
    }

    /// <summary>
    /// One administrator prompt: replaces the rules for uxplay.exe (Block rules made by Windows win over any Allow
    /// rule) with our Allow rule for every network type. Nothing else is changed, the network type included.
    /// </summary>
    public static async Task<bool> AllowAirPlayInFirewallAsync()
    {
        var exe = Q(Tools.UxPlay!);
        var cmd = $"Get-NetFirewallApplicationFilter -Program {exe} -ErrorAction SilentlyContinue | Get-NetFirewallRule | Remove-NetFirewallRule; " +
                  $"Remove-NetFirewallRule -DisplayName {Q(UxPlay.FirewallRule)} -ErrorAction SilentlyContinue; " +
                  $"New-NetFirewallRule -DisplayName {Q(UxPlay.FirewallRule)} -Direction Inbound -Action Allow " +
                  $"-Profile Any -Program {exe} | Out-Null";
        var psi = new ProcessStartInfo("powershell.exe") { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden };
        psi.ArgumentList.Add("-NoProfile");
        psi.ArgumentList.Add("-Command");
        psi.ArgumentList.Add(cmd);
        try
        {
            using var p = Process.Start(psi)!;
            await p.WaitForExitAsync();
            return true;
        }
        catch (System.ComponentModel.Win32Exception) { return false; }   // UAC prompt declined
    }

    public static async Task<UxPlay.Preflight> RunAirPlayPreflightAsync(
        Window owner,
        bool interactive,
        Action<string> log,
        Action<string, (string Label, Action Action)[]> showProblem,
        Action hideProblem,
        Func<bool> canClearProblem)
    {
        var pf = await UxPlay.CheckAsync();
        log("Networks: " + (pf.Networks.Length > 0 ? pf.Networks : "none") +
            (pf.FirewallOk ? " · firewall OK" : " · firewall rule missing, blocked or not covering this network"));

        if (interactive && !pf.FirewallOk)
        {
            const string msg = "So that the iPhone/iPad can find this PC, the Windows firewall must let the AirPlay receiver through.\n\n" +
                               "Allow it now? Windows will ask for administrator permission. " +
                               "Only the receiver is allowed: your network settings stay as they are.";
            if (await MessageDialog.ShowAsync(owner, msg, "MirrorHub", yesNo: true))
            {
                if (await UxPlay.AllowInFirewallAsync()) pf = await UxPlay.CheckAsync();
                else log("Administrator permission not given: firewall unchanged.");
            }
        }

        if (!pf.FirewallOk)
            showProblem("The Windows firewall does not let the receiver through on this network: the iPhone may not see this PC.",
                        [("Allow in firewall (administrator)", () => _ = RunAirPlayPreflightAsync(owner, true, log, showProblem, hideProblem, canClearProblem))]);
        else if (canClearProblem())
            hideProblem();
        return pf;
    }

    public static (string Status, string Problem)? DiagnoseAirPlayFailure(IReadOnlyList<string> earlyLines, IReadOnlyCollection<string> tail)
    {
        // 0xC000001D = STATUS_ILLEGAL_INSTRUCTION: the build uses CPU instructions this PC lacks.
        // Changing the renderer cannot help.
        if (tail.Any(l => l.Contains("exited (code -1073741795)")))
        {
            return ("The receiver is not compatible with this PC's processor",
                    "The AirPlay receiver crashed because it uses processor instructions this PC does not support.\n\n" +
                    "Download the latest MirrorHub version. If it still happens, click \"Copy log\" and send it to the developer.");
        }
        return null;
    }

    // ---------- AirPlay renderer window retitling ----------

    [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SetWindowText(IntPtr hWnd, string text);
    delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    public static async Task RetitleAirWindowAsync(Func<int?> getPid, string title, Func<bool> shouldContinue)
    {
        for (var i = 0; i < 40 && shouldContinue(); i++)
        {
            await Task.Delay(500);
            if (getPid() is not { } pid) continue;
            var found = false;
            EnumWindows((h, _) =>
            {
                if (GetWindowThreadProcessId(h, out var p) != 0 && p == pid && IsWindowVisible(h))
                {
                    SetWindowText(h, title);
                    found = true;
                }
                return true;
            }, IntPtr.Zero);
            if (found) return;
        }
    }
}
