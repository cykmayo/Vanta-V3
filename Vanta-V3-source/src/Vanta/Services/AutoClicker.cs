using System.Diagnostics;
using System.Runtime.InteropServices;
using Vanta.Native;

namespace Vanta.Services;

/// <summary>
/// Sends ordinary mouse clicks at a set speed. The click duty cycle (CDC) is the share of each
/// click spent holding the button down: at 10 clicks a second and 30%, each click is held for
/// 30 ms and released for 70 ms. Nothing is injected into Roblox; these are normal Windows clicks.
/// </summary>
internal sealed class AutoClicker : IDisposable
{
    public const double MinCps = 1;
    public const double MaxCps = 20;
    public const double MinDuty = 10;
    public const double MaxDuty = 90;

    private static readonly int InputSize = Marshal.SizeOf<Win32.INPUT>();

    private volatile bool _running;
    private volatile bool _active;
    private Thread? _thread;

    public double Cps { get; set; } = 12;
    public double DutyPercent { get; set; } = 30;
    public bool RightButton { get; set; }
    public bool OnlyInRoblox { get; set; } = true;

    /// <summary>Whether clicks should be sent right now (held down, or toggled on).</summary>
    public bool Active
    {
        get => _active;
        set => _active = value;
    }

    /// <summary>True while a click cycle is actually running (active and, if required, Roblox in front).</summary>
    public bool IsClicking { get; private set; }

    public void Start()
    {
        if (_running) return;
        _running = true;
        Win32.timeBeginPeriod(1);
        _thread = new Thread(Loop)
        {
            IsBackground = true,
            Priority = ThreadPriority.AboveNormal,
            Name = "Vanta clicker",
        };
        _thread.Start();
    }

    private void Loop()
    {
        var clock = Stopwatch.StartNew();

        while (_running)
        {
            if (!_active || (OnlyInRoblox && !Roblox.IsForeground()))
            {
                IsClicking = false;
                Thread.Sleep(5);
                continue;
            }

            IsClicking = true;
            double cps = Math.Clamp(Cps, MinCps, MaxCps);
            double period = 1000.0 / cps;
            double down = period * Math.Clamp(DutyPercent, MinDuty, MaxDuty) / 100.0;
            bool right = RightButton;

            long start = clock.ElapsedTicks;
            Send(right, true);
            WaitUntil(clock, start, down);
            Send(right, false);
            WaitUntil(clock, start, period);
        }

        IsClicking = false;
    }

    private static void WaitUntil(Stopwatch clock, long start, double targetMs)
    {
        while (true)
        {
            double elapsed = (clock.ElapsedTicks - start) * 1000.0 / Stopwatch.Frequency;
            double left = targetMs - elapsed;
            if (left <= 0) return;
            if (left > 2) Thread.Sleep(1);
            else Thread.SpinWait(40);
        }
    }

    private static void Send(bool right, bool down)
    {
        uint flag = right
            ? (down ? Win32.MOUSEEVENTF_RIGHTDOWN : Win32.MOUSEEVENTF_RIGHTUP)
            : (down ? Win32.MOUSEEVENTF_LEFTDOWN : Win32.MOUSEEVENTF_LEFTUP);

        var inputs = new[]
        {
            new Win32.INPUT
            {
                type = Win32.INPUT_MOUSE,
                U = new Win32.InputUnion
                {
                    mi = new Win32.MOUSEINPUT { dwFlags = flag, dwExtraInfo = Win32.OurTag },
                },
            },
        };
        Win32.SendInput(1, inputs, InputSize);
    }

    public void Dispose()
    {
        _active = false;
        if (!_running) return;
        _running = false;
        _thread?.Join(300);
        Win32.timeEndPeriod(1);
    }
}
