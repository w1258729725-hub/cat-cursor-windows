using System.Text.Json;

namespace CatCursorWin;

public enum CatState
{
    Idle,
    Walk,
    Run,
    Sit,
    LieDown,
    Sleep,
    Wake,
    PawLeft,
    PawRight,
    PawBoth,
    Stretch,
    Roll,
    Purr,
    SpinFall,
    Meow,
}

public enum Cue
{
    Meow,
    Purr,
    Pat,
    Fall,
    Roll,
}

/// <summary>Renderer-facing snapshot of one animation frame.</summary>
public sealed class CatFrame
{
    public CatState State;
    public double Progress;
    public double StateTime;
    public double GlobalTime;
    public double Heading;
    public double Speed;
    public double GaitPhase;
    public double LookX;
    public double LookY;
    public double PawLocalX;
    public double PawLocalY;
    public int ActivePaw;
    public double RollSign = 1;
    public bool HeldPaw;
    public double IdleAge;
}

public sealed class AppSettings
{
    public string Coat { get; set; } = "black";
    public double Scale { get; set; } = 1.0;
    public bool Sound { get; set; } = true;
    public bool ShowBall { get; set; } = true;
}

public static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string DataDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CatCursorWin");

    public static string FilePath => Path.Combine(DataDirectory, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath));
                if (loaded != null)
                {
                    if (loaded.Coat != "black" && loaded.Coat != "orange")
                        loaded.Coat = "black";
                    loaded.Scale = Math.Clamp(loaded.Scale, 0.7, 1.6);
                    return loaded;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // A corrupt settings file should never keep the desktop pet from starting.
        }
        return new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(DataDirectory);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(settings, JsonOptions));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Settings persistence is best-effort; the session continues with in-memory values.
        }
    }
}

/// <summary>
/// Behaviour state machine: pointer chasing, idle progression, click paws,
/// drag stretch, scroll roll, and shake reactions.
/// </summary>
public sealed class CatController
{
    public const double Standoff = 60.0;

    private readonly Queue<Cue> _cues = new();
    private double _pointerX;
    private double _pointerY;
    private double _lastPointerMoveTime;
    private bool _hasPointer;
    private MouseButtonKind? _heldButton;
    private MouseButtonKind _heldKind;
    private double _holdStartX;
    private double _holdStartY;
    private bool _demoStretch;
    private bool _ballHold;

    public double X { get; private set; }
    public double Y { get; private set; }
    public double Vx { get; private set; }
    public double Vy { get; private set; }
    public double Heading { get; private set; }
    public double VisualScale { get; set; }
    public CatState State { get; private set; }
    public double StateTime { get; private set; }
    public double StateDuration { get; private set; }
    public double GlobalTime { get; private set; }
    public double GaitPhase { get; private set; }
    public int ActivePaw { get; private set; }
    public double LookX { get; private set; }
    public double LookY { get; private set; }
    public double PawLocalX { get; private set; }
    public double PawLocalY { get; private set; }
    public double RollSign { get; private set; } = 1;
    public double LastPointerStillTime { get; private set; }

    public CatController(double x, double y, double pointerX, double pointerY, double heading, double scale, double now)
    {
        X = x;
        Y = y;
        _pointerX = pointerX;
        _pointerY = pointerY;
        Heading = heading;
        VisualScale = scale;
        _lastPointerMoveTime = now;
        State = CatState.Idle;
        StateTime = 0;
        StateDuration = 1;
        UpdateDerived();
    }

    public double Speed => Math.Sqrt(Vx * Vx + Vy * Vy);
    public bool IsAsleep => State is CatState.Sleep;
    public bool IsHoldingButton => _heldButton.HasValue || _ballHold;

