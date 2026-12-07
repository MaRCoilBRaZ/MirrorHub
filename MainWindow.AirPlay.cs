using System.Net.NetworkInformation;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;

namespace MirrorHub;

/// <summary>
/// "iPhone / iPad" tab: one or more UxPlay AirPlay receivers (one iPhone/iPad each, every one with its
/// own name and window), with checks and readable errors.
/// </summary>
public partial class MainWindow
{
    // Palette keys (App.axaml), so the status follows the light / dark theme.
    const string Gray = "TextMutedBrush";
    const string Orange = "StatusWarningBrush";
    const string Green = "StatusSuccessBrush";
    const string Red = "StatusErrorBrush";

    /// <summary>One running uxplay process.</summary>
    sealed class AirReceiver(int slot, string name)
    {
        public int Slot { get; } = slot;
        public string Name { get; } = name;
        public WatchedProcess? Process;
        public volatile bool Ready;        // the current run printed its "ready" line
        public bool EverReady;             // ... at least once since Start
        public bool VideoBroken;           // UxPlay reported that it cannot build the video pipeline
        public bool Restarting;
        public string? Client;             // name of the connected iPhone/iPad
        public string Key = "";            // UxPlay.SettingsKey it was started with
        public volatile bool PinArt;       // UxPlay is printing the PIN in big ASCII digits (kept out of the log)
        public readonly Queue<string> Tail = new();         // last output lines, shown when something fails
        public readonly List<string> EarlyLines = new();    // first lines before Ready, for early failure diagnosis
    }

    readonly List<AirReceiver> _air = new();
    bool AirRunning => _air.Count > 0;
    bool _airBusy;                  // checks running before the launch
    bool _airTriedFallback;         // renderer already switched to "auto" once
    bool _airAudioOnly;             // the running receivers play sound only (no video window)
    bool _airRecord;
    string _airSink = "auto";
    bool? _airStartNext;            // mode to start once every receiver has stopped (true = audio only)
    string? _airFailedStatus;       // red status shown when nothing is running after a failure
    bool _airSelectAgain;           // restarted for new settings while an iPhone/iPad was connected: it must pick the receiver again
    bool _airPublicNetwork;         // Windows: the last check found a Public network (→ automatic PIN)
    string? _airPin;                // PIN the running receivers ask for (null = none)
    bool _airPinIsAuto;             // ... and it is the automatic one, shown in the status
    Window? _pinWindow;             // big PIN, open while an iPhone/iPad is asking for it

    // When the iPhone asks for the PIN, UxPlay prints "PAIR-PIN-START", the PIN in big ASCII digits
    // (FIGlet "colossal": only these characters) and then the number.
    static readonly Regex PinAskedLine = new(@"MUST NOW ENTER PIN = ""(\d+)""");
    static readonly Regex PinArtLine = new(@"^[ 8dbPYo"".]+$");

    string LogPrefix(AirReceiver r) => _air.Count > 1 || r.Slot > 1 ? $"[AirPlay {r.Slot}] " : "[AirPlay] ";

    string _airStatusColor = Gray;

    void SetAirStatus(string text, string color)
    {
        AirStatus.Text = text;
        _airStatusColor = color;
        AirStatus.SetResource(TextBlock.ForegroundProperty, color);
    }

