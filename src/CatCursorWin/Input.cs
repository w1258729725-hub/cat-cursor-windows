using System.ComponentModel;
using System.Runtime.InteropServices;

namespace CatCursorWin;

public enum MouseButtonKind
{
    Left,
    Right,
    Middle,
}

public enum ShakeKind
{
    None,
    Soft,
    Hard,
}

/// <summary>
/// Recognises back-and-forth pointer strokes without relying on a fixed axis.
/// A stroke ends when the pointer reverses by a small hysteresis distance from
/// the furthest point of the current leg.
/// </summary>
public sealed class ShakeDetector
{
    private const double Hysteresis = 9.0;
    private const double MinStrokeLength = 22.0;

    private struct Stroke
    {
        public double Dx;
        public double Dy;
        public double Length;
        public double T0;
        public double T1;
    }

    private readonly List<Stroke> _strokes = new();
    private bool _hasLast;
    private bool _hasDirection;
    private double _lastX;
    private double _lastY;
    private double _lastT;
    private double _legStartX;
    private double _legStartY;
    private double _legStartT;
    private double _dirX;
    private double _dirY;
    private double _maxProjection;
    private double _peakTime;
    private double _peakX;
    private double _peakY;
    private double _lastTrigger = -100;

    public void Reset()
    {
        _strokes.Clear();
        _hasLast = false;
        _hasDirection = false;
        _lastTrigger = -100;
    }

    private void ResetLeg(double x, double y, double t)
    {
        _legStartX = x;
        _legStartY = y;
        _legStartT = t;
        _hasDirection = false;
        _dirX = 0;
        _dirY = 0;
        _maxProjection = 0;
        _peakTime = t;
        _peakX = x;
        _peakY = y;
    }

    public ShakeKind Feed(double x, double y, double t)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y) || !double.IsFinite(t))
            return ShakeKind.None;

        if (!_hasLast)
        {
            _hasLast = true;
            _lastX = x;
            _lastY = y;
            _lastT = t;
            ResetLeg(x, y, t);
            return ShakeKind.None;
        }

        double gap = t - _lastT;
        if (gap > 0.32 || gap < -0.05)
        {
            _lastX = x;
            _lastY = y;
            _lastT = t;
            ResetLeg(x, y, t);
            return ShakeKind.None;
        }
        if (gap < 0.0001)
            return ShakeKind.None;

        double stepX = x - _lastX;
        double stepY = y - _lastY;
        double step = Math.Sqrt(stepX * stepX + stepY * stepY);
        _lastX = x;
        _lastY = y;
        _lastT = t;
        if (step < 0.65)
            return ShakeKind.None;

        if (!_hasDirection)
        {
            double baseX = x - _legStartX;
            double baseY = y - _legStartY;
            double baseLen = Math.Sqrt(baseX * baseX + baseY * baseY);
            if (baseLen < 4.0)
                return ShakeKind.None;
            _dirX = baseX / baseLen;
            _dirY = baseY / baseLen;
            _hasDirection = true;
            _maxProjection = baseLen;
            _peakTime = t;
            _peakX = x;
            _peakY = y;
            return Evaluate(t);
        }

        double rx = x - _legStartX;
        double ry = y - _legStartY;
        double projection = rx * _dirX + ry * _dirY;
        if (projection >= _maxProjection - 0.05)
        {
            if (projection > _maxProjection)
            {
                _maxProjection = projection;
                _peakTime = t;
                _peakX = x;
                _peakY = y;
            }
            return Evaluate(t);
        }

        double back = _maxProjection - projection;
        if (back < Hysteresis)
            return Evaluate(t);

        double len = _maxProjection;
        if (len >= MinStrokeLength)
        {
            _strokes.Add(new Stroke
            {
                Dx = _peakX - _legStartX,
                Dy = _peakY - _legStartY,
                Length = len,
                T0 = _legStartT,
                T1 = _peakTime,
            });
            if (_strokes.Count > 12)
                _strokes.RemoveRange(0, _strokes.Count - 12);
        }

        double nx = x - _peakX;
        double ny = y - _peakY;
        double nextLen = Math.Sqrt(nx * nx + ny * ny);
        _legStartX = _peakX;
        _legStartY = _peakY;
        _legStartT = _peakTime;
        _hasDirection = nextLen > 1e-4;
        if (_hasDirection)
        {
            _dirX = nx / nextLen;
            _dirY = ny / nextLen;
            _maxProjection = nextLen;
            _peakTime = t;
            _peakX = x;
            _peakY = y;
        }
        else
        {
            ResetLeg(x, y, t);
        }

        return Evaluate(t);
    }

    private ShakeKind Evaluate(double now)
    {
        if (now - _lastTrigger < 1.6)
            return ShakeKind.None;
        int n = _strokes.Count;
        if (n < 3)
            return ShakeKind.None;

        if (n >= 4)
        {
            var s = _strokes.GetRange(n - 4, 4);
            double span = s[3].T1 - s[0].T0;
            double total = 0, min = double.MaxValue, max = 0;
            foreach (var stroke in s)
            {
                total += stroke.Length;
                min = Math.Min(min, stroke.Length);
                max = Math.Max(max, stroke.Length);
            }
            double dot = Math.Abs(s[0].Dx * s[3].Dx + s[0].Dy * s[3].Dy) / (s[0].Length * s[3].Length);
            if (span > 0.05 && span <= 1.25 &&
                s.TrueForAll(stroke => stroke.Length >= 50) &&
                total / span >= 950 &&
                min / max >= 0.2 &&
                dot >= 0.84)
            {
                _lastTrigger = now;
                _strokes.Clear();
                return ShakeKind.Hard;
            }
        }

        {
            var s = _strokes.GetRange(n - 3, 3);
            double span = s[2].T1 - s[0].T0;
            double total = 0, min = double.MaxValue, max = 0;
            foreach (var stroke in s)
            {
                total += stroke.Length;
                min = Math.Min(min, stroke.Length);
                max = Math.Max(max, stroke.Length);
            }
            double dot = Math.Abs(s[0].Dx * s[2].Dx + s[0].Dy * s[2].Dy) / (s[0].Length * s[2].Length);
            double averageSpeed = span > 0 ? total / span : 0;
            if (now - s[2].T1 <= 0.48 &&
                span >= 0.2 && span <= 2.35 &&
                s.TrueForAll(stroke => stroke.Length >= MinStrokeLength && stroke.Length <= 210) &&
                averageSpeed >= 100 && averageSpeed < 1050 &&
                min / max >= 0.26 &&
                dot >= 0.8)
            {
                _lastTrigger = now;
                _strokes.Clear();
                return ShakeKind.Soft;
            }
        }

        return ShakeKind.None;
    }
}

