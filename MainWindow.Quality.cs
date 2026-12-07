using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;

namespace MirrorHub;

/// <summary>
/// The simple view: one "Quality" choice per tab, built from the presets. The advanced fields stay
/// editable; when they no longer match a preset the choice shows "Custom".
/// </summary>
public partial class MainWindow
{
    readonly List<(RadioButton Radio, Func<bool> Matches)> _androidChoices = [];
    readonly List<(RadioButton Radio, Func<bool> Matches)> _airChoices = [];
    RadioButton? _androidCustom, _airCustom;
    bool _updatingChoices, _choicesBuilt;
    readonly DispatcherTimer _applyTimer = new() { Interval = TimeSpan.FromSeconds(1) };

    MirrorOptions CurrentMirrorOptions => MirrorOptionsPanel.DataContext as MirrorOptions ?? _settings.Mirror;

    void BuildQualityChoices()
    {
        foreach (var p in Settings.AndroidPresets)
            _androidChoices.Add((AddChoice(AndroidQuality, "android", p.Name, p.Description, () =>
            {
                p.Apply(CurrentMirrorOptions);
                RebindAndroid();
                Log($"Android quality: {p.Name}");
            }), () => p.Matches(CurrentMirrorOptions, CurrentMirrorOptions.Clone())));
        _androidCustom = AddChoice(AndroidQuality, "android", "Custom", "Your own values (Advanced settings).", null);

        foreach (var p in Settings.AirPlayPresets)
            _airChoices.Add((AddChoice(AirQuality, "air", p.Name, p.Description, () =>
            {
                p.Apply(_settings);
                RebindAirPlay();
                Log($"iPhone quality: {p.Name}");
            }), () => p.Matches(_settings, new Settings())));
        _airCustom = AddChoice(AirQuality, "air", "Custom", "Your own values (Advanced settings).", null);

        AndroidAdvanced.IsExpanded = _settings.ShowAndroidAdvanced;
        AirAdvanced.IsExpanded = _settings.ShowAirPlayAdvanced;

        // An edit in the advanced fields can turn the choice into "Custom" (or back into a preset).
        foreach (var panel in new Control[] { AndroidAdvanced, AirAdvanced })
        {
            panel.AddHandler(LostFocusEvent, (_, _) => QueueChoiceUpdate());
            panel.AddHandler(SelectingItemsControl.SelectionChangedEvent, (_, _) => QueueChoiceUpdate());
            panel.AddHandler(Button.ClickEvent, (_, _) => QueueChoiceUpdate());
        }

        // Any edit on a tab can change how a running mirror / receiver should run: checked once the clicks stop.
        _applyTimer.Tick += async (_, _) =>
        {
            _applyTimer.Stop();
            // A codec just chosen may be missing in hardware on a connected phone: find out first,
            // so a running mirror restarts once, with the codec it will really use.
            await Task.WhenAll(_online.Values.Select(d =>
                CachedHwId(d.Serial) is { } hw ? VideoEncodersIfNeededAsync(d.Serial, hw) : Task.CompletedTask));
            ApplyAndroidChanges();
            ApplyAirPlayChanges();
        };
        foreach (var panel in new Control[] { MirrorOptionsPanel, AirPanel })
        {
            panel.AddHandler(LostFocusEvent, (_, _) => QueueApplySettings());
            panel.AddHandler(SelectingItemsControl.SelectionChangedEvent, (_, _) => QueueApplySettings());
            panel.AddHandler(Button.ClickEvent, (_, _) => QueueApplySettings());
        }
        _choicesBuilt = true;
        UpdateQualityChoices();
    }

    RadioButton AddChoice(Panel parent, string group, string name, string description, Action? apply)
    {
        var tb = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var title = new Run(name) { FontWeight = FontWeight.SemiBold };
        var desc = new Run("  —  " + description);
        title.SetResource(TextElement.ForegroundProperty, "TextPrimaryBrush");
        desc.SetResource(TextElement.ForegroundProperty, "TextMutedBrush");
        tb.Inlines!.Add(title);
        tb.Inlines.Add(desc);

        var radio = new RadioButton
        {
            GroupName = group,
            Margin = new Thickness(0, 0, 0, 6),
            IsEnabled = apply != null,      // "Custom" is only a state, chosen by editing the advanced values
            Content = tb,
        };
        if (apply != null)
            radio.IsCheckedChanged += (_, _) =>
            {
                if (_updatingChoices || radio.IsChecked != true) return;
                apply();
                SaveSettings();
                UpdateQualityChoices();
                QueueApplySettings();
            };
        parent.Children.Add(radio);
        return radio;
    }

    void QueueChoiceUpdate() => Dispatcher.UIThread.Post(UpdateQualityChoices, DispatcherPriority.Background);

    /// <summary>Restarts what runs with outdated settings 1 s after the last change (several quick clicks = one restart).</summary>
    void QueueApplySettings()
    {
        AirNamePill.Text = $"AirPlay: {_settings.AirPlayName}";
        _applyTimer.Stop();
        _applyTimer.Start();
    }

    void UpdateQualityChoices()
    {
        if (_androidCustom == null || _airCustom == null) return;
        _updatingChoices = true;
        try
        {
            AndroidPresetSummary.Text = Select(_androidChoices, _androidCustom, Settings.AndroidPresets.Select(p => p.Name));
            AirPresetSummary.Text = Select(_airChoices, _airCustom, Settings.AirPlayPresets.Select(p => p.Name));
        }
        finally { _updatingChoices = false; }
        UpdateCodecHint();   // a preset or an advanced edit can change the codec
        UpdateAndroidSummary();

        static string Select(List<(RadioButton Radio, Func<bool> Matches)> choices, RadioButton custom, IEnumerable<string> names)
        {
            var idx = choices.FindIndex(c => c.Matches());
            var match = idx >= 0 ? choices[idx].Radio : custom;
            match.IsChecked = true;
            custom.IsVisible = match == custom;
            return idx >= 0 ? names.ElementAt(idx) : "Custom";
        }
    }

    // MirrorOptions / Settings have no change notification: rebind to show new values.
    void RebindAndroid()
    {
        var o = MirrorOptionsPanel.DataContext;
        MirrorOptionsPanel.DataContext = null;
        MirrorOptionsPanel.DataContext = o;
    }

    void RebindAirPlay()
    {
        AirPanel.DataContext = null;
        AirPanel.DataContext = _settings;
        AirNamePill.Text = $"AirPlay: {_settings.AirPlayName}";
    }

    void Advanced_Toggled(object? sender, RoutedEventArgs e)
    {
        if (!_choicesBuilt || e.Source != sender) return;
        _settings.ShowAndroidAdvanced = AndroidAdvanced.IsExpanded;
        _settings.ShowAirPlayAdvanced = AirAdvanced.IsExpanded;
        SaveSettings();
    }
}