    public void SetPointer(double x, double y, double now)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y))
            return;
        if (!_hasPointer)
        {
            _hasPointer = true;
            _pointerX = x;
            _pointerY = y;
            _lastPointerMoveTime = now;
            return;
        }
        double move = Math.Sqrt((x - _pointerX) * (x - _pointerX) + (y - _pointerY) * (y - _pointerY));
        _pointerX = x;
        _pointerY = y;
        if (move > 0.55)
            _lastPointerMoveTime = now;
    }

    public void SnapNear(double pointerX, double pointerY, double now)
    {
        double dx = pointerX - X;
        double dy = pointerY - Y;
        if (Math.Abs(dx) + Math.Abs(dy) > 1)
            Heading = Math.Atan2(dy, dx);
        _pointerX = pointerX;
        _pointerY = pointerY;
        _hasPointer = true;
        _lastPointerMoveTime = now;
        X = pointerX - Math.Cos(Heading) * Standoff * VisualScale;
        Y = pointerY - Math.Sin(Heading) * Standoff * VisualScale;
        Vx = Vy = 0;
        _heldButton = null;
        _ballHold = false;
        _demoStretch = false;
        SetState(CatState.Idle, true, 1);
        UpdateDerived();
    }

    public void Update(double dt, double now)
    {
        dt = Math.Clamp(dt, 0, 0.05);
        GlobalTime += dt;
        StateTime += dt;
        double still = Math.Max(0, now - _lastPointerMoveTime);
        LastPointerStillTime = still;

        if (State is CatState.Sit or CatState.LieDown or CatState.Sleep && still < 0.18)
            StartWake();

        switch (State)
        {
            case CatState.Wake:
                if (StateTime >= StateDuration)
                    SetIdle();
                break;
            case CatState.Sit:
                Vx = Vy = 0;
                if (StateTime >= StateDuration)
                    SetState(CatState.LieDown, false, 0.95);
                break;
            case CatState.LieDown:
                Vx = Vy = 0;
                if (StateTime >= StateDuration)
                    SetState(CatState.Sleep, true, 3.6);
                break;
            case CatState.Sleep:
                Vx = Vy = 0;
                break;
            case CatState.SpinFall:
                Vx = Vy = 0;
                if (StateTime >= StateDuration)
                    SetIdle();
                break;
            case CatState.Purr:
            case CatState.Roll:
            case CatState.Meow:
                if (StateTime >= StateDuration)
                    SetIdle();
                break;
            case CatState.PawLeft:
            case CatState.PawRight:
            case CatState.PawBoth:
                if (_heldButton.HasValue)
                {
                    double moved = Math.Sqrt(
                        (_pointerX - _holdStartX) * (_pointerX - _holdStartX) +
                        (_pointerY - _holdStartY) * (_pointerY - _holdStartY));
                    if (_heldButton == MouseButtonKind.Left && moved > 16 && State == CatState.PawLeft)
                    {
                        ActivePaw = 2;
                        _demoStretch = false;
                        SetState(CatState.Stretch, false, double.PositiveInfinity);
                    }
                }
                else if (StateTime >= StateDuration)
                {
                    SetIdle();
                }
                break;
            case CatState.Stretch:
                Vx *= 0.8;
                Vy *= 0.8;
                if (_demoStretch)
                {
                    if (StateTime >= StateDuration)
                        SetIdle();
                }
                else if (!_ballHold && !_heldButton.HasValue)
                {
                    SetIdle();
                }
                else if (StateTime > 4.5)
                {
                    _heldButton = null;
                    _ballHold = false;
                    SetIdle();
                }
                break;
            default:
                Follow(dt, now);
                if (State == CatState.Idle && still > 1.45)
                    SetState(CatState.Sit, true, 2.45);
                break;
        }

        UpdateDerived();
    }

    private void Follow(double dt, double now)
    {
        double dx = _pointerX - X;
        double dy = _pointerY - Y;
        double dist = Math.Sqrt(dx * dx + dy * dy);
        double standoff = Standoff * Math.Clamp(VisualScale, 0.7, 1.6);

        if (dist > 430)
        {
            double angle = dist > 0.01 ? Math.Atan2(dy, dx) : Heading;
            Heading = angle;
            X = _pointerX - Math.Cos(angle) * standoff;
            Y = _pointerY - Math.Sin(angle) * standoff;
            Vx = Vy = 0;
            SetState(CatState.Idle, true, 1);
            return;
        }

        if (dist > 0.01)
        {
            double ux = dx / dist;
            double uy = dy / dist;
            double tx = _pointerX - ux * standoff;
            double ty = _pointerY - uy * standoff;
            double ex = tx - X;
            double ey = ty - Y;
            double cap = 1500 * Math.Clamp(VisualScale, 0.75, 1.4);
            double dvx = ex * 10.0;
            double dvy = ey * 10.0;
            double mag = Math.Sqrt(dvx * dvx + dvy * dvy);
            if (mag > cap)
            {
                dvx *= cap / mag;
                dvy *= cap / mag;
            }
            double k = 1.0 - Math.Exp(-dt * 12.0);
            Vx += (dvx - Vx) * k;
            Vy += (dvy - Vy) * k;
            X += Vx * dt;
            Y += Vy * dt;
            if (dist > 14)
                Heading = LerpAngle(Heading, Math.Atan2(dy, dx), 1.0 - Math.Exp(-dt * 12.0));
        }

        double speed = Speed;
        bool run = State == CatState.Run ? speed > 230 : speed > 330;
        bool walk = State is CatState.Walk or CatState.Run ? speed > 22 : speed > 38;

        if (run)
        {
            if (State != CatState.Run)
                SetState(CatState.Run, true, 0.44);
            GaitPhase += dt * (Math.PI * 2 / 0.44) * Math.Clamp(speed / 420.0, 0.65, 1.35);
        }
        else if (walk)
        {
            if (State != CatState.Walk)
                SetState(CatState.Walk, true, 0.72);
            GaitPhase += dt * (Math.PI * 2 / 0.72) * Math.Clamp(speed / 130.0, 0.55, 1.25);
        }
        else
        {
            if (State != CatState.Idle)
                SetState(CatState.Idle, true, 1);
            Vx *= 0.8;
            Vy *= 0.8;
        }
    }

    private void StartWake()
    {
        _heldButton = null;
        _ballHold = false;
        _demoStretch = false;
        Vx = Vy = 0;
        SetState(CatState.Wake, false, 0.65);
    }

    public void OnButtonDown(MouseButtonKind button, double now)
    {
        if (State == CatState.SpinFall)
            return;
        _lastPointerMoveTime = now;
        ActivePaw = button == MouseButtonKind.Left ? -1 : button == MouseButtonKind.Right ? 1 : 2;
        _heldButton = button;
        _heldKind = button;
        _holdStartX = _pointerX;
        _holdStartY = _pointerY;
        _demoStretch = false;
        _ballHold = false;
        var state = button == MouseButtonKind.Left
            ? CatState.PawLeft
            : button == MouseButtonKind.Right
                ? CatState.PawRight
                : CatState.PawBoth;
        SetState(state, false, button == MouseButtonKind.Middle ? 0.52 : 0.46);
        _cues.Enqueue(Cue.Pat);
        UpdateDerived();
    }

    public void OnButtonUp(MouseButtonKind button, double now)
    {
        if (_heldButton == button)
        {
            _heldButton = null;
            if (State == CatState.Stretch)
            {
                SetIdle();
            }
            else if (State is CatState.PawLeft or CatState.PawRight or CatState.PawBoth)
            {
                double holdPoint = StateDuration * 0.66;
                if (StateTime > holdPoint)
                    StateTime = holdPoint;
            }
        }
    }

    public void BeginBallDrag(double now)
    {
        _lastPointerMoveTime = now;
        _heldButton = null;
        _ballHold = true;
        _demoStretch = false;
        ActivePaw = 2;
        SetState(CatState.Stretch, false, double.PositiveInfinity);
        UpdateDerived();
    }

    public void EndBallDrag()
    {
        _ballHold = false;
        if (State == CatState.Stretch)
            SetIdle();
    }

    public void OnScroll(int delta, double now)
    {
        if (delta == 0 || State == CatState.SpinFall || IsHoldingButton)
            return;
        _lastPointerMoveTime = now;
        RollSign = delta > 0 ? 1 : -1;
        _heldButton = null;
        SetState(CatState.Roll, false, 0.72);
        _cues.Enqueue(Cue.Roll);
        UpdateDerived();
    }

    public void StartPurr(double now)
    {
        if (State is CatState.SpinFall or CatState.Stretch || _ballHold)
            return;
        _lastPointerMoveTime = now;
        _heldButton = null;
        SetState(CatState.Purr, false, 1.75);
        _cues.Enqueue(Cue.Purr);
        UpdateDerived();
    }

    public void StartSpinFall(double now)
    {
        if (State == CatState.SpinFall)
            return;
        _lastPointerMoveTime = now;
        _heldButton = null;
        _ballHold = false;
        _demoStretch = false;
        Vx = Vy = 0;
        SetState(CatState.SpinFall, false, 3.0);
        _cues.Enqueue(Cue.Fall);
        UpdateDerived();
    }

    public void StartMeow(double now)
    {
        if (State == CatState.SpinFall)
            return;
        _lastPointerMoveTime = now;
        _heldButton = null;
        SetState(CatState.Meow, false, 0.9);
        _cues.Enqueue(Cue.Meow);
        UpdateDerived();
    }

    public void Preview(CatState state, double now)
    {
        _lastPointerMoveTime = now;
        _heldButton = null;
        _ballHold = false;
        _demoStretch = false;
        switch (state)
        {
            case CatState.PawLeft:
            case CatState.PawRight:
            case CatState.PawBoth:
                ActivePaw = state == CatState.PawLeft ? -1 : state == CatState.PawRight ? 1 : 2;
                SetState(state, false, state == CatState.PawBoth ? 0.52 : 0.46);
                _cues.Enqueue(Cue.Pat);
                break;
            case CatState.Roll:
                OnScroll(120, now);
                break;
            case CatState.Purr:
                StartPurr(now);
                break;
            case CatState.SpinFall:
                StartSpinFall(now);
                break;
            case CatState.Meow:
                StartMeow(now);
                break;
            case CatState.Stretch:
                _demoStretch = true;
                ActivePaw = 2;
                SetState(CatState.Stretch, false, 1.6);
                break;
            case CatState.Sleep:
                SetState(CatState.LieDown, false, 0.95);
                // A demo nap should not immediately wake itself just because the
                // pointer has been quiet since the menu item was clicked.
                _lastPointerMoveTime = now - 2.0;
                break;
            default:
                SetIdle();
                break;
        }
        UpdateDerived();
    }

    public List<Cue> DrainCues()
    {
        var list = new List<Cue>(_cues);
        _cues.Clear();
        return list;
    }

    public CatFrame MakeFrame()
    {
        var frame = new CatFrame
        {
            State = State,
            StateTime = StateTime,
            GlobalTime = GlobalTime,
            Heading = Heading,
            Speed = Speed,
            GaitPhase = GaitPhase,
            LookX = LookX,
            LookY = LookY,
            PawLocalX = PawLocalX,
            PawLocalY = PawLocalY,
            ActivePaw = State is CatState.PawLeft or CatState.PawRight or CatState.PawBoth or CatState.Stretch ? ActivePaw : 0,
            RollSign = RollSign,
            HeldPaw = _heldButton.HasValue || _ballHold,
            IdleAge = LastPointerStillTime,
        };

        frame.Progress = State switch
        {
            CatState.Walk or CatState.Run => StateDuration > 0 ? (StateTime % StateDuration) / StateDuration : 0,
            CatState.Sleep or CatState.Sit => StateTime,
            CatState.Idle => StateTime,
            _ => StateDuration > 0 && !double.IsInfinity(StateDuration)
                ? Math.Clamp(StateTime / StateDuration, 0, 1)
                : 1,
        };

        if (State == CatState.Stretch && _demoStretch)
        {
            frame.PawLocalX = 108;
            frame.PawLocalY = 24;
        }

        return frame;
    }

    private void SetIdle()
    {
        Vx = Vy = 0;
        ActivePaw = 0;
        _heldButton = null;
        _ballHold = false;
        _demoStretch = false;
        SetState(CatState.Idle, true, 1);
    }

    private void SetState(CatState state, bool loop, double duration)
    {
        State = state;
        StateTime = 0;
        StateDuration = duration;
        if (state is not (CatState.PawLeft or CatState.PawRight or CatState.PawBoth or CatState.Stretch))
            ActivePaw = 0;
    }

    private void UpdateDerived()
    {
        double dx = _pointerX - X;
        double dy = _pointerY - Y;
        double c = Math.Cos(Heading);
        double s = Math.Sin(Heading);
        double lx = dx * c + dy * s;
        double ly = -dx * s + dy * c;
        LookX = Math.Clamp(lx / Math.Max(55, 82 * VisualScale), -1, 1);
        LookY = Math.Clamp(ly / Math.Max(42, 62 * VisualScale), -1, 1);
        if (State is CatState.PawLeft or CatState.PawRight or CatState.PawBoth or CatState.Stretch)
        {
            PawLocalX = Math.Clamp(lx, 18, 132);
            PawLocalY = Math.Clamp(ly, -88, 88);
        }
    }

    private static double LerpAngle(double from, double to, double t)
    {
        double delta = Math.Atan2(Math.Sin(to - from), Math.Cos(to - from));
        return from + delta * t;
    }
}

