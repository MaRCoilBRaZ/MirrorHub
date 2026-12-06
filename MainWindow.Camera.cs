using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace MirrorHub;

/// <summary>"Phone camera" section: the phone camera mirrored to the PC (scrcpy --video-source=camera).</summary>
public partial class MainWindow
{
    sealed record CameraChoice(string Value, string Label);

    static readonly CameraChoice[] FacingChoices =
    [
        new("back", "Back"),
        new("front", "Front"),
        new("external", "External (USB)"),
    ];

    WatchedProcess? _cameraSession;
    bool CameraRunning => _cameraSession != null;

    void InitCamera()
    {
        CameraOrientationBox.ItemsSource = new[] { "0", "90", "180", "270" };
        CameraCodecBox.ItemsSource = new[] { "h264", "h265", "av1" };
        CameraPanel.DataContext = _settings.Camera;
        SetCameraChoices([]);
    }

    Device? SelectedCameraDevice => CameraDeviceBox.SelectedItem as Device;

    async Task RefreshCameraDevicesAsync()
    {
        var keep = SelectedCameraDevice?.Serial;
        var devices = (await Adb.DevicesAsync()).Where(d => d.State == "device").ToList();
        CameraDeviceBox.ItemsSource = devices;
        CameraDeviceBox.SelectedItem = devices.FirstOrDefault(d => d.Serial == keep) ?? devices.FirstOrDefault();
        if (devices.Count == 0 && !CameraRunning) CameraStatus.Text = "No Android device connected";
    }

    void SetCameraChoices(IEnumerable<CameraInfo> cams)
    {
        var choices = FacingChoices
            .Concat(cams.Select(c => new CameraChoice("id:" + c.Id, c.Label)))
            .ToList();
        // A saved "id:n" that is not listed (yet) is kept selectable.
        if (choices.All(c => c.Value != _settings.Camera.Camera))
            choices.Add(new CameraChoice(_settings.Camera.Camera, _settings.Camera.Camera));
        CameraBox.ItemsSource = choices;
        CameraBox.SelectedItem = choices.FirstOrDefault(c => c.Value == _settings.Camera.Camera);
    }

    async void CameraDevice_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (SelectedCameraDevice is not { } d || Tools.Scrcpy == null) return;
        if (!CameraRunning) CameraStatus.Text = "Detecting cameras…";
        var (cams, output) = await Scrcpy.ListCamerasAsync(d.Serial);
        if (SelectedCameraDevice?.Serial != d.Serial) return;   // selection changed meanwhile
        SetCameraChoices(cams);
        if (!CameraRunning)
            CameraStatus.Text = cams.Count > 0 ? $"Stopped · {cams.Count} cameras found" : "Stopped · no cameras detected";
        if (cams.Count == 0) Log("[Camera] " + (output.Split('\n').LastOrDefault(l => l.Contains("ERROR"))?.Trim() ?? "no cameras listed"));
        await UpdateCameraCodecHintAsync();
    }

    // Posted: the binding may not have stored the new codec yet when the event is raised.
    void CameraCodec_Changed(object? sender, SelectionChangedEventArgs e) =>
        Dispatcher.UIThread.Post(() => _ = UpdateCameraCodecHintAsync());

    static async Task<string> EffectiveCameraCodecAsync(Device d, string chosen)
    {
        if (chosen == "h264" || Tools.Scrcpy == null || await Adb.HardwareIdAsync(d.Serial) is not { } hw) return chosen;
        return (await Scrcpy.VideoEncodersAsync(d.Serial, hw))?.FallbackFor(chosen) ?? chosen;
    }

    async Task UpdateCameraCodecHintAsync()
    {
        var chosen = _settings.Camera.VideoCodec;
        var d = SelectedCameraDevice;
        var codec = d == null ? chosen : await EffectiveCameraCodecAsync(d, chosen);
        if (SelectedCameraDevice != d || _settings.Camera.VideoCodec != chosen) return;   // changed meanwhile
        CameraCodecHint.Text = d == null || codec == chosen ? "" :
            $"{d.Model}: no hardware {Scrcpy.CodecLabel(chosen)} encoder on this phone, so {Scrcpy.CodecLabel(codec)} will be used.";
        CameraCodecHint.IsVisible = CameraCodecHint.Text.Length > 0;
        CameraCodecHintBanner.IsVisible = CameraCodecHint.IsVisible;
    }

    void CameraChoice_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (CameraBox.SelectedItem is CameraChoice c) _settings.Camera.Camera = c.Value;
    }

    async void CameraRefresh_Click(object? sender, RoutedEventArgs e) => await RefreshCameraDevicesAsync();

    void CameraStart_Click(object? sender, RoutedEventArgs e) => _ = StartCameraAsync();

    void CameraStop_Click(object? sender, RoutedEventArgs e) => StopCamera();

    public async Task StartCameraAsync()
    {
        if (CameraRunning) return;
        if (Tools.Scrcpy == null) { Log("[Camera] scrcpy not found."); return; }
        if (SelectedCameraDevice == null) await RefreshCameraDevicesAsync();
        if (SelectedCameraDevice is not { } d) { CameraStatus.Text = "No Android device connected"; return; }

        var chosen = _settings.Camera.VideoCodec;
        var codec = await EffectiveCameraCodecAsync(d, chosen);
        if (CameraRunning) return;   // started meanwhile
        if (codec != chosen)
            Log($"[Camera] {d.Model}: no hardware {Scrcpy.CodecLabel(chosen)} encoder on this phone, using {Scrcpy.CodecLabel(codec)} instead.");

        SaveSettings();
        var record = _settings.Camera.Record;
        _cameraSession = Scrcpy.CreateCamera(d, _settings.Camera, _settings.OutputDir, codec);
        _cameraSession.Log += m => Log("[Camera] " + m);
        _cameraSession.Ended += unexpected => Dispatcher.UIThread.Post(() =>
        {
            _cameraSession = null;
            CameraStatus.Text = unexpected ? "Interrupted (see log)" : "Stopped";
            CameraStartBtn.IsEnabled = true;
            if (record) Notify(_settings.Notify.FileSaved, "Camera recording saved", _settings.OutputDir, OpenOutputFolder);
            InvalidateTray();
        });
        CameraStatus.Text = $"Running · {d.Display}";
        CameraStartBtn.IsEnabled = false;
        _cameraSession.Start();
        InvalidateTray();
    }

    public void StopCamera() => _cameraSession?.Stop();

    public void ToggleCamera()
    {
        if (CameraRunning) StopCamera();
        else _ = StartCameraAsync();
    }
}