    /// <summary>Status line(s) from the state of every receiver.</summary>
    void UpdateAirStatus()
    {
        InvalidateTray();
        AirLiveDot.IsVisible = AirRunning;
        AirNamePill.Text = $"AirPlay: {_settings.AirPlayName}";
        if (_air.Count == 0)
        {
            if (_airFailedStatus != null) SetAirStatus(_airFailedStatus, Red);
            else SetAirStatus("Stopped", Gray);
            return;
        }

        string State(AirReceiver r) =>
            r.VideoBroken ? "cannot show video" :
            r.Restarting ? "closed, restarting it…" :
            !r.EverReady ? "starting…" :
            r.Client != null ? (_airAudioOnly ? "audio from " : "mirroring ") + r.Client :
            "free";
        var color = _air.Any(r => r.VideoBroken) ? Red : _air.Any(r => r.Restarting || !r.EverReady) ? Orange : Green;

        // Public network: the receivers ask for the automatic PIN, so show it where the user looks.
        var pinNote = _airPinIsAuto ? $"\nPublic network: the PIN is {_airPin} (the iPhone/iPad asks for it the first time)." : "";

        if (_air.Count == 1 && _air[0].Slot == 1)
        {
            var r = _air[0];
            var text =
                r.VideoBroken ? "The receiver cannot show video" :
                r.Restarting ? "The receiver closed, restarting it…" :
                !r.EverReady ? "Starting…" :
                r.Client != null ? $"{(_airAudioOnly ? "Audio only" : "Mirroring")}: {r.Client}" :
                _airAudioOnly
                    ? (_airSelectAgain ? "New settings applied. " : "") +
                      $"Audio only, ready. On the iPhone/iPad: Control Center → Screen Mirroring → \"{r.Name}\" (all sounds), " +
                      $"or the AirPlay icon in a music/video app → \"{r.Name}\" (best quality)"
                    : _airSelectAgain
                        ? $"New settings applied. On the iPhone/iPad select it again: Control Center → Screen Mirroring → \"{r.Name}\""
                        : $"Ready. On the iPhone/iPad: Control Center → Screen Mirroring → \"{r.Name}\"";
            SetAirStatus(text + (r.Client == null ? pinNote : ""), color);
            return;
        }

        var header = (_airSelectAgain ? "New settings applied: select the receiver again. " : "") + (_airAudioOnly
            ? "Audio only. On each iPhone/iPad: Control Center → Screen Mirroring (or the AirPlay icon in a music app) → a free name:"
            : "On each iPhone/iPad: Control Center → Screen Mirroring → a free name:");
        SetAirStatus(header + "\n" + string.Join("\n", _air.Select(r => $"   •  \"{r.Name}\": {State(r)}")) + pinNote, color);
    }

    void ShowAirProblem(string text, params (string Label, Action Action)[] actions)
    {
        AirProblemText.Text = text;
        AirProblemActions.Children.Clear();
        foreach (var (label, action) in actions)
        {
            var b = new Button { Content = label };
            b.Classes.Add("Secondary");
            b.Click += (_, _) => action();
            AirProblemActions.Children.Add(b);
        }
        AirProblemActions.IsVisible = actions.Length > 0;
        AirProblem.IsVisible = true;
    }

    void HideAirProblem() => AirProblem.IsVisible = false;

    /// <summary>The automatic PIN in a big window when an iPhone/iPad asks for it (the user's own PIN they know).</summary>
    void ShowPinWindow(AirReceiver r, string pin)
    {
        if (!_airPinIsAuto || !_air.Contains(r)) return;
        ClosePinWindow();
        var w = _pinWindow = PinWindow.Show(pin, r.Name);
        w.Closed += (_, _) => { if (_pinWindow == w) _pinWindow = null; };
        DispatcherTimer.RunOnce(() => { if (_pinWindow == w) w.Close(); }, TimeSpan.FromMinutes(3));
    }

    void ClosePinWindow() => _pinWindow?.Close();

    async Task CheckAirPlayNetwork(bool interactive)
    {
        var pf = await Os.RunAirPlayPreflightAsync(this, interactive, Log, ShowAirProblem, HideAirProblem, () => _airStatusColor != Red);
        if (pf.OnPublicNetwork is { } pub) _airPublicNetwork = pub;   // not known (no network yet): keep the last one
    }

    /// <summary>The PIN for the receivers (UxPlay.PinFor); saves the automatic one the first time it is made.</summary>
    string? AirPin()
    {
        var before = _settings.AirPlayAutoPin;
        var pin = UxPlay.PinFor(_settings, _airPublicNetwork);
        if (_settings.AirPlayAutoPin != before) SaveSettings();
        return pin;
    }

