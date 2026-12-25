using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;

public struct PixelRect
{
    public int X;
    public int Y;
    public int Width;
    public int Height;

    public PixelRect(int x, int y, int width, int height)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    public int Right { get { return X + Width; } }
    public int Bottom { get { return Y + Height; } }
    public long Area { get { return (long)Width * Height; } }

    public bool Contains(int x, int y)
    {
        return Width > 0 && Height > 0 && x >= X && x < X + Width && y >= Y && y < Y + Height;
    }

    public PixelRect Inflate(int amount)
    {
        return new PixelRect(X - amount, Y - amount, Width + amount * 2, Height + amount * 2);
    }

    public PixelRect Intersect(PixelRect other)
    {
        int left = Math.Max(X, other.X);
        int top = Math.Max(Y, other.Y);
        int right = Math.Min(Right, other.Right);
        int bottom = Math.Min(Bottom, other.Bottom);
        if (right <= left || bottom <= top) return new PixelRect();
        return new PixelRect(left, top, right - left, bottom - top);
    }

    public static PixelRect FromRectangle(Rectangle r)
    {
        return new PixelRect(r.X, r.Y, r.Width, r.Height);
    }

    public override string ToString()
    {
        return X + "," + Y + "," + Width + "x" + Height;
    }
}

// Pure geometric push-out solver. It moves the rendered cat anchor by the
// smallest feasible offset that removes the overlap with the active input box,
// keeping the anchor inside the monitor working area and preferring the
// previous push direction to avoid side-to-side flicker.
public static class RegionAvoidance
{
    private struct RectD
    {
        public double L, T, R, B;
    }

    private struct Candidate
    {
        public double Dx, Dy;
        public int Dir; // 0 left, 1 right, 2 up, 3 down
        public double Residual;
    }

    public static void ComputeTarget(
        double anchorX, double anchorY,
        double footLeft, double footTop, double footRight, double footBottom,
        PixelRect obstacle,
        int minAnchorX, int maxAnchorX, int minAnchorY, int maxAnchorY,
        double currentOffsetX, double currentOffsetY,
        out double targetX, out double targetY)
    {
        targetX = 0;
        targetY = 0;
        RectD logical = new RectD { L = anchorX + footLeft, T = anchorY + footTop, R = anchorX + footRight, B = anchorY + footBottom };
        if (!Overlaps(logical, obstacle))
            return;

        double dxMin = minAnchorX - anchorX;
        double dxMax = maxAnchorX - anchorX;
        double dyMin = minAnchorY - anchorY;
        double dyMax = maxAnchorY - anchorY;

        var candidates = new Candidate[4];
        candidates[0] = MakeCandidate(0, obstacle.X - logical.R, 0, dxMin, dxMax, dyMin, dyMax, logical, obstacle);
        candidates[1] = MakeCandidate(1, obstacle.Right - logical.L, 0, dxMin, dxMax, dyMin, dyMax, logical, obstacle);
        candidates[2] = MakeCandidate(2, 0, obstacle.Y - logical.B, dxMin, dxMax, dyMin, dyMax, logical, obstacle);
        candidates[3] = MakeCandidate(3, 0, obstacle.Bottom - logical.T, dxMin, dxMax, dyMin, dyMax, logical, obstacle);

        int stickyDir = -1;
        if (Math.Abs(currentOffsetX) > 6.0 || Math.Abs(currentOffsetY) > 6.0)
        {
            if (Math.Abs(currentOffsetX) >= Math.Abs(currentOffsetY))
                stickyDir = currentOffsetX < 0 ? 0 : 1;
            else
                stickyDir = currentOffsetY < 0 ? 2 : 3;
        }

        double bestCost = double.MaxValue;
        int bestDir = -1;
        int stickyFeasible = -1;
        double stickyCost = double.MaxValue;
        for (int i = 0; i < candidates.Length; i++)
        {
            if (candidates[i].Residual > 0.5)
                continue;
            double cost = Math.Abs(candidates[i].Dx) + Math.Abs(candidates[i].Dy);
            if (cost < bestCost)
            {
                bestCost = cost;
                bestDir = i;
            }
            if (i == stickyDir)
            {
                stickyFeasible = i;
                stickyCost = cost;
            }
        }

        int chosen = bestDir;
        if (chosen >= 0 && stickyFeasible >= 0 && stickyCost <= bestCost + 70.0)
            chosen = stickyFeasible;

        if (chosen < 0)
        {
            // The obstacle is too large or touches every screen edge. Move as
            // far as the working area allows toward the side that leaves the
            // least overlap, preferring the previous direction on ties.
            double bestResidual = double.MaxValue;
            for (int i = 0; i < candidates.Length; i++)
            {
                double residual = candidates[i].Residual;
                if (residual < bestResidual - 0.5)
                {
                    bestResidual = residual;
                    chosen = i;
                }
                else if (Math.Abs(residual - bestResidual) <= 0.5 && i == stickyDir)
                {
                    chosen = i;
                }
            }
        }

        if (chosen >= 0)
        {
            targetX = candidates[chosen].Dx;
            targetY = candidates[chosen].Dy;
        }
    }

