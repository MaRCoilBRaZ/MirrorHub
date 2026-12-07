using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;

namespace MirrorHub;

static class DialogHelpers
{
    public static WindowIcon LoadAppIcon()
    {
        using var s = AssetLoader.Open(new Uri("avares://MirrorHub/app.ico"));
        return new WindowIcon(s);
    }
}

/// <summary>Cross-platform replacement for WPF MessageBox.</summary>
static class MessageDialog
{
    public static async Task<bool> ShowAsync(Window? owner, string text, string title, bool yesNo = false)
    {
        var result = false;
        var hasOwner = owner is { IsVisible: true };

        var body = new SelectableTextBlock
        {
            Text = text,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 490,
        };

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Margin = new Thickness(0, 14, 0, 0),
        };

        var win = new Window
        {
            Title = title,
            Icon = owner?.Icon ?? DialogHelpers.LoadAppIcon(),
            SizeToContent = SizeToContent.WidthAndHeight,
            CanResize = false,
            MinWidth = 300,
            MaxWidth = 520,
            WindowStartupLocation = hasOwner ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
            Topmost = !hasOwner,
        };

        if (yesNo)
        {
            var yes = new Button { Content = "Yes", IsDefault = true, MinWidth = 90 };
            yes.Classes.Add("DialogPrimary");
            var no = new Button { Content = "No", IsCancel = true, MinWidth = 90 };
            no.Classes.Add("Secondary");
            yes.Click += (_, _) => { result = true; win.Close(true); };
            no.Click += (_, _) => { result = false; win.Close(false); };
            buttons.Children.Add(yes);
            buttons.Children.Add(no);
        }
        else
        {
            var ok = new Button { Content = "OK", IsDefault = true, IsCancel = true, MinWidth = 90 };
            ok.Classes.Add("DialogPrimary");
            ok.Click += (_, _) => { result = true; win.Close(true); };
            buttons.Children.Add(ok);
        }

        win.Content = new StackPanel
        {
            Margin = new Thickness(16),
            Children = { body, buttons },
        };

        if (hasOwner)
            return await win.ShowDialog<bool>(owner!);

        var tcs = new TaskCompletionSource<bool>();
        win.Closed += (_, _) => tcs.TrySetResult(result);
        win.Show();
        win.Activate();
        return await tcs.Task;
    }
}

/// <summary>
/// The PIN the iPhone/iPad asks for, in big digits and always on top: it opens when the iPhone asks,
/// also with MirrorHub hidden in the tray. The caller closes it once the iPhone connects.
/// </summary>
static class PinWindow
{
    public static Window Show(string pin, string receiver)
    {
        var digits = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var c in pin)
        {
            var digit = new TextBlock
            {
                Text = c.ToString(), FontSize = 64, FontWeight = FontWeight.Bold,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            };
            digit.SetResource(TextBlock.ForegroundProperty, "TextPrimaryBrush");
            var box = new Border { Width = 84, Height = 104, CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), Child = digit };
            box.SetResource(Border.BackgroundProperty, "BgBadgeBrush");
            box.SetResource(Border.BorderBrushProperty, "AirPlayGlowBrush");
            digits.Children.Add(box);
        }

        var title = new TextBlock
        {
            Text = "Type this code on your iPhone / iPad", FontSize = 22, FontWeight = FontWeight.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap,
        };
        title.SetResource(TextBlock.ForegroundProperty, "TextPrimaryBrush");
        var hint = new TextBlock
        {
            Text = $"\"{receiver}\" is on a public network, so it asks for a code the first time an iPhone / iPad connects. " +
                   "This window closes by itself once it is connected.",
            FontSize = 14, MaxWidth = 440, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        hint.SetResource(TextBlock.ForegroundProperty, "TextMutedBrush");

        var ok = new Button { Content = "OK", IsDefault = true, IsCancel = true, MinWidth = 110, HorizontalAlignment = HorizontalAlignment.Center };
        ok.Classes.Add("DialogPrimary");

        var win = new Window
        {
            Title = "MirrorHub - AirPlay code",
            Icon = DialogHelpers.LoadAppIcon(),
            SizeToContent = SizeToContent.WidthAndHeight,
            CanResize = false,
            MinWidth = 480,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Topmost = true,
            Content = new StackPanel { Margin = new Thickness(32, 28), Spacing = 22, Children = { title, digits, hint, ok } },
        };
        ok.Click += (_, _) => win.Close();
        win.Show();
        win.Activate();
        return win;
    }
}

