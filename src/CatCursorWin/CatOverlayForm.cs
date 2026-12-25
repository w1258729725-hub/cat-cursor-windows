using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security;
using Microsoft.Win32;

namespace CatCursorWin;

/// <summary>
/// Per-pixel-alpha, topmost, click-through overlay. A low-level mouse hook feeds
/// the behaviour controller; GDI+ draws into a DIB and UpdateLayeredWindow moves
/// the transparent window without ever taking focus or blocking clicks.
/// </summary>
internal sealed class CatOverlayForm : Form
{
    private const int ViewW = 760;
    private const int ViewH = 560;
    private const float CenterX = 380f;
    private const float CenterY = 280f;
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValueName = "CatCursorWin";

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 12 };
    private readonly CatController _controller;
    private readonly ShakeDetector _shake = new();
    private readonly YarnBall _ball = new();
    private readonly CatRenderer _renderer = new();
    private readonly SynthAudio _audio = new();
    private readonly AppSettings _settings;
    private readonly GlobalMouseHook _hook = new();
    private readonly Queue<ShakeKind> _shakeQueue = new();
    private readonly Queue<Cue> _manualCues = new();
    private readonly Rectangle _virtualScreen = SystemInformation.VirtualScreen;
    private readonly Dictionary<ToolStripMenuItem, double> _sizeItems = new();
    private readonly List<ToolStripMenuItem> _allCheckItems = new();

    private NotifyIcon? _tray;
    private Icon? _trayIcon;
    private ContextMenuStrip? _menu;
    private ToolStripMenuItem? _showItem;
    private ToolStripMenuItem? _blackItem;
    private ToolStripMenuItem? _orangeItem;
    private ToolStripMenuItem? _soundItem;
    private ToolStripMenuItem? _ballItem;
    private ToolStripMenuItem? _autoItem;

    private IntPtr _screenDc;
    private IntPtr _memDc;
    private IntPtr _hBitmap;
    private IntPtr _oldBitmap;
    private IntPtr _bits;
    private Bitmap? _bitmap;
    private Graphics? _gfx;
    private bool _surfacesReady;

    private int _pointerX;
    private int _pointerY;
    private double _lastTickTime;
    private bool _tickClockValid;
    private bool _isVisible = true;
    private bool _reallyExit;
    private bool _ballDragging;
    private double _lastShakeHandled = -100;
    private int _tickErrors;
    private bool _lastLayeredOk = true;
    private int _lastLayeredError;

    internal int TickCount { get; private set; }
    internal int RenderCount { get; private set; }
    internal bool SurfacesReady => _surfacesReady;
    internal bool HookInstalled => _hook.Installed;
    internal string? LastError { get; private set; }
    internal bool LastLayeredOk => _lastLayeredOk;
    internal int LastLayeredError => _lastLayeredError;

    public CatOverlayForm()
    {
        _settings = SettingsStore.Load();

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        ControlBox = false;
        MinimizeBox = false;
        MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.None;
        Text = "Cat Cursor Windows";
        BackColor = Color.Black;
        Size = new Size(ViewW, ViewH);
        Bounds = new Rectangle(_virtualScreen.Left - 200, _virtualScreen.Top - 200, ViewW, ViewH);

        GetCursorPosSafe(out int px, out int py);
        _pointerX = px;
        _pointerY = py;
        double heading = -0.4;
        double standoff = CatController.Standoff * _settings.Scale;
        double startX = px - Math.Cos(heading) * standoff;
        double startY = py - Math.Sin(heading) * standoff;
        double now = ClockNow();
        _controller = new CatController(startX, startY, px, py, heading, _settings.Scale, now);
        _controller.SetPointer(px, py, now);
        _ball.ResetNear(_controller.X, _controller.Y, _controller.Heading, _settings.Scale, _virtualScreen);

        _hook.MouseMove += OnHookMove;
        _hook.MouseDown += OnHookDown;
        _hook.MouseUp += OnHookUp;
        _hook.Wheel += OnHookWheel;
        _timer.Tick += OnTick;

        SetupTray();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= NativeMethods.WS_EX_LAYERED | NativeMethods.WS_EX_TRANSPARENT |
                          NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WM_MOUSEACTIVATE)
        {
            m.Result = (IntPtr)NativeMethods.MA_NOACTIVATE;
            return;
        }
        if (m.Msg == NativeMethods.WM_NCHITTEST)
        {
            m.Result = (IntPtr)NativeMethods.HTTRANSPARENT;
            return;
        }
        base.WndProc(ref m);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        IntPtr style = NativeMethods.GetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE);
        long value = style.ToInt64() |
                     NativeMethods.WS_EX_LAYERED | NativeMethods.WS_EX_TRANSPARENT |
                     NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
        NativeMethods.SetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE, new IntPtr(value));
        CreateSurfaces();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _hook.Install();
        if (_tray != null)
            _tray.Text = _hook.Installed ? "Cat Cursor Windows — 跟随鼠标的小猫" : "Cat Cursor Windows（点击手势不可用）";
        _lastTickTime = ClockNow();
        _tickClockValid = true;
        _timer.Start();
        RenderFrame();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_reallyExit && e.CloseReason != CloseReason.WindowsShutDown && e.CloseReason != CloseReason.TaskManagerClosing)
        {
            e.Cancel = true;
            SetVisible(false);
            return;
        }
        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _timer.Stop();
        _hook.Dispose();
        _timer.Dispose();
        if (_tray != null)
        {
            _tray.Visible = false;
            _tray.Dispose();
            _tray = null;
        }
        _trayIcon?.Dispose();
        _trayIcon = null;
        _menu?.Dispose();
        _menu = null;
        _audio.Dispose();
        _renderer.Dispose();
        ReleaseSurfaces();
        base.OnFormClosed(e);
    }

    private double ClockNow() => _clock.Elapsed.TotalSeconds;

    private static void GetCursorPosSafe(out int x, out int y)
    {
        if (NativeMethods.GetCursorPos(out var p))
        {
            x = p.X;
            y = p.Y;
        }
        else
        {
            x = 200;
            y = 200;
        }
    }

    // ------------------------------------------------------------------ GDI / layered surface

    private void CreateSurfaces()
    {
        if (_surfacesReady)
            return;
        _screenDc = NativeMethods.GetDC(IntPtr.Zero);
        _memDc = NativeMethods.CreateCompatibleDC(_screenDc);
        var bmi = new NativeMethods.BITMAPINFO
        {
            biSize = Marshal.SizeOf<NativeMethods.BITMAPINFO>(),
            biWidth = ViewW,
            biHeight = -ViewH,
            biPlanes = 1,
            biBitCount = 32,
            biCompression = 0,
        };
        _hBitmap = NativeMethods.CreateDIBSection(_memDc, ref bmi, 0, out _bits, IntPtr.Zero, 0);
        _oldBitmap = NativeMethods.SelectObject(_memDc, _hBitmap);
        _bitmap = new Bitmap(ViewW, ViewH, ViewW * 4, PixelFormat.Format32bppPArgb, _bits);
        _gfx = Graphics.FromImage(_bitmap);
        _gfx.SmoothingMode = SmoothingMode.AntiAlias;
        _gfx.PixelOffsetMode = PixelOffsetMode.HighQuality;
        _gfx.InterpolationMode = InterpolationMode.HighQualityBicubic;
        _surfacesReady = true;
    }

    private void ReleaseSurfaces()
    {
        if (!_surfacesReady)
            return;
        _surfacesReady = false;
        _gfx?.Dispose();
        _gfx = null;
        _bitmap?.Dispose();
        _bitmap = null;
        if (_memDc != IntPtr.Zero)
        {
            if (_oldBitmap != IntPtr.Zero)
                NativeMethods.SelectObject(_memDc, _oldBitmap);
            if (_hBitmap != IntPtr.Zero)
                NativeMethods.DeleteObject(_hBitmap);
            NativeMethods.DeleteDC(_memDc);
        }
        if (_screenDc != IntPtr.Zero)
            NativeMethods.ReleaseDC(IntPtr.Zero, _screenDc);
        _screenDc = _memDc = _hBitmap = _oldBitmap = _bits = IntPtr.Zero;
    }

    private void RenderFrame()
    {
        if (!_surfacesReady || _gfx == null || !IsHandleCreated)
            return;

        int originX = (int)Math.Round(_controller.X - CenterX);
        int originY = (int)Math.Round(_controller.Y - CenterY);
        float cx = (float)(_controller.X - originX);
        float cy = (float)(_controller.Y - originY);

        _gfx.CompositingMode = CompositingMode.SourceCopy;
        _gfx.Clear(Color.Transparent);
        _gfx.CompositingMode = CompositingMode.SourceOver;
        _gfx.ResetTransform();
        _gfx.SmoothingMode = SmoothingMode.AntiAlias;
        _gfx.PixelOffsetMode = PixelOffsetMode.HighQuality;

        var frame = _controller.MakeFrame();
        float scale = (float)_settings.Scale;

        if (_settings.ShowBall && !_ball.Held)
            DrawBallAt(originX, originY);
        _renderer.DrawCat(_gfx, cx, cy, frame, _settings.Coat, scale);
        if (_settings.ShowBall && _ball.Held)
            DrawBallAt(originX, originY);
        _gfx.Flush(FlushIntention.Sync);

        var dst = new NativeMethods.POINT { X = originX, Y = originY };
        var size = new NativeMethods.SIZE { CX = ViewW, CY = ViewH };
        var src = new NativeMethods.POINT { X = 0, Y = 0 };
        var blend = new NativeMethods.BLENDFUNCTION
        {
            BlendOp = NativeMethods.AC_SRC_OVER,
            BlendFlags = 0,
            SourceConstantAlpha = 255,
            AlphaFormat = NativeMethods.AC_SRC_ALPHA,
        };
        _lastLayeredOk = NativeMethods.UpdateLayeredWindow(
            Handle, _screenDc, ref dst, ref size, _memDc, ref src, 0, ref blend, NativeMethods.ULW_ALPHA);
        _lastLayeredError = _lastLayeredOk ? 0 : Marshal.GetLastWin32Error();
        RenderCount++;
    }

    private void DrawBallAt(int originX, int originY)
    {
        float bx = (float)(_ball.X - originX);
        float by = (float)(_ball.Y - originY);
        if (bx < -80f || bx > ViewW + 80f || by < -80f || by > ViewH + 80f)
            return;
        _renderer.DrawBall(_gfx!, bx, by, (float)_ball.Radius, _ball.Rotation);
    }

    // ------------------------------------------------------------------ input

    private void OnHookMove(int x, int y)
    {
        if (_isVisible)
            OnPointerMoved(x, y);
    }

    private void OnHookDown(MouseButtonKind button, int x, int y)
    {
        if (!_isVisible)
            return;
        OnPointerMoved(x, y);
        double now = ClockNow();
        if (button == MouseButtonKind.Left && _settings.ShowBall && _ball.IsNear(x, y, 2) && !_ball.Held)
        {
            if (_ball.BeginDrag(x, y))
            {
                _ballDragging = true;
                _controller.BeginBallDrag(now);
                return;
            }
        }
        _controller.OnButtonDown(button, now);
        if (button == MouseButtonKind.Left && _settings.ShowBall && !_ball.Held)
            TrySwatBall(x, y);
    }

    private void OnHookUp(MouseButtonKind button, int x, int y)
    {
        if (!_isVisible)
            return;
        OnPointerMoved(x, y);
        double now = ClockNow();
        if (_ballDragging && button == MouseButtonKind.Left)
        {
            _ballDragging = false;
            _ball.EndDrag();
            _controller.EndBallDrag();
            return;
        }
        _controller.OnButtonUp(button, now);
    }

    private void OnHookWheel(int x, int y, int delta)
    {
        if (!_isVisible)
            return;
        OnPointerMoved(x, y);
        _controller.OnScroll(delta, ClockNow());
    }

    private void OnPointerMoved(int x, int y)
    {
        double now = ClockNow();
        if (x == _pointerX && y == _pointerY)
            return;
        _pointerX = x;
        _pointerY = y;
        _controller.SetPointer(x, y, now);
        var kind = _shake.Feed(x, y, now);
        if (kind != ShakeKind.None)
        {
            _shake.Reset();
            if (now - _lastShakeHandled > 1.7)
            {
                _lastShakeHandled = now;
                _shakeQueue.Enqueue(kind);
            }
        }
    }

    private void TrySwatBall(int pointerX, int pointerY)
    {
        double dx = _ball.X - _controller.X;
        double dy = _ball.Y - _controller.Y;
        double dist = Math.Sqrt(dx * dx + dy * dy);
        if (dist > 215 || dist < 0.01 || !_ball.IsNear(pointerX, pointerY, 14))
            return;
        double ux = dx / dist;
        double uy = dy / dist;
        _ball.Push(ux * 760, uy * 760);
        _manualCues.Enqueue(Cue.Pat);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        try
        {
            if (!_isVisible)
                return;
            TickCount++;
            double now = ClockNow();
            double dt = _tickClockValid ? now - _lastTickTime : 1.0 / 60.0;
            if (dt <= 0 || dt > 0.25)
                dt = 1.0 / 60.0;
            _lastTickTime = now;
            _tickClockValid = true;

            if (NativeMethods.GetCursorPos(out var p))
                OnPointerMoved(p.X, p.Y);
            _controller.SetPointer(_pointerX, _pointerY, now);

            while (_shakeQueue.Count > 0)
            {
                var kind = _shakeQueue.Dequeue();
                if (kind == ShakeKind.Hard)
                    _controller.StartSpinFall(now);
                else if (kind == ShakeKind.Soft)
                    _controller.StartPurr(now);
            }

            if (_ballDragging)
                _ball.DragTo(_pointerX, _pointerY, dt);

            _controller.Update(dt, now);
            _ball.Update(dt, _virtualScreen);
        foreach (var cue in _controller.DrainCues())
        {
            if (_settings.Sound)
                _audio.Play(cue);
        }
        while (_manualCues.Count > 0)
        {
            var cue = _manualCues.Dequeue();
            if (_settings.Sound)
                _audio.Play(cue);
        }
        RenderFrame();
        }
        catch (Exception ex)
        {
            LastError = ex.ToString();
            _tickErrors++;
            if (_tickErrors >= 3)
                _timer.Stop();
        }
    }

    internal string Diagnostics()
    {
        long exStyle = IsHandleCreated ? NativeMethods.GetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE).ToInt64() : 0;
        return string.Join(Environment.NewLine, new[]
        {
            $"tickCount={TickCount}",
            $"renderCount={RenderCount}",
            $"surfacesReady={SurfacesReady}",
            $"hookInstalled={HookInstalled}",
            $"hookError={_hook.LastError}",
            $"lastLayeredOk={LastLayeredOk}",
            $"lastLayeredError={LastLayeredError}",
            $"isVisible={_isVisible}",
            $"state={_controller.State}",
            $"position={_controller.X:F1},{_controller.Y:F1}",
            $"virtualScreen={_virtualScreen}",
            $"formBounds={Bounds}",
            $"exStyle=0x{exStyle:X}",
            $"lastError={(LastError ?? "(none)").Replace(Environment.NewLine, " | ")}",
        });
    }

    internal void SaveLastSurface(string path)
    {
        if (_bitmap != null)
            _bitmap.Save(path, ImageFormat.Png);
    }

    internal void StopForTest()
    {
        _reallyExit = true;
        _timer.Stop();
        _hook.Dispose();
        if (_tray != null)
            _tray.Visible = false;
        Close();
    }

    // ------------------------------------------------------------------ tray UI

    private void SetupTray()
    {
        _trayIcon = LoadTrayIcon();
        _tray = new NotifyIcon
        {
            Icon = _trayIcon,
            Text = "Cat Cursor Windows — 跟随鼠标的小猫",
            Visible = true,
        };
        _menu = new ContextMenuStrip
        {
            ShowImageMargin = false,
            ShowCheckMargin = true,
        };
        _tray.ContextMenuStrip = _menu;

        _showItem = new ToolStripMenuItem("隐藏小猫");
        _showItem.Click += (_, _) => SetVisible(!_isVisible);
        _menu.Items.Add(_showItem);

        var near = new ToolStripMenuItem("把小猫叫到鼠标旁");
        near.Click += (_, _) => SummonCatNearPointer();
        _menu.Items.Add(near);
        _menu.Items.Add(new ToolStripSeparator());

        var coatMenu = new ToolStripMenuItem("毛色");
        _blackItem = new ToolStripMenuItem("黑猫") { CheckOnClick = true };
        _orangeItem = new ToolStripMenuItem("橘猫") { CheckOnClick = true };
        _blackItem.Click += (_, _) => SetCoat("black");
        _orangeItem.Click += (_, _) => SetCoat("orange");
        _allCheckItems.Add(_blackItem);
        _allCheckItems.Add(_orangeItem);
        coatMenu.DropDownItems.Add(_blackItem);
        coatMenu.DropDownItems.Add(_orangeItem);
        _menu.Items.Add(coatMenu);

        var sizeMenu = new ToolStripMenuItem("大小");
        foreach (var (label, value) in new[] { ("小 (0.8×)", 0.8), ("标准 (1.0×)", 1.0), ("大 (1.25×)", 1.25), ("特大 (1.5×)", 1.5) })
        {
            var item = new ToolStripMenuItem(label) { CheckOnClick = true };
            item.Click += (_, _) => SetScale(value);
            _sizeItems[item] = value;
            _allCheckItems.Add(item);
            sizeMenu.DropDownItems.Add(item);
        }
        _menu.Items.Add(sizeMenu);

        var animMenu = new ToolStripMenuItem("动画预览");
        AddPreview(animMenu, "左爪拍一下", CatState.PawLeft);
        AddPreview(animMenu, "右爪拍一下", CatState.PawRight);
        AddPreview(animMenu, "双爪一起拍", CatState.PawBoth);
        animMenu.DropDownItems.Add(new ToolStripSeparator());
        AddPreview(animMenu, "滚一圈", CatState.Roll);
        AddPreview(animMenu, "呼噜转圈", CatState.Purr);
        AddPreview(animMenu, "转晕摔倒", CatState.SpinFall);
        AddPreview(animMenu, "伸个懒腰", CatState.Stretch);
        AddPreview(animMenu, "喵一声", CatState.Meow);
        AddPreview(animMenu, "趴下睡觉", CatState.Sleep);
        _menu.Items.Add(animMenu);

        var ballMenu = new ToolStripMenuItem("毛线球");
        _ballItem = new ToolStripMenuItem("显示毛线球") { CheckOnClick = true };
        _ballItem.Click += (_, _) =>
        {
            _settings.ShowBall = _ballItem.Checked;
            if (_settings.ShowBall)
                _ball.ResetNear(_controller.X, _controller.Y, _controller.Heading, _settings.Scale, _virtualScreen);
            SettingsStore.Save(_settings);
        };
        _allCheckItems.Add(_ballItem);
        ballMenu.DropDownItems.Add(_ballItem);
        var ballHere = new ToolStripMenuItem("把毛线球放到小猫身旁");
        ballHere.Click += (_, _) =>
        {
            _settings.ShowBall = true;
            _ball.ResetNear(_controller.X, _controller.Y, _controller.Heading, _settings.Scale, _virtualScreen);
            SettingsStore.Save(_settings);
        };
        ballMenu.DropDownItems.Add(ballHere);
        _menu.Items.Add(ballMenu);

        _soundItem = new ToolStripMenuItem("声音") { CheckOnClick = true };
        _soundItem.Click += (_, _) =>
        {
            _settings.Sound = _soundItem.Checked;
            SettingsStore.Save(_settings);
            if (_settings.Sound)
                _audio.Play(Cue.Meow);
        };
        _allCheckItems.Add(_soundItem);
        _menu.Items.Add(_soundItem);

        _autoItem = new ToolStripMenuItem("开机自启动") { CheckOnClick = true };
        _autoItem.Click += (_, _) =>
        {
            try
            {
                SetAutoStart(_autoItem.Checked);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or SecurityException or IOException)
            {
                MessageBox.Show("无法修改开机启动项：" + ex.Message, "Cat Cursor Windows", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                RefreshMenuState();
            }
        };
        _allCheckItems.Add(_autoItem);
        _menu.Items.Add(_autoItem);

        _menu.Items.Add(new ToolStripSeparator());
        var help = new ToolStripMenuItem("使用说明");
        help.Click += (_, _) => ShowHelp();
        _menu.Items.Add(help);
        var exit = new ToolStripMenuItem("退出");
        exit.Click += (_, _) => ExitApp();
        _menu.Items.Add(exit);

        _menu.Opening += (_, _) => RefreshMenuState();
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                _menu.Show(Cursor.Position);
        };
        RefreshMenuState();
    }

    private void AddPreview(ToolStripMenuItem parent, string label, CatState state)
    {
        var item = new ToolStripMenuItem(label);
        item.Click += (_, _) =>
        {
            if (!_isVisible)
                SetVisible(true);
            double now = ClockNow();
            _controller.SnapNear(_pointerX, _pointerY, now);
            _ball.ResetNear(_controller.X, _controller.Y, _controller.Heading, _settings.Scale, _virtualScreen);
            _controller.Preview(state, now);
            _shake.Reset();
        };
        parent.DropDownItems.Add(item);
    }

    private static Icon LoadTrayIcon()
    {
        try
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("cat.ico");
            if (stream != null)
            {
                using var icon = new Icon(stream, SystemInformation.SmallIconSize);
                return (Icon)icon.Clone();
            }
        }
        catch (Exception ex) when (ex is IOException or ArgumentException)
        {
            // Fall back to the stock application icon if the embedded icon is unavailable.
        }
        return (Icon)SystemIcons.Application.Clone();
    }

    private void RefreshMenuState()
    {
        if (_menu == null)
            return;
        if (_showItem != null)
            _showItem.Text = _isVisible ? "隐藏小猫" : "显示小猫";
        if (_blackItem != null)
            _blackItem.Checked = _settings.Coat == "black";
        if (_orangeItem != null)
            _orangeItem.Checked = _settings.Coat == "orange";
        foreach (var kv in _sizeItems)
            kv.Key.Checked = Math.Abs(kv.Value - _settings.Scale) < 0.01;
        if (_soundItem != null)
            _soundItem.Checked = _settings.Sound;
        if (_ballItem != null)
            _ballItem.Checked = _settings.ShowBall;
        if (_autoItem != null)
            _autoItem.Checked = IsAutoStartEnabled();
    }

    private void SetCoat(string coat)
    {
        if (_settings.Coat == coat)
        {
            RefreshMenuState();
            return;
        }
        _settings.Coat = coat;
        SettingsStore.Save(_settings);
        RefreshMenuState();
        if (_settings.Sound)
            _audio.Play(Cue.Meow);
    }

    private void SetScale(double scale)
    {
        _settings.Scale = Math.Clamp(scale, 0.7, 1.6);
        _controller.VisualScale = _settings.Scale;
        SettingsStore.Save(_settings);
        RefreshMenuState();
    }

    private void SummonCatNearPointer()
    {
        if (!_isVisible)
            SetVisible(true);
        GetCursorPosSafe(out int px, out int py);
        _pointerX = px;
        _pointerY = py;
        _controller.SnapNear(px, py, ClockNow());
        _ball.ResetNear(_controller.X, _controller.Y, _controller.Heading, _settings.Scale, _virtualScreen);
        _shake.Reset();
        if (_tray != null)
            _tray.Text = _hook.Installed ? "Cat Cursor Windows — 跟随鼠标的小猫" : "Cat Cursor Windows（点击手势不可用）";
    }

    private void SetVisible(bool show)
    {
        if (show == _isVisible)
            return;
        _isVisible = show;
        if (show)
        {
            Show();
            TopMost = true;
            if (!_hook.Installed)
                _hook.Install();
            _tickClockValid = false;
            _timer.Start();
        }
        else
        {
            _timer.Stop();
            _hook.Uninstall();
            Hide();
            if (_ballDragging)
            {
                _ballDragging = false;
                _ball.EndDrag();
                _controller.EndBallDrag();
            }
        }
        RefreshMenuState();
    }

    private void ExitApp()
    {
        _reallyExit = true;
        _timer.Stop();
        _hook.Dispose();
        if (_tray != null)
            _tray.Visible = false;
        Close();
        Application.Exit();
    }

    private void ShowHelp()
    {
        const string text =
            "Cat Cursor Windows\n\n" +
            "· 移动鼠标：小猫会跟在指针后面走或跑\n" +
            "· 左键 / 右键 / 中键：左爪 / 右爪 / 双爪\n" +
            "· 按住左键拖动：两只前爪伸出去拉伸\n" +
            "· 滚动滚轮：翻一个跟头\n" +
            "· 快速来回晃动鼠标：先呼噜转圈，更快会转晕摔倒\n" +
            "· 停手不动：坐下 → 趴下 → 睡着；动一下鼠标就醒来\n" +
            "· 点一下毛线球：把它拍飞；按住毛线球拖动再松手：抛出去\n\n" +
            "小猫不会挡住点击，Windows 的普通鼠标指针也会一直保留。\n" +
            "右键（或左键单击）任务栏通知区域里的猫头，可以换毛色、大小、声音、毛线球、开机自启动，或预览全部动作。\n" +
            "设置保存在 %APPDATA%\\CatCursorWin\\settings.json。";
        MessageBox.Show(text, "Cat Cursor Windows · 使用说明", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // ------------------------------------------------------------------ auto start

    private static bool IsAutoStartEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            return key?.GetValue(RunValueName) is string s && s.Length > 0;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or SecurityException or IOException)
        {
            return false;
        }
    }

    private static void SetAutoStart(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);
        if (enabled)
        {
            string path = Environment.ProcessPath ?? Application.ExecutablePath;
            key.SetValue(RunValueName, "\"" + path + "\"");
        }
        else
        {
            key.DeleteValue(RunValueName, throwOnMissingValue: false);
        }
    }
}
