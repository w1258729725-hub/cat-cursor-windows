using System.Drawing;
using System.Drawing.Imaging;
using System.Text;

namespace CatCursorWin;

public sealed class SelfTestResult
{
    public bool Passed { get; init; }
    public string Report { get; init; } = "";
}

internal static class SelfTest
{
    public static SelfTestResult Run(string? reportPath)
    {
        var sb = new StringBuilder();
        int passed = 0;
        int failed = 0;
        void Check(string name, bool ok, string detail = "")
        {
            if (ok) passed++; else failed++;
            sb.AppendLine($"{(ok ? "PASS" : "FAIL")}  {name}{(detail.Length > 0 ? "  — " + detail : "")}");
        }

        // --- Shake detector: soft, hard, straight, slow, vertical ------------
        var softDetector = new ShakeDetector();
        var softKind = DriveTriangle(softDetector, 500, 400, halfPeriod: 0.16, amplitude: 35, 2.4);
        Check("shake detector: gentle zigzag triggers Soft", softKind == ShakeKind.Soft, softKind.ToString());

        var hardDetector = new ShakeDetector();
        var hardKind = DriveTriangle(hardDetector, 500, 400, halfPeriod: 0.05, amplitude: 34, 1.2);
        Check("shake detector: fast zigzag triggers Hard", hardKind == ShakeKind.Hard, hardKind.ToString());

        var verticalDetector = new ShakeDetector();
        var verticalKind = ShakeKind.None;
        for (double t = 0; t <= 2.4; t += 0.0025)
        {
            double phase = t / 0.16;
            double tri = 4 * Math.Abs(phase - Math.Floor(phase + 0.5)) - 1;
            verticalKind = verticalDetector.Feed(500, 400 + tri * 35, t);
            if (verticalKind != ShakeKind.None) break;
        }
        Check("shake detector: works on vertical strokes", verticalKind == ShakeKind.Soft, verticalKind.ToString());

        var straightDetector = new ShakeDetector();
        ShakeKind straightKind = ShakeKind.None;
        for (double t = 0; t <= 1.0; t += 0.005)
            straightKind = straightDetector.Feed(100 + t * 800, 400 + t * 130, t);
        Check("shake detector: straight drag is ignored", straightKind == ShakeKind.None, straightKind.ToString());

        var slowDetector = new ShakeDetector();
        ShakeKind slowKind = ShakeKind.None;
        for (double t = 0; t <= 4.0; t += 0.006)
        {
            double phase = t / 0.8;
            double tri = 4 * Math.Abs(phase - Math.Floor(phase + 0.5)) - 1;
            slowKind = slowDetector.Feed(500 + tri * 20, 400, t);
            if (slowKind != ShakeKind.None) break;
        }
        Check("shake detector: slow sway is ignored", slowKind == ShakeKind.None, slowKind.ToString());

        // --- Controller: following and idle progression -----------------------
        var c = new CatController(400, 400, 600, 400, 0, 1, 0);
        double now = 0;
        for (int i = 0; i < 54; i++)
        {
            now += 1.0 / 60.0;
            c.Update(1.0 / 60.0, now);
        }
        double restErr = Math.Abs(c.X - 540);
        Check("controller: walks toward standoff behind pointer", restErr < 5.0 && Math.Abs(c.Y - 400) < 2.0, $"x={c.X:F1} y={c.Y:F1}");

        bool sawWalk = false, sawRun = false;
        double maxSpeed = 0;
        double startX = 600;
        for (int i = 1; i <= 36; i++)
        {
            double u = i / 36.0;
            c.SetPointer(startX + 420 * u, 400, now);
            now += 1.0 / 60.0;
            c.Update(1.0 / 60.0, now);
            sawWalk |= c.State == CatState.Walk;
            sawRun |= c.State == CatState.Run;
            maxSpeed = Math.Max(maxSpeed, c.Speed);
        }
        Check("controller: pointer pull enters Walk/Run", sawWalk && sawRun && maxSpeed > 120, $"walk={sawWalk} run={sawRun} vmax={maxSpeed:F0}");

        bool sawSit = false, sawLie = false, sawSleep = false;
        for (int i = 0; i < 600; i++)
        {
            now += 1.0 / 60.0;
            c.Update(1.0 / 60.0, now);
            sawSit |= c.State == CatState.Sit;
            sawLie |= c.State == CatState.LieDown;
            sawSleep |= c.State == CatState.Sleep;
        }
        Check("controller: idle progresses Idle -> Sit -> LieDown -> Sleep", sawSit && sawLie && sawSleep && c.State == CatState.Sleep,
            $"sit={sawSit} lie={sawLie} sleep={sawSleep}");

        c.SetPointer(1032, 404, now);
        now += 1.0 / 60.0;
        c.Update(1.0 / 60.0, now);
        Check("controller: moving the pointer wakes the cat", c.State == CatState.Wake, c.State.ToString());
        for (int i = 0; i < 42; i++)
        {
            now += 1.0 / 60.0;
            c.Update(1.0 / 60.0, now);
        }
        Check("controller: wake animation returns to following", c.State is CatState.Idle or CatState.Walk or CatState.Run, c.State.ToString());

        // --- Controller: buttons, drag, wheel, reactions -----------------------
        var a = new CatController(400, 400, 600, 400, 0, 1, 0);
        double at = 0;
        a.OnButtonDown(MouseButtonKind.Left, at);
        Check("paw: left button selects left paw", a.State == CatState.PawLeft && a.ActivePaw == -1, a.State.ToString());
        var firstFrame = a.MakeFrame();
        Check("paw: held frame at early strike", firstFrame.ActivePaw == -1 && firstFrame.Progress < 0.5, $"p={firstFrame.Progress:F2}");
        at += 0.1;
        a.SetPointer(636, 400, at);
        a.Update(0.1, at);
        Check("drag: moving while holding left enters Stretch", a.State == CatState.Stretch && a.ActivePaw == 2, a.State.ToString());
        at += 0.05;
        a.Update(0.05, at);
        a.OnButtonUp(MouseButtonKind.Left, at);
        Check("drag: releasing left button returns to Idle", a.State == CatState.Idle, a.State.ToString());
        Check("paw: left click queued a pat cue", a.DrainCues().Contains(Cue.Pat), string.Join(",", a.DrainCues()));

        a.SetPointer(460, 400, at);
        a.OnButtonDown(MouseButtonKind.Right, at);
        Check("paw: right button selects right paw", a.State == CatState.PawRight && a.ActivePaw == 1, a.State.ToString());
        a.OnButtonUp(MouseButtonKind.Right, at);
        for (int i = 0; i < 45; i++) { at += 1.0 / 60.0; a.Update(1.0 / 60.0, at); }
        Check("paw: tap animation finishes", a.State is CatState.Idle or CatState.Walk or CatState.Run, a.State.ToString());

        a.OnButtonDown(MouseButtonKind.Middle, at);
        Check("paw: middle button selects both paws", a.State == CatState.PawBoth && a.ActivePaw == 2, a.State.ToString());
        a.OnButtonUp(MouseButtonKind.Middle, at);
        for (int i = 0; i < 55; i++) { at += 1.0 / 60.0; a.Update(1.0 / 60.0, at); }

        a.OnScroll(120, at);
        Check("wheel: scroll starts Roll", a.State == CatState.Roll, a.State.ToString());
        for (int i = 0; i < 55; i++) { at += 1.0 / 60.0; a.Update(1.0 / 60.0, at); }
        Check("wheel: roll ends in Idle", a.State == CatState.Idle, a.State.ToString());

        a.StartPurr(at);
        Check("reaction: gentle shake path starts Purr", a.State == CatState.Purr, a.State.ToString());
        for (int i = 0; i < 120; i++) { at += 1.0 / 60.0; a.Update(1.0 / 60.0, at); }

        a.StartSpinFall(at);
        Check("reaction: hard shake path starts SpinFall", a.State == CatState.SpinFall, a.State.ToString());
        for (int i = 0; i < 200; i++) { at += 1.0 / 60.0; a.Update(1.0 / 60.0, at); }
        Check("reaction: SpinFall recovers", a.State is CatState.Idle or CatState.Sit, a.State.ToString());

        a.Preview(CatState.Sleep, at);
        bool sleepPreviewReached = false;
        for (int i = 0; i < 260; i++)
        {
            at += 1.0 / 60.0;
            a.Update(1.0 / 60.0, at);
            sleepPreviewReached |= a.State == CatState.Sleep;
        }
        Check("preview: sleep demo reaches Sleep", sleepPreviewReached, a.State.ToString());
        a.Preview(CatState.Stretch, at);
        Check("preview: stretch demo starts", a.State == CatState.Stretch, a.State.ToString());
        for (int i = 0; i < 120; i++) { at += 1.0 / 60.0; a.Update(1.0 / 60.0, at); }
        Check("preview: stretch demo ends", a.State is CatState.Idle or CatState.Sit, a.State.ToString());
        a.Preview(CatState.Meow, at);
        Check("preview: meow demo starts", a.State == CatState.Meow, a.State.ToString());

        var cues = a.DrainCues();
        Check("sound cues: pat/roll/purr/fall/meow all generated", cues.Contains(Cue.Pat) && cues.Contains(Cue.Roll) && cues.Contains(Cue.Purr) && cues.Contains(Cue.Fall) && cues.Contains(Cue.Meow),
            string.Join(",", cues));

        // --- Yarn ball physics -------------------------------------------------
        var ball = new YarnBall();
        var bounds = new Rectangle(0, 0, 800, 600);
        ball.ResetNear(400, 300, 0, 1, bounds);
        double bx0 = ball.X, by0 = ball.Y;
        Check("yarn: reset places ball near the cat", Math.Sqrt((ball.X - 400) * (ball.X - 400) + (ball.Y - 300) * (ball.Y - 300)) is > 60 and < 140, $"{ball.X:F1},{ball.Y:F1}");
        ball.Push(900, 0);
        for (int i = 0; i < 180; i++)
            ball.Update(1.0 / 60.0, bounds);
        Check("yarn: push rolls and stays inside bounds", ball.X != bx0 && ball.X <= bounds.Right - ball.Radius - 3 && ball.X >= ball.Radius + 3, $"{ball.X:F1},{ball.Y:F1}");
        bool grabbed = ball.BeginDrag(ball.X, ball.Y);
        ball.DragTo(ball.X + 40, ball.Y + 18, 0.016);
        ball.DragTo(ball.X + 25, ball.Y + 8, 0.016);
        ball.EndDrag();
        double dragX = ball.X, dragY = ball.Y;
        for (int i = 0; i < 30; i++)
            ball.Update(1.0 / 60.0, bounds);
        Check("yarn: grab / drag / toss", grabbed && Math.Abs(ball.X - dragX) + Math.Abs(ball.Y - dragY) > 1.0, $"{ball.X:F1},{ball.Y:F1}");

        // --- Renderer smoke test -------------------------------------------------
        bool renderOk = true;
        string renderError = "";
        try
        {
            using var renderer = new CatRenderer();
            using var bmp = new Bitmap(900, 700, PixelFormat.Format32bppPArgb);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            foreach (var state in Enum.GetValues<CatState>())
            {
                var f = new CatFrame
                {
                    State = state,
                    Progress = 0.5,
                    StateTime = 0.3,
                    GlobalTime = 2.0,
                    Heading = 0.4,
                    GaitPhase = 1.7,
                    ActivePaw = state == CatState.PawLeft ? -1 : state is CatState.PawRight ? 1 : state is CatState.PawBoth or CatState.Stretch ? 2 : 0,
                    PawLocalX = 104,
                    PawLocalY = 24,
                    HeldPaw = true,
                    Speed = 200,
                };
                renderer.DrawCat(g, 300, 300, f, "black", 1.0f);
                renderer.DrawCat(g, 600, 300, f, "orange", 1.0f);
            }
            renderer.DrawBall(g, 450, 520, 17f, 33);
            g.Flush();
            int nonEmpty = 0;
            for (int y = 0; y < bmp.Height; y += 23)
                for (int x = 0; x < bmp.Width; x += 23)
                    if (bmp.GetPixel(x, y).A > 0) nonEmpty++;
            renderOk = nonEmpty > 20;
            renderError = $"paintedSamples={nonEmpty}";
        }
        catch (Exception ex)
        {
            renderOk = false;
            renderError = ex.GetType().Name + ": " + ex.Message;
        }
        Check("renderer: all states and both coats draw without exceptions", renderOk, renderError);

        bool audioOk = true;
        string audioError = "";
        try
        {
            using var audio = new SynthAudio();
            audio.Play(Cue.Pat);
            audio.Play(Cue.Meow);
            audio.Play(Cue.Purr);
            audio.Play(Cue.Roll);
            audio.Play(Cue.Fall);
        }
        catch (Exception ex)
        {
            audioOk = false;
            audioError = ex.GetType().Name + ": " + ex.Message;
        }
        Check("audio: all synthesized cues play without crashing", audioOk, audioError);

        string summary = $"CatCursorWin self-test: {passed} passed, {failed} failed";
        sb.Insert(0, summary + Environment.NewLine + new string('-', 56) + Environment.NewLine);
        string report = sb.ToString();
        Console.WriteLine(report);
        if (!string.IsNullOrWhiteSpace(reportPath))
        {
            string? dir = Path.GetDirectoryName(Path.GetFullPath(reportPath));
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(reportPath, report, Encoding.UTF8);
        }
        return new SelfTestResult { Passed = failed == 0, Report = report };
    }

    private static ShakeKind DriveTriangle(ShakeDetector detector, double cx, double cy, double halfPeriod, double amplitude, double total)
    {
        ShakeKind kind = ShakeKind.None;
        for (double t = 0; t <= total; t += 0.0025)
        {
            double phase = t / halfPeriod;
            double tri = 4 * Math.Abs(phase - Math.Floor(phase + 0.5)) - 1;
            kind = detector.Feed(cx + tri * amplitude, cy, t);
            if (kind != ShakeKind.None)
                break;
        }
        return kind;
    }
}