/// <summary>Minimal modal text input.</summary>
static class Prompt
{
    public static async Task<string?> AskAsync(Window owner, string title, string label)
    {
        var box = new TextBox { Margin = new Thickness(0, 6, 0, 12), MinWidth = 320 };
        var ok = new Button { Content = "OK", IsDefault = true, MinWidth = 90, HorizontalAlignment = HorizontalAlignment.Right };
        ok.Classes.Add("DialogPrimary");
        var win = new Window
        {
            Title = title,
            Icon = owner.Icon ?? DialogHelpers.LoadAppIcon(),
            SizeToContent = SizeToContent.WidthAndHeight,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new StackPanel { Margin = new Thickness(18), Children = { new TextBlock { Text = label }, box, ok } },
        };
        ok.Click += (_, _) => win.Close(box.Text?.Trim() ?? "");
        win.KeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; win.Close(null); } };
        win.Opened += (_, _) => box.Focus();
        return await win.ShowDialog<string?>(owner);
    }
}

/// <summary>Searchable list of the apps installed on a device.</summary>
static class AppPicker
{
    public static async Task<AndroidApp?> PickAsync(Window owner, Device device)
    {
        var status = new TextBlock { Text = "Loading apps (this may take a few seconds)…", Margin = new Thickness(0, 0, 0, 8) };
        status.SetResource(TextBlock.ForegroundProperty, "TextMutedBrush");
        var filter = new TextBox { Margin = new Thickness(0, 0, 0, 8), IsEnabled = false };
        var list = new ListBox { Height = 380 };
        var ok = new Button { Content = "Launch", IsDefault = true, MinWidth = 100, Margin = new Thickness(0, 10, 8, 0) };
        ok.Classes.Add("DialogPrimary");
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 90, Margin = new Thickness(0, 10, 0, 0) };
        cancel.Classes.Add("Secondary");
        var win = new Window
        {
            Title = $"Launch app on {device.Model}",
            Icon = owner.Icon ?? DialogHelpers.LoadAppIcon(),
            Width = 480,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new StackPanel
            {
                Margin = new Thickness(18),
                Children =
                {
                    status,
                    new TextBlock { Text = "Search:", Margin = new Thickness(0, 0, 0, 4) },
                    filter,
                    list,
                    new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Children = { ok, cancel } },
                },
            },
        };

        List<AndroidApp> all = [];
        filter.TextChanged += (_, _) =>
        {
            var q = filter.Text ?? "";
            list.ItemsSource = all
                .Where(a => a.Label.Contains(q, StringComparison.CurrentCultureIgnoreCase) ||
                            a.Package.Contains(q, StringComparison.OrdinalIgnoreCase))
                .ToList();
        };
        list.DoubleTapped += (_, _) => { if (list.SelectedItem is AndroidApp app) win.Close(app); };
        ok.Click += (_, _) => { if (list.SelectedItem is AndroidApp app) win.Close(app); };
        cancel.Click += (_, _) => win.Close(null);
        win.Loaded += async (_, _) =>
        {
            all = await Scrcpy.ListAppsAsync(device.Serial);
            status.Text = all.Count > 0 ? $"{all.Count} apps. Double-click to launch." : "No apps found (see log).";
            list.ItemsSource = all;
            filter.IsEnabled = true;
            filter.Focus();
        };
        return await win.ShowDialog<AndroidApp?>(owner);
    }
}