    /// <summary>
    /// A laptop can change network while the receivers run (home → café): check again a few seconds after a
    /// change, so that the automatic PIN and the firewall hint follow the network.
    /// </summary>
    void WatchAirPlayNetwork()
    {
        // Kept alive by the NetworkChange handler below (a static event).
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        timer.Tick += async (_, _) =>
        {
            timer.Stop();
            if (!AirRunning || _airBusy || _airStartNext != null) return;
            var wasPublic = _airPublicNetwork;
            await CheckAirPlayNetwork(false);
            if (_airPublicNetwork != wasPublic)
                ApplyAirPlayChanges(_airPublicNetwork
                    ? "AirPlay: now on a Public network, restarting the receivers so that they ask for a PIN."
                    : "AirPlay: no longer on a Public network, restarting the receivers without the automatic PIN.");
        };
        NetworkChange.NetworkAddressChanged += (_, _) => Dispatcher.UIThread.Post(() => { timer.Stop(); timer.Start(); });
    }

    async Task StartAirPlay(bool interactive = true, bool audioOnly = false)
    {
        if (_airBusy) return;
        var count = UxPlay.ReceiverCount(_settings);
        if (AirRunning)
        {
            if (_airAudioOnly == audioOnly && _air.Count == count) { Log("AirPlay receiver already running."); return; }
            // Other mode or other number of receivers: restart them all.
            Log(_airAudioOnly != audioOnly
                ? (audioOnly ? "AirPlay: switching to audio only." : "AirPlay: switching to screen mirroring.")
                : "AirPlay: restarting the receivers.");
            _airStartNext = audioOnly;
            StopAllAir();
            return;
        }
        HideAirProblem();
        _airFailedStatus = null;
        if (Tools.UxPlay == null)
        {
            SetAirStatus("Receiver not available", Red);
            ShowAirProblem(Tools.MissingUxPlayHint);
            return;
        }
        if (_settings.AirPlayPin.Length > 0 && !UxPlay.IsValidPin(_settings.AirPlayPin))
        {
            SetAirStatus("Not started", Red);
            ShowAirProblem("The PIN (Advanced settings) must be 4 digits, 0001-9999, or empty for no PIN.");
            return;
        }
        if (!audioOnly && _settings.AirPlayFps > UxPlay.MaxFps)
            Log($"AirPlay: Max FPS {_settings.AirPlayFps} is more than iPhones send when mirroring, using {UxPlay.MaxFps}.");

        SaveSettings();
        _airBusy = true;
        try
        {
            if (Os.HasFirewallSetup) SetAirStatus("Checking network and firewall…", Gray);
            await CheckAirPlayNetwork(interactive);
        }
        finally { _airBusy = false; }

        UxPlay.LogUnsupportedOptions(_settings, audioOnly, Log);
        _airAudioOnly = audioOnly;
        _airRecord = _settings.AirPlayRecord && !audioOnly && UxPlay.SupportsRecording();
        _airSink = audioOnly ? "auto" : _settings.AirPlayVideoSink;   // no renderer fallback without video
        var pin = _airPin = AirPin();
        _airPinIsAuto = pin != null && !UxPlay.IsValidPin(_settings.AirPlayPin);
        if (_airPinIsAuto) Log("AirPlay: Public network and no PIN set: the receiver asks for an automatic PIN (shown in the iPhone / iPad tab).");

        for (var slot = 1; slot <= count; slot++)
        {
            var r = new AirReceiver(slot, UxPlay.NameFor(_settings, slot)) { Key = UxPlay.SettingsKey(_settings, slot, audioOnly, pin) };
            var session = UxPlay.Create(_settings, slot, audioOnly, pin, () => r.Ready);
            session.Log += m =>
            {
                if (m.Contains(UxPlay.ReadyLine)) r.Ready = true;
                // The PIN goes in a window, not in the log (the log is sent to the developer).
                if (m.Contains("PAIR-PIN-START")) r.PinArt = true;
                else if (PinAskedLine.Match(m) is { Success: true } pin)
                {
                    r.PinArt = false;
                    Log(LogPrefix(r) + "The iPhone/iPad asks for the PIN (shown on screen, not written to the log).");
                    Dispatcher.UIThread.Post(() => ShowPinWindow(r, pin.Groups[1].Value));
                    return;
                }
                else if (r.PinArt)
                {
                    if (m.Trim().Length == 0 || PinArtLine.IsMatch(m)) return;
                    r.PinArt = false;
                }
                Log(LogPrefix(r) + m);
                Dispatcher.UIThread.Post(() => OnAirPlayLog(r, m));
            };
            session.Restarting += _ =>
            {
                r.Ready = false;
                Dispatcher.UIThread.Post(() => { r.Restarting = true; r.Client = null; UpdateAirStatus(); });
            };
            session.Ended += unexpected => Dispatcher.UIThread.Post(() => OnAirPlayEnded(r, unexpected));
            r.Process = session;
            _air.Add(r);
        }
        UpdateAirStatus();
        foreach (var r in _air.ToList()) r.Process!.Start();
    }