public sealed class YarnBall
{
    public double X { get; private set; }
    public double Y { get; private set; }
    public double Vx { get; private set; }
    public double Vy { get; private set; }
    public double Radius { get; } = 17;
    public double Rotation { get; private set; }
    public bool Held { get; private set; }
    private double _offX;
    private double _offY;

    public void ResetNear(double catX, double catY, double heading, double scale, Rectangle bounds)
    {
        Held = false;
        Vx = Vy = 0;
        Rotation = 0;
        double side = heading + Math.PI / 2;
        X = catX + Math.Cos(side) * 92 * scale;
        Y = catY + Math.Sin(side) * 92 * scale + 16 * scale;
        ClampToBounds(bounds);
    }

    public bool IsNear(double px, double py, double extra = 0)
    {
        double dx = px - X;
        double dy = py - Y;
        double limit = Radius * 1.75 + extra;
        return dx * dx + dy * dy <= limit * limit;
    }

    public bool BeginDrag(double px, double py)
    {
        if (!IsNear(px, py))
            return false;
        Held = true;
        _offX = X - px;
        _offY = Y - py;
        Vx = Vy = 0;
        return true;
    }

    public void DragTo(double px, double py, double dt)
    {
        if (!Held)
            return;
        double nx = px + _offX;
        double ny = py + _offY;
        double dtx = Math.Max(dt, 0.008);
        double ivx = (nx - X) / dtx;
        double ivy = (ny - Y) / dtx;
        Vx = Vx * 0.55 + ivx * 0.45;
        Vy = Vy * 0.55 + ivy * 0.45;
        Rotation += (nx - X) / Radius * (180.0 / Math.PI);
        X = nx;
        Y = ny;
    }