    private static Candidate MakeCandidate(int dir, double dx, double dy, double dxMin, double dxMax, double dyMin, double dyMax, RectD logical, PixelRect obstacle)
    {
        double clampedDx = Math.Max(dxMin, Math.Min(dxMax, dx));
        double clampedDy = Math.Max(dyMin, Math.Min(dyMax, dy));
        var c = new Candidate { Dir = dir, Dx = clampedDx, Dy = clampedDy };
        RectD moved = new RectD { L = logical.L + clampedDx, T = logical.T + clampedDy, R = logical.R + clampedDx, B = logical.B + clampedDy };
        double overlapX = Math.Max(0.0, Math.Min(moved.R, obstacle.Right) - Math.Max(moved.L, obstacle.X));
        double overlapY = Math.Max(0.0, Math.Min(moved.B, obstacle.Bottom) - Math.Max(moved.T, obstacle.Y));
        c.Residual = overlapX * overlapY;
        return c;
    }

    private static bool Overlaps(RectD r, PixelRect o)
    {
        return r.L < o.Right && r.R > o.X && r.T < o.Bottom && r.B > o.Y;
    }
}

// Background UI Automation + caret provider. All cross-process work happens on
// one dedicated worker thread; the UI thread only reads the latest timestamped
// rectangle. No text or value is ever read: only control type and geometry.
public sealed class ActiveInputTracker : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GUITHREADINFO
    {
        public int cbSize;
        public uint flags;
        public IntPtr hwndActive;
        public IntPtr hwndFocus;
        public IntPtr hwndCapture;
        public IntPtr hwndMenuOwner;
        public IntPtr hwndMoveSize;
        public IntPtr hwndCaret;
        public RECT rcCaret;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetGUIThreadInfo(uint threadId, ref GUITHREADINFO info);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr hWnd, uint flags);

    private readonly object gate = new object();
    private readonly Stopwatch clock;
    private readonly AutoResetEvent wake = new AutoResetEvent(false);
    private readonly Thread worker;
    private readonly int ownPid = Process.GetCurrentProcess().Id;
    private int requested;
    private volatile bool disposed;
    private long lastQueryMs = -1000;
    private bool hasResult;
    private PixelRect result;
    private IntPtr resultForeground;
    private long resultStampMs;
    private string resultSource = "";

    public ActiveInputTracker(Stopwatch sharedClock)
    {
        clock = sharedClock;
        worker = new Thread(Loop);
        worker.IsBackground = true;
        worker.Name = "CatCursorInputRegion";
        worker.Start();
    }

    public void Request()
    {
        if (disposed) return;
        Interlocked.Exchange(ref requested, 1);
        wake.Set();
    }

    public bool TryGetFresh(out PixelRect rect, out IntPtr foreground, out long ageMs, out string source)
    {
        rect = new PixelRect();
        foreground = IntPtr.Zero;
        ageMs = 0;
        source = "";
        lock (gate)
        {
            if (!hasResult) return false;
            long now = clock.ElapsedMilliseconds;
            long age = now - resultStampMs;
            if (age < 0 || age > 1900) return false;
            IntPtr currentForeground = GetForegroundWindow();
            if (currentForeground == IntPtr.Zero || currentForeground != resultForeground) return false;
            rect = result;
            foreground = resultForeground;
            ageMs = age;
            source = resultSource;
            return true;
        }
    }

    private void Loop()
    {
        while (!disposed)
        {
            try { wake.WaitOne(500); }
            catch (ObjectDisposedException) { break; }
            if (disposed) break;
            if (Interlocked.Exchange(ref requested, 0) == 0) continue;

            long wait = 240 - (clock.ElapsedMilliseconds - lastQueryMs);
            if (wait > 0)
            {
                Thread.Sleep((int)wait);
                if (disposed) break;
            }
            lastQueryMs = clock.ElapsedMilliseconds;

            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero) continue;
            uint fgPid;
            uint fgThread = GetWindowThreadProcessId(fg, out fgPid);
            if ((int)fgPid == ownPid) continue;

            bool ok = false;
            PixelRect rect = new PixelRect();
            string source = "";
            try { ok = TryQueryFocused(fg, fgPid, out rect, out source); }
            catch (Exception) { ok = false; }
            if (!ok)
            {
                try { ok = TryQueryCaret(fg, fgThread, out rect, out source); }
                catch (Exception) { ok = false; }
            }
            if (disposed) break;
            if (GetForegroundWindow() != fg) continue;

            lock (gate)
            {
                hasResult = ok;
                if (ok)
                {
                    result = rect;
                    resultForeground = fg;
                    resultStampMs = clock.ElapsedMilliseconds;
                    resultSource = source;
                }
            }
        }
    }

    private bool TryQueryFocused(IntPtr fg, uint fgPid, out PixelRect rect, out string source)
    {
        rect = new PixelRect();
        source = "";
        AutomationElement focused = AutomationElement.FocusedElement;
        if (focused == null) return false;
        ControlType type = focused.Current.ControlType;
        bool edit = type == ControlType.Edit;
        bool document = type == ControlType.Document;
        bool combo = type == ControlType.ComboBox;
        if (!edit && !document && !combo) return false;
        if (focused.Current.IsOffscreen) return false;
        int pid = focused.Current.ProcessId;
        if (pid == ownPid) return false;
        int nativeHandle = focused.Current.NativeWindowHandle;
        if (nativeHandle != 0)
        {
            IntPtr native = new IntPtr(nativeHandle);
            IntPtr root = GetAncestor(native, 2); // GA_ROOT
            if (root != fg && native != fg) return false;
        }
        else if ((uint)pid != fgPid)
        {
            return false;
        }

        var r = focused.Current.BoundingRectangle;
        if (double.IsNaN(r.X) || double.IsNaN(r.Y) || double.IsNaN(r.Width) || double.IsNaN(r.Height) ||
            double.IsInfinity(r.X) || double.IsInfinity(r.Y) || double.IsInfinity(r.Width) || double.IsInfinity(r.Height))
            return false;
        if (r.Width < 24.0 || r.Height < 10.0)
            return false;

        int left = (int)Math.Floor(r.X), top = (int)Math.Floor(r.Y);
        int right = (int)Math.Ceiling(r.X + r.Width), bottom = (int)Math.Ceiling(r.Y + r.Height);
        rect = new PixelRect(left, top, Math.Max(1, right - left), Math.Max(1, bottom - top));

        Rectangle bounds = Screen.FromHandle(fg).Bounds;
        PixelRect monitor = PixelRect.FromRectangle(bounds);
        rect = rect.Intersect(monitor);
        if (rect.Width < 24 || rect.Height < 10) return false;
        double ratio = rect.Area / (double)Math.Max(1L, monitor.Area);
        bool acceptable;
        if (edit)
            acceptable = ratio <= 0.48 && rect.Height <= bounds.Height * 0.65;
        else if (document)
            acceptable = ratio <= 0.30 && rect.Height <= bounds.Height * 0.45;
        else
            acceptable = ratio <= 0.15 && rect.Height <= 300;
        if (!acceptable) return false;

        source = edit ? "uia-edit" : (document ? "uia-document" : "uia-combo");
        return true;
    }

    private bool TryQueryCaret(IntPtr fg, uint fgThread, out PixelRect rect, out string source)
    {
        rect = new PixelRect();
        source = "";
        if (fgThread == 0) return false;
        RECT win;
        if (!GetWindowRect(fg, out win)) return false;
        int winW = win.Right - win.Left, winH = win.Bottom - win.Top;
        if (winW < 120 || winH < 80) return false;

        var info = new GUITHREADINFO();
        info.cbSize = Marshal.SizeOf(typeof(GUITHREADINFO));
        if (!GetGUIThreadInfo(fgThread, ref info)) return false;
        if (info.hwndCaret == IntPtr.Zero) return false;
        RECT c = info.rcCaret;
        int caretH = Math.Max(22, c.Bottom - c.Top + 8);
        int caretX = c.Left;
        int caretY = c.Top + Math.Max(1, c.Bottom - c.Top) / 2;

        Rectangle work = Screen.FromHandle(fg).WorkingArea;
        int bandWidth = Math.Min(Math.Max(340, winW / 2), Math.Max(160, winW - 20));
        int bandHeight = Math.Min(Math.Max(46, caretH + 24), Math.Max(40, work.Height / 3));
        int left = Math.Max(win.Left, Math.Min(win.Right - bandWidth, caretX - bandWidth + 70));
        int top = Math.Max(win.Top, Math.Min(win.Bottom - bandHeight, caretY - bandHeight / 2));
        rect = new PixelRect(left, top, Math.Min(bandWidth, winW), Math.Min(bandHeight, winH)).Intersect(PixelRect.FromRectangle(work));
        if (rect.Width < 24 || rect.Height < 12) return false;
        source = "caret-band";
        return true;
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        try { wake.Set(); } catch (ObjectDisposedException) { }
        wake.Close();
    }
}
