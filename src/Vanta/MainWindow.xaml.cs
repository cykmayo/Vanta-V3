using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Vanta.Native;
using Vanta.Services;

namespace Vanta;

public partial class MainWindow : Window
{
    private static readonly string[] Swatches =
    {
        "#00FF7F", "#FFFFFF", "#FF3B3B", "#FFD400", "#00E5FF", "#FF4FD8", "#4D7CFF",
    };

    private readonly AppSettings _s = AppSettings.Load();
    private readonly AutoClicker _clicker = new();
    private readonly InputHooks _hooks = new();
    private readonly PerformanceMode _perf = new();
    private readonly DispatcherTimer _fastTimer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private readonly DispatcherTimer _slowTimer = new() { Interval = TimeSpan.FromSeconds(1) };

    private CrosshairOverlay? _overlay;
    private bool _loading = true;
    private volatile bool _capturingKey;
    private bool _robloxWasRunning;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Closing += OnClosing;
    }

    // ───────────────────────── Start-up and shut-down ─────────────────────────

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        VersionText.Text = $"Version {AppInfo.Version}";

        ClickerEnabled.IsChecked = _s.ClickerEnabled;
        ModeHold.IsChecked = _s.HoldMode;
        ModeToggle.IsChecked = !_s.HoldMode;
        ButtonLeft.IsChecked = !_s.RightButton;
        ButtonRight.IsChecked = _s.RightButton;
        KeyButton.Content = KeyName(_s.ToggleKey);
        CpsSlider.Value = Math.Clamp(_s.Cps, AutoClicker.MinCps, AutoClicker.MaxCps);
        DutySlider.Value = Math.Clamp(_s.Duty, AutoClicker.MinDuty, AutoClicker.MaxDuty);
        OnlyRoblox.IsChecked = _s.OnlyInRoblox;

        var c = _s.Crosshair;
        CrossEnabled.IsChecked = c.Enabled;
        CrossStyle.SelectedIndex = Math.Max(0, Array.IndexOf(CrosshairRenderer.Styles, c.Style));
        CrossSize.Value = c.Size;
        CrossThickness.Value = c.Thickness;
        CrossGap.Value = c.Gap;
        CrossOpacity.Value = c.Opacity;
        CrossOutline.IsChecked = c.Outline;
        BuildSwatches();

        FlagsBox.Text = _s.FlagsJson;
        if (FastFlags.TryParse(_s.FlagsJson, out var flags, out _) && flags[FastFlags.FpsFlag] is JsonNode fps)
            FpsBox.Text = fps.ToString();

        PerfAuto.IsChecked = _s.PerfAuto;

        _loading = false;
        PushClickerSettings();
        RefreshLabels();
        RedrawCrosshair();

        _clicker.Start();
        _hooks.MouseButton += OnMouseButton;
        _hooks.KeyPressed += OnGlobalKey;
        _hooks.Install();

        _fastTimer.Tick += FastTick;
        _fastTimer.Start();
        _slowTimer.Tick += SlowTick;
        _slowTimer.Start();
        SlowTick(this, EventArgs.Empty);
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        _fastTimer.Stop();
        _slowTimer.Stop();
        _perf.Disable();
        _hooks.Dispose();
        _clicker.Dispose();
        _overlay?.Close();
        _s.Save();
    }

    // ───────────────────────── Navigation ─────────────────────────

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (PageHome == null) return; // still loading the window

        PageHome.Visibility = NavHome.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageClicker.Visibility = NavClicker.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageCrosshair.Visibility = NavCrosshair.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageFlags.Visibility = NavFlags.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PagePerf.Visibility = NavPerf.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    // ───────────────────────── Settings from the controls ─────────────────────────

    private void Setting_Changed(object sender, RoutedEventArgs e) => ReadControls();

    private void Slider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e) => ReadControls();

    private void Combo_Changed(object sender, SelectionChangedEventArgs e) => ReadControls();

    private void ReadControls()
    {
        if (_loading) return;

        bool wasHold = _s.HoldMode;
        _s.ClickerEnabled = ClickerEnabled.IsChecked == true;
        _s.HoldMode = ModeHold.IsChecked == true;
        _s.RightButton = ButtonRight.IsChecked == true;
        _s.Cps = CpsSlider.Value;
        _s.Duty = DutySlider.Value;
        _s.OnlyInRoblox = OnlyRoblox.IsChecked == true;
        if (wasHold != _s.HoldMode) _clicker.Active = false;

        var c = _s.Crosshair;
        c.Enabled = CrossEnabled.IsChecked == true;
        c.Style = CrossStyle.SelectedIndex >= 0 ? CrosshairRenderer.Styles[CrossStyle.SelectedIndex] : "Cross";
        c.Size = CrossSize.Value;
        c.Thickness = CrossThickness.Value;
        c.Gap = CrossGap.Value;
        c.Opacity = CrossOpacity.Value;
        c.Outline = CrossOutline.IsChecked == true;

        _s.PerfAuto = PerfAuto.IsChecked == true;

        PushClickerSettings();
        RefreshLabels();
        RedrawCrosshair();
        _s.Save();
    }

    private void PushClickerSettings()
    {
        _clicker.Cps = _s.Cps;
        _clicker.DutyPercent = _s.Duty;
        _clicker.RightButton = _s.RightButton;
        _clicker.OnlyInRoblox = _s.OnlyInRoblox;
        if (!_s.ClickerEnabled) _clicker.Active = false;
    }

    private void RefreshLabels()
    {
        double period = 1000.0 / Math.Max(1, _s.Cps);
        double down = period * _s.Duty / 100.0;
        CpsText.Text = $"{_s.Cps:0} clicks/s";
        DutyText.Text = $"{_s.Duty:0}%";
        DutyExplain.Text =
            $"Each click is held down for {down:0} ms, then released for {period - down:0} ms. " +
            "Lower is a quick tap; higher is a longer press.";

        var c = _s.Crosshair;
        CrossSizeText.Text = $"{c.Size:0}";
        CrossThicknessText.Text = $"{c.Thickness:0}";
        CrossGapText.Text = $"{c.Gap:0}";
        CrossOpacityText.Text = $"{c.Opacity:0}%";

        SummaryClicker.Text = _s.ClickerEnabled
            ? $"Auto clicker: on · {_s.Cps:0} clicks/s · {_s.Duty:0}% duty · " +
              (_s.HoldMode ? "hold to click" : $"{KeyName(_s.ToggleKey)} starts and stops")
            : "Auto clicker: off";
        SummaryCrosshair.Text = c.Enabled ? $"Crosshair: on · {c.Style}" : "Crosshair: off";
        SummaryPerf.Text = $"Performance Mode: {_perf.Status}";
    }

    // ───────────────────────── Auto clicker input ─────────────────────────

    // Called on the input-hook thread: keep it quick and touch only simple values.
    private void OnMouseButton(bool isRight, bool isDown)
    {
        if (!_s.ClickerEnabled || !_s.HoldMode) return;
        if (isRight != _s.RightButton) return;
        _clicker.Active = isDown;
    }

    // Called on the input-hook thread.
    private void OnGlobalKey(int virtualKey)
    {
        if (_capturingKey) return;
        if (!_s.ClickerEnabled || _s.HoldMode) return;
        if (virtualKey == _s.ToggleKey) _clicker.Active = !_clicker.Active;
    }

    private void KeyButton_Click(object sender, RoutedEventArgs e)
    {
        _capturingKey = true;
        KeyButton.Content = "Press a key…";
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!_capturingKey) return;

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key != Key.Escape)
        {
            int vk = KeyInterop.VirtualKeyFromKey(key);
            if (vk != 0) _s.ToggleKey = vk;
        }

        _capturingKey = false;
        KeyButton.Content = KeyName(_s.ToggleKey);
        e.Handled = true;
        RefreshLabels();
        _s.Save();
    }

    private static string KeyName(int virtualKey) => KeyInterop.KeyFromVirtualKey(virtualKey).ToString();

    // ───────────────────────── Crosshair ─────────────────────────

    private void BuildSwatches()
    {
        SwatchPanel.Children.Clear();
        foreach (var hex in Swatches)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            bool selected = string.Equals(hex, _s.Crosshair.Color, StringComparison.OrdinalIgnoreCase);
            var swatch = new Border
            {
                Width = 30,
                Height = 30,
                CornerRadius = new CornerRadius(15),
                Margin = new Thickness(0, 0, 10, 6),
                Background = brush,
                BorderThickness = new Thickness(selected ? 3 : 1),
                BorderBrush = selected ? Brushes.White : new SolidColorBrush(Color.FromRgb(0x3A, 0x42, 0x60)),
                Cursor = Cursors.Hand,
                ToolTip = hex,
            };
            swatch.MouseLeftButtonUp += (_, _) =>
            {
                _s.Crosshair.Color = hex;
                BuildSwatches();
                RedrawCrosshair();
                _s.Save();
            };
            SwatchPanel.Children.Add(swatch);
        }
    }

    private void RedrawCrosshair()
    {
        CrosshairRenderer.Draw(CrossPreview, _s.Crosshair, CrosshairOverlay.Box);
        _overlay?.Redraw(_s.Crosshair);
    }

    // ───────────────────────── Timers ─────────────────────────

    private void FastTick(object? sender, EventArgs e)
    {
        bool robloxInFront = Roblox.TryGetForeground(out var hwnd);

        if (_s.Crosshair.Enabled && robloxInFront && !Win32.IsIconic(hwnd))
        {
            if (_overlay == null)
            {
                _overlay = new CrosshairOverlay();
                _overlay.Show();
                _overlay.Redraw(_s.Crosshair);
            }
            _overlay.Place(hwnd);
        }
        else
        {
            _overlay?.Conceal();
        }

        ClickerStatus.Text = !_s.ClickerEnabled
            ? "Off"
            : _clicker.IsClicking
                ? $"Clicking · {_s.Cps:0} clicks/s"
                : _clicker.Active
                    ? "Waiting for the Roblox window to be in front"
                    : _s.HoldMode
                        ? $"Ready · hold the {(_s.RightButton ? "right" : "left")} mouse button in Roblox"
                        : $"Ready · press {KeyName(_s.ToggleKey)} in Roblox to start";
    }

    private void SlowTick(object? sender, EventArgs e)
    {
        bool running = Roblox.IsRunning();
        RobloxStatus.Text = running ? "Roblox is running" : "Roblox is not running";

        var folder = Roblox.LatestVersionFolder();
        RobloxVersionText.Text = folder != null
            ? $"Installed version: {System.IO.Path.GetFileName(folder)}"
            : "Roblox wasn't found on this PC. Install it from roblox.com first.";

        if (running && !_robloxWasRunning && _s.PerfAuto && !_perf.On)
            PerfEnabled.IsChecked = true; // runs Perf_Changed, which turns it on
        _robloxWasRunning = running;

        _perf.Tick();
        if (_perf.On) PerfStatus.Text = _perf.Status;
        RefreshLabels();
    }

    // ───────────────────────── Play ─────────────────────────

    private void Play_Click(object sender, RoutedEventArgs e)
    {
        if (FastFlags.TryParse(_s.FlagsJson, out var flags, out _) && flags.Count > 0)
            FastFlags.Apply(flags);

        try
        {
            Roblox.LaunchBedWars();
            PlayStatus.Text = "Opening BedWars in Roblox…";
        }
        catch
        {
            PlayStatus.Text = "Couldn't open Roblox. Make sure Roblox is installed from roblox.com.";
        }
    }

    // ───────────────────────── FastFlags ─────────────────────────

    private void SetFps_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(FpsBox.Text.Trim(), out int fps) || fps < 30 || fps > 1000)
        {
            FlagsStatus.Text = "Enter a number between 30 and 1000.";
            return;
        }
        if (!FastFlags.TryParse(FlagsBox.Text, out var flags, out var error))
        {
            FlagsStatus.Text = $"Fix the flags below first: {error}";
            return;
        }

        flags[FastFlags.FpsFlag] = fps;
        FlagsBox.Text = FastFlags.Format(flags);
        ApplyFlags_Click(sender, e);
    }

    private void ApplyFlags_Click(object sender, RoutedEventArgs e)
    {
        if (!FastFlags.TryParse(FlagsBox.Text, out var flags, out var error))
        {
            FlagsStatus.Text = $"That isn't valid JSON: {error}";
            return;
        }

        _s.FlagsJson = FastFlags.Format(flags);
        FlagsBox.Text = _s.FlagsJson;
        _s.Save();

        int installs = FastFlags.Apply(flags);
        FlagsStatus.Text = installs > 0
            ? $"Saved {flags.Count} flag(s) to {installs} Roblox install(s). Restart Roblox for them to take effect. Flags not on Roblox's allowlist are ignored by the game."
            : "Saved. Roblox wasn't found yet, so the flags will be written when you press Play.";
    }

    private void FormatFlags_Click(object sender, RoutedEventArgs e)
    {
        if (FastFlags.TryParse(FlagsBox.Text, out var flags, out var error))
        {
            FlagsBox.Text = FastFlags.Format(flags);
            FlagsStatus.Text = "Tidied.";
        }
        else
        {
            FlagsStatus.Text = $"That isn't valid JSON: {error}";
        }
    }

    private void ClearFlags_Click(object sender, RoutedEventArgs e)
    {
        FlagsBox.Text = "{\n}";
        FpsBox.Text = "";
        ApplyFlags_Click(sender, e);
    }

    private void OpenRoblox_Click(object sender, RoutedEventArgs e)
    {
        var folder = Roblox.LatestVersionFolder();
        if (folder == null)
        {
            FlagsStatus.Text = "Roblox wasn't found on this PC.";
            return;
        }
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true });
    }

    // ───────────────────────── Performance Mode ─────────────────────────

    private void Perf_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        if (PerfEnabled.IsChecked == true)
        {
            PerfStatus.Text = _perf.Enable();
        }
        else
        {
            _perf.Disable();
            PerfStatus.Text = "Off · everything is back to how it was.";
        }
        RefreshLabels();
    }
}