    public void EndDrag()
    {
        if (!Held)
            return;
        Held = false;
        double speed = Math.Sqrt(Vx * Vx + Vy * Vy);
        if (speed > 1800)
        {
            Vx *= 1800 / speed;
            Vy *= 1800 / speed;
        }
    }

    public void Push(double vx, double vy)
    {
        if (Held)
            return;
        Vx += vx;
        Vy += vy;
    }

    public void Update(double dt, Rectangle bounds)
    {
        if (Held)
            return;
        double friction = Math.Exp(-dt * 1.35);
        Vx *= friction;
        Vy *= friction;
        double speed = Math.Sqrt(Vx * Vx + Vy * Vy);
        if (speed < 2.5)
        {
            Vx = Vy = 0;
            return;
        }
        Rotation += Vx / Radius * (180.0 / Math.PI) * dt;
        X += Vx * dt;
        Y += Vy * dt;

        double minX = bounds.Left + Radius + 4;
        double maxX = bounds.Right - Radius - 4;
        double minY = bounds.Top + Radius + 4;
        double maxY = bounds.Bottom - Radius - 4;
        if (X < minX) { X = minX; Vx = Math.Abs(Vx) * 0.72; }
        if (X > maxX) { X = maxX; Vx = -Math.Abs(Vx) * 0.72; }
        if (Y < minY) { Y = minY; Vy = Math.Abs(Vy) * 0.72; }
        if (Y > maxY) { Y = maxY; Vy = -Math.Abs(Vy) * 0.72; }
    }

    public void ClampToBounds(Rectangle bounds)
    {
        X = Math.Clamp(X, bounds.Left + Radius + 4, bounds.Right - Radius - 4);
        Y = Math.Clamp(Y, bounds.Top + Radius + 4, bounds.Bottom - Radius - 4);
    }
}