/// <summary>
/// Process-wide low-level mouse hook. The callback only forwards data; it never
/// suppresses an event, so normal clicks still reach whatever is under the pointer.
/// </summary>
public sealed class GlobalMouseHook : IDisposable
{
    private const int WH_MOUSE_LL = 14;
    private const int WM_MOUSEMOVE = 0x0200;
    private const int WM_LBUTTONDOWN = 0x0201;
    private const int WM_LBUTTONUP = 0x0202;
    private const int WM_RBUTTONDOWN = 0x0204;
    private const int WM_RBUTTONUP = 0x0205;
    private const int WM_MBUTTONDOWN = 0x0207;
    private const int WM_MBUTTONUP = 0x0208;
    private const int WM_MOUSEWHEEL = 0x020A;

    private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

    private readonly HookProc _proc;
    private IntPtr _hook;
    private bool _disposed;

    public event Action<int, int>? MouseMove;
    public event Action<MouseButtonKind, int, int>? MouseDown;
    public event Action<MouseButtonKind, int, int>? MouseUp;
    public event Action<int, int, int>? Wheel;

    public bool Installed => _hook != IntPtr.Zero;
    public int LastError { get; private set; }

    public GlobalMouseHook()
    {
        _proc = HookCallback;
    }

    public bool Install()
    {
        if (_disposed || _hook != IntPtr.Zero)
            return _hook != IntPtr.Zero;
        _hook = SetWindowsHookEx(WH_MOUSE_LL, _proc, GetModuleHandle(null), 0);
        if (_hook == IntPtr.Zero)
            LastError = Marshal.GetLastWin32Error();
        return _hook != IntPtr.Zero;
    }

    public void Uninstall()
    {
        if (_hook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int x = Marshal.ReadInt32(lParam, 0);
            int y = Marshal.ReadInt32(lParam, 4);
            switch ((int)wParam)
            {
                case WM_MOUSEMOVE:
                    MouseMove?.Invoke(x, y);
                    break;
                case WM_LBUTTONDOWN:
                    MouseDown?.Invoke(MouseButtonKind.Left, x, y);
                    break;
                case WM_LBUTTONUP:
                    MouseUp?.Invoke(MouseButtonKind.Left, x, y);
                    break;
                case WM_RBUTTONDOWN:
                    MouseDown?.Invoke(MouseButtonKind.Right, x, y);
                    break;
                case WM_RBUTTONUP:
                    MouseUp?.Invoke(MouseButtonKind.Right, x, y);
                    break;
                case WM_MBUTTONDOWN:
                    MouseDown?.Invoke(MouseButtonKind.Middle, x, y);
                    break;
                case WM_MBUTTONUP:
                    MouseUp?.Invoke(MouseButtonKind.Middle, x, y);
                    break;
                case WM_MOUSEWHEEL:
                    int delta = unchecked((short)((Marshal.ReadInt32(lParam, 8) >> 16) & 0xFFFF));
                    if (delta != 0)
                        Wheel?.Invoke(x, y, delta);
                    break;
            }
        }
        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        Uninstall();
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);
}