    void OnAirPlayLog(AirReceiver r, string line)
    {
        if (!r.EverReady && r.EarlyLines.Count < 100) r.EarlyLines.Add(line);
        r.Tail.Enqueue(line);
        while (r.Tail.Count > 8) r.Tail.Dequeue();

        // A video pipeline that cannot be built (unknown renderer, missing plugin) does not make
        // UxPlay exit: it would accept the iPhone and then show nothing.
        if (line.Contains("failed to create video pipeline") && !r.VideoBroken)
        {
            r.VideoBroken = true;
            if (!_airAudioOnly && _airSink != "auto" && !_airTriedFallback) { r.Process?.Stop(); return; }   // → fallback
            UpdateAirStatus();
            ShowAirProblem("A part of the receiver needed to show the video is missing or not supported on this PC.\n\n" +
                           "Click \"Copy log\" and send it to the developer.", ("Copy log", CopyLog));
            return;
        }
        if (line.Contains(UxPlay.ReadyLine))
        {
            if (r.VideoBroken) return;
            r.EverReady = true;
            r.Restarting = false;
            _airTriedFallback = false;
            UpdateAirStatus();
            return;
        }
        var m = Regex.Match(line, @"connection request from (.+?) \((.+?)\)");
        if (m.Success)
        {
            r.Client = m.Groups[1].Value;
            _airSelectAgain = false;
            ClosePinWindow();
            UpdateAirStatus();
            Notify(_settings.Notify.AirPlayClient, "iPhone / iPad connected", $"{r.Client} ({m.Groups[2].Value}) → \"{r.Name}\"");
            if (!_airAudioOnly)
                _ = Os.RetitleAirWindowAsync(() => r.Process?.ProcessId, $"MirrorHub - {r.Client} ({r.Name})", () => r.Client != null && _air.Contains(r));
        }
        else if (line.Contains("lost connection with client"))
        {
            r.Client = null;
            UpdateAirStatus();
            Notify(_settings.Notify.AirPlayClient, "AirPlay", $"Connection to the iPhone / iPad lost (\"{r.Name}\").");
        }
    }

    async void OnAirPlayEnded(AirReceiver r, bool unexpected)
    {
        _air.Remove(r);
        if (_air.Count == 0) ClosePinWindow();
        if (_air.Count == 0 && _airStartNext == null) _airSelectAgain = false;
        if (_airRecord && r.EverReady) Notify(_settings.Notify.FileSaved, "AirPlay recording saved", _settings.OutputDir, OpenOutputFolder);
        if (_airStartNext is { } next)
        {
            if (_air.Count > 0) return;   // wait for the others to stop
            _airStartNext = null;
            await StartAirPlay(interactive: false, audioOnly: next);
            return;
        }
        var rendererFailed = r.VideoBroken && !r.EverReady;
        if (!unexpected && !rendererFailed) { UpdateAirStatus(); return; }

        await Task.Delay(300);   // the last output lines can arrive after the exit
        var tail = string.Join("\n", r.Tail.Where(l => !l.Contains(" exited (code")).TakeLast(5));
        var who = _air.Count > 0 || r.Slot > 1 ? $"The receiver \"{r.Name}\"" : "The receiver";

        if (Os.DiagnoseAirPlayFailure(r.EarlyLines, r.Tail) is { } diagnosis)
        {
            StopAllAir();
            _airFailedStatus = diagnosis.Status;
            UpdateAirStatus();
            ShowAirProblem(diagnosis.Problem, ("Copy log", CopyLog));
            return;
        }

        if ((rendererFailed || !r.EverReady) && _airSink != "auto" && !_airTriedFallback)
        {
            // The usual cause on other PCs: the chosen renderer (e.g. D3D12) is not supported by the graphics card.
            _airTriedFallback = true;
            Log($"[AirPlay] Renderer \"{_airSink}\" did not start: switching to the automatic renderer and retrying.");
            _settings.AirPlayVideoSink = "auto";
            RebindAirPlay();
            if (_air.Count == 0) await StartAirPlay(interactive: false, audioOnly: _airAudioOnly);
            else { _airStartNext = _airAudioOnly; StopAllAir(); }
            return;
        }

        Notify(_settings.Notify.MirrorEvents, "AirPlay", $"{who} stopped unexpectedly.");
        if (_air.Count == 0)
            _airFailedStatus = r.EverReady ? "The receiver stopped and could not restart" : "The receiver could not start";
        UpdateAirStatus();
        ShowAirProblem(
            (r.EverReady ? $"{who} stopped unexpectedly." : $"{who} closed right after starting.") +
            (tail.Length > 0 ? "\n\nLast messages:\n" + tail : "") +
            "\n\nIf it happens again, click \"Copy log\" and send it to the developer.",
            ("Try again", () => _ = StartAirPlay(audioOnly: _airAudioOnly)), ("Copy log", CopyLog));
    }

