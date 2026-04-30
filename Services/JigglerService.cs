using MouseJiggler.Models;

namespace MouseJiggler.Services;

public class JigglerService
{
    private CancellationTokenSource? _cts;
    private readonly Random _random = new();
    private int _windowIndex;

    public bool IsRunning => _cts is { IsCancellationRequested: false };

    public event Action? AutoStopped;

    public void Start(
        IEnumerable<WindowItem> windowSource,
        bool useRandomInterval,
        double fixedSeconds,
        double minSeconds,
        double maxSeconds)
    {
        Stop();
        _cts = new CancellationTokenSource();
        _windowIndex = 0;
        var token = _cts.Token;

        Task.Run(async () =>
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    List<WindowItem> selected;
                    try { selected = windowSource.Where(w => w.IsSelected).ToList(); }
                    catch (InvalidOperationException) { selected = []; }

                    // Switch window and get its rect
                    Win32Api.RECT targetRect = FullScreenRect();
                    if (selected.Count > 0)
                    {
                        var target = selected[_windowIndex % selected.Count];
                        _windowIndex++;
                        Win32Api.ForceForeground(target.Handle);
                        if (Win32Api.GetWindowRect(target.Handle, out var wr) && IsValidRect(wr))
                            targetRect = wr;
                    }

                    // Pick destination within window area
                    Win32Api.GetCursorPos(out var start);
                    var (destX, destY) = RandomPointIn(targetRect);

                    // Animate bezier curve
                    bool stopped = await MoveBezier(start.x, start.y, destX, destY, token);
                    if (stopped)
                    {
                        MainThread.BeginInvokeOnMainThread(() => AutoStopped?.Invoke());
                        return;
                    }

                    // Idle wait — check ESC + manual mouse move every 200ms
                    double delay = useRandomInterval
                        ? minSeconds + _random.NextDouble() * (maxSeconds - minSeconds)
                        : fixedSeconds;

                    double remaining = Math.Max(delay, 0.5);
                    while (remaining > 0 && !token.IsCancellationRequested)
                    {
                        double chunk = Math.Min(0.2, remaining);
                        await Task.Delay(TimeSpan.FromSeconds(chunk), token);
                        remaining -= chunk;

                        if (IsEscPressed() || MouseMoved(destX, destY))
                        {
                            MainThread.BeginInvokeOnMainThread(() => AutoStopped?.Invoke());
                            return;
                        }
                    }
                }
            }
            catch (OperationCanceledException) { }
        }, token);
    }

    // Returns true if the loop should stop (ESC pressed or token cancelled mid-move)
    private async Task<bool> MoveBezier(int x0, int y0, int x2, int y2, CancellationToken token)
    {
        int midX = (x0 + x2) / 2;
        int midY = (y0 + y2) / 2;
        int dist = (int)Math.Sqrt(Math.Pow(x2 - x0, 2) + Math.Pow(y2 - y0, 2));
        int offset = Math.Max(80, dist / 3);

        int x1 = midX + _random.Next(-offset, offset);
        int y1 = midY + _random.Next(-offset, offset);

        const int steps = 50;
        const int stepMs = 16; // ~60fps, ~800ms total

        for (int i = 0; i <= steps; i++)
        {
            if (token.IsCancellationRequested) return true;
            if (IsEscPressed()) return true;

            double t = (double)i / steps;
            double te = EaseInOut(t);

            int x = (int)((1 - te) * (1 - te) * x0 + 2 * (1 - te) * te * x1 + te * te * x2);
            int y = (int)((1 - te) * (1 - te) * y0 + 2 * (1 - te) * te * y1 + te * te * y2);

            Win32Api.SetCursorPos(x, y);
            await Task.Delay(stepMs, token);
        }

        return false;
    }

    private static double EaseInOut(double t) =>
        t < 0.5 ? 2 * t * t : 1 - Math.Pow(-2 * t + 2, 2) / 2;

    private static bool IsEscPressed() =>
        (Win32Api.GetAsyncKeyState(Win32Api.VK_ESCAPE) & 0x8000) != 0;

    private static bool MouseMoved(int expectedX, int expectedY)
    {
        Win32Api.GetCursorPos(out var pos);
        return Math.Abs(pos.x - expectedX) > 10 || Math.Abs(pos.y - expectedY) > 10;
    }

    private (int x, int y) RandomPointIn(Win32Api.RECT r)
    {
        const int margin = 40;
        int left = r.left + margin;
        int top = r.top + margin;
        int right = r.right - margin;
        int bottom = r.bottom - margin;

        if (right <= left) { left = r.left; right = r.right; }
        if (bottom <= top) { top = r.top; bottom = r.bottom; }

        return (_random.Next(left, right), _random.Next(top, bottom));
    }

    private static Win32Api.RECT FullScreenRect() => new()
    {
        left = 0, top = 0,
        right = Win32Api.GetSystemMetrics(Win32Api.SM_CXSCREEN),
        bottom = Win32Api.GetSystemMetrics(Win32Api.SM_CYSCREEN)
    };

    // A minimized window reports a rect around -32000, -32000
    private static bool IsValidRect(Win32Api.RECT r) =>
        r.left > -1000 && r.top > -1000 && r.right > r.left && r.bottom > r.top;

    public void Stop()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
        _windowIndex = 0;
    }
}
