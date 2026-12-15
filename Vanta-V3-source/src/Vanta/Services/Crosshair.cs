using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Vanta.Native;

namespace Vanta.Services;

/// <summary>Draws a crosshair onto a canvas; used by both the preview and the on-screen overlay.</summary>
internal static class CrosshairRenderer
{
    public static readonly string[] Styles = { "Cross", "Dot", "Cross + dot", "T-shape", "Circle" };

    public static void Draw(Canvas canvas, CrosshairSettings s, double box)
    {
        canvas.Children.Clear();

        Color color;
        try { color = (Color)ColorConverter.ConvertFromString(s.Color); }
        catch { color = Colors.SpringGreen; }

        var fill = new SolidColorBrush(color);
        var outline = new SolidColorBrush(Color.FromArgb(210, 0, 0, 0));

        double cx = box / 2, cy = box / 2;
        double t = Math.Max(1, s.Thickness);
        double len = Math.Max(2, s.Size);
        double gap = Math.Max(0, s.Gap);

        var bars = new List<Rect>();
        if (s.Style is "Cross" or "Cross + dot" or "T-shape")
        {
            bars.Add(new Rect(cx - gap - len, cy - t / 2, len, t));       // left
            bars.Add(new Rect(cx + gap, cy - t / 2, len, t));             // right
            if (s.Style != "T-shape")
                bars.Add(new Rect(cx - t / 2, cy - gap - len, t, len));   // top
            bars.Add(new Rect(cx - t / 2, cy + gap, t, len));             // bottom
        }

        bool dot = s.Style is "Dot" or "Cross + dot";
        double dotSize = Math.Max(2, t * 2);
        bool circle = s.Style == "Circle";

        if (s.Outline)
        {
            foreach (var r in bars) AddRect(canvas, new Rect(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), outline);
            if (dot) AddEllipse(canvas, cx, cy, dotSize + 2, outline, null, 0);
            if (circle) AddEllipse(canvas, cx, cy, len * 2, null, outline, t + 2);
        }

        foreach (var r in bars) AddRect(canvas, r, fill);
        if (dot) AddEllipse(canvas, cx, cy, dotSize, fill, null, 0);
        if (circle) AddEllipse(canvas, cx, cy, len * 2, null, fill, t);

        canvas.Opacity = Math.Clamp(s.Opacity, 10, 100) / 100.0;
    }

    private static void AddRect(Canvas canvas, Rect r, Brush brush)
    {
        var shape = new System.Windows.Shapes.Rectangle
        {
            Width = r.Width,
            Height = r.Height,
            Fill = brush,
            SnapsToDevicePixels = true,
        };
        Canvas.SetLeft(shape, r.X);
        Canvas.SetTop(shape, r.Y);
        canvas.Children.Add(shape);
    }

    private static void AddEllipse(Canvas canvas, double cx, double cy, double size, Brush? fill, Brush? stroke, double strokeThickness)
    {
        var shape = new System.Windows.Shapes.Ellipse
        {
            Width = size,
            Height = size,
            Fill = fill,
            Stroke = stroke,
            StrokeThickness = strokeThickness,
        };
        Canvas.SetLeft(shape, cx - size / 2);
        Canvas.SetTop(shape, cy - size / 2);
        canvas.Children.Add(shape);
    }
}

/// <summary>
/// A small see-through, click-through window kept over the centre of the Roblox window.
/// It is a separate window on top of the game; nothing is drawn inside Roblox itself.
/// </summary>
internal sealed class CrosshairOverlay : Window
{
    public const double Box = 120;
    private readonly Canvas _canvas = new() { Width = Box, Height = Box, SnapsToDevicePixels = true };

    public CrosshairOverlay()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        Focusable = false;
        IsHitTestVisible = false;
        Width = Box;
        Height = Box;
        Left = -10000;
        Top = -10000;
        Opacity = 0;
        Content = _canvas;

        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            int ex = Win32.GetWindowLong(hwnd, Win32.GWL_EXSTYLE);
            Win32.SetWindowLong(hwnd, Win32.GWL_EXSTYLE,
                ex | Win32.WS_EX_TRANSPARENT | Win32.WS_EX_LAYERED | Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE);
        };
    }

    public void Redraw(CrosshairSettings s) => CrosshairRenderer.Draw(_canvas, s, Box);

    /// <summary>Centres the crosshair on the Roblox window's game area.</summary>
    public void Place(IntPtr robloxWindow)
    {
        if (!Win32.GetClientRect(robloxWindow, out var rect)) return;
        var centre = new Win32.POINT
        {
            X = (rect.Right - rect.Left) / 2,
            Y = (rect.Bottom - rect.Top) / 2,
        };
        if (!Win32.ClientToScreen(robloxWindow, ref centre)) return;

        var dpi = VisualTreeHelper.GetDpi(this);
        int w = (int)Math.Round(Box * dpi.DpiScaleX);
        int h = (int)Math.Round(Box * dpi.DpiScaleY);

        var hwnd = new WindowInteropHelper(this).Handle;
        Win32.SetWindowPos(hwnd, Win32.HWND_TOPMOST, centre.X - w / 2, centre.Y - h / 2, w, h,
            Win32.SWP_NOACTIVATE | Win32.SWP_SHOWWINDOW);
        Opacity = 1;
    }

    public void Conceal() => Opacity = 0;
}