    /// <summary>
    /// Restarts the receivers when a settings change alters how they run (quality, name, number, PIN…),
    /// or when the automatic PIN comes or goes with the network type.
    /// </summary>
    void ApplyAirPlayChanges(string? reason = null)
    {
        if (!AirRunning || _airBusy || _airStartNext != null) return;
        if (_settings.AirPlayPin.Length > 0 && !UxPlay.IsValidPin(_settings.AirPlayPin)) return;   // still typing it
        var pin = AirPin();
        if (_air.Count == UxPlay.ReceiverCount(_settings) &&
            _air.All(r => r.Key == UxPlay.SettingsKey(_settings, r.Slot, _airAudioOnly, pin))) return;

        var connected = _air.FirstOrDefault(r => r.Client != null);
        Log((reason ?? "AirPlay: settings changed, restarting the receivers with the new settings.") +
            (connected != null ? $" If the mirroring does not resume, select \"{connected.Name}\" again on the iPhone/iPad." : ""));
        _airSelectAgain = connected != null;
        _airStartNext = _airAudioOnly;
        StopAllAir();
    }

    void StopAllAir()
    {
        foreach (var r in _air.ToList()) r.Process?.Stop();
    }

    /// <summary>Stops the receivers if they run in this mode, otherwise starts them (or switches to this mode).</summary>
    public void ToggleAirPlay(bool audioOnly = false)
    {
        if (AirRunning && _airAudioOnly == audioOnly) { _airStartNext = null; StopAllAir(); }
        else _ = StartAirPlay(audioOnly: audioOnly);
    }

    async void AirStart_Click(object? sender, RoutedEventArgs e) => await StartAirPlay();

    async void AirAudio_Click(object? sender, RoutedEventArgs e) => await StartAirPlay(audioOnly: true);

    void AirStop_Click(object? sender, RoutedEventArgs e) { _airStartNext = null; StopAllAir(); }

    void ForgetPaired_Click(object? sender, RoutedEventArgs e)
    {
        try { UxPlay.ForgetPairings(); }
        catch (Exception ex) { Log("Could not forget the paired iPhones/iPads: " + ex.Message); return; }
        // iOS saves the code of each receiver and types it by itself: a new automatic PIN is needed too.
        _settings.AirPlayAutoPin = "";
        SaveSettings();
        Log("Paired iPhones/iPads forgotten, and a new automatic PIN will be made: they will have to type it again.");
        // The receivers read their key and register only when they start.
        if (AirRunning && _airPin != null && _airStartNext == null)
        {
            Log("AirPlay: restarting the receivers.");
            _airStartNext = _airAudioOnly;
            StopAllAir();
        }
    }

    async void Firewall_Click(object? sender, RoutedEventArgs e)
    {
        if (Tools.UxPlay == null) { ShowAirProblem(Tools.MissingUxPlayHint); return; }
        if (await UxPlay.AllowInFirewallAsync())
        {
            Log($"Firewall rule \"{UxPlay.FirewallRule}\" set (all network types; network settings unchanged).");
            await CheckAirPlayNetwork(false);
        }
        else Log("Firewall setup cancelled.");
    }
}
