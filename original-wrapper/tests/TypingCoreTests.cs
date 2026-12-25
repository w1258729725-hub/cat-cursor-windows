using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

static class TypingCoreTests
{
    private static int passed;
    private static int failed;

    private static void Check(string name, bool ok, string detail = "")
    {
        if (ok) passed++; else failed++;
        Console.WriteLine((ok ? "PASS  " : "FAIL  ") + name + (detail.Length > 0 ? "  -- " + detail : ""));
    }

    private static TypingResult Key(TypingMonitor m, ushort vk, double t)
    {
        TypingResult r = m.OnKeyDown(vk, t);
        m.OnKeyUp(vk, t + 0.001);
        return r;
    }

    private static void TestMonitorModes()
    {
        var off = new TypingMonitor { Mode = TypingMode.Off };
        TypingResult r = Key(off, 0x41, 1.0);
        Key(off, 0x42, 1.1);
        Check("off: no pulses, flags or actions", off.TakePulse() == 0 && off.TakeFlags() == 0 && r.Action == null && !r.Wake);

        var light = new TypingMonitor { Mode = TypingMode.Light };
        var actions = new List<string>();
        bool woke = false;
        for (int i = 0; i < 24; i++)
        {
            TypingResult k = Key(light, (ushort)(0x41 + (i % 20)), 1.0 + i * 0.08);
            woke |= k.Wake;
            if (!string.IsNullOrEmpty(k.Action)) actions.Add(k.Action);
        }
        Check("light: typing wakes without native standing-paw actions", woke && !actions.Exists(a => a == "pawLeft" || a == "pawRight" || a == "pawBoth"), string.Join(",", actions.ToArray()));
        Check("light: long streak only escalates to meow (no rolls/loading)", actions.Contains("meow") && !actions.Contains("roll") && !actions.Contains("loading") && !actions.Contains("purr360"), string.Join(",", actions.ToArray()));
        Check("light: pulses accumulate for the renderer", light.TakePulse() == 8, "pulse=" + light.TakePulse());

        var active = new TypingMonitor { Mode = TypingMode.Active };
        var activeActions = new List<string>();
        for (int i = 0; i < 520; i++)
        {
            TypingResult k = Key(active, (ushort)(0x41 + (i % 20)), 2.0 + i * 0.08);
            if (!string.IsNullOrEmpty(k.Action)) activeActions.Add(k.Action);
        }
        Check("active: typing never schedules native standing-paw actions", !activeActions.Exists(a => a == "pawLeft" || a == "pawRight" || a == "pawBoth"), string.Join(",", activeActions.ToArray()));
        Check("active: full streak unlocks original big actions", activeActions.Exists(a => a == "roll" || a == "purr360" || a == "loading"), string.Join(",", activeActions.ToArray()));

        var cooldown = new TypingMonitor { Mode = TypingMode.Active };
        var cooldownActions = new List<string>();
        for (int i = 0; i < 10; i++)
        {
            TypingResult k = Key(cooldown, (ushort)(0x41 + (i % 20)), 1.0 + i * 0.05);
            if (!string.IsNullOrEmpty(k.Action)) cooldownActions.Add(k.Action);
        }
        int bigBefore = cooldownActions.FindAll(a => a == "meow" || a == "roll" || a == "purr360" || a == "loading").Count;
        for (int i = 0; i < 10; i++)
        {
            TypingResult k = Key(cooldown, (ushort)(0x41 + (i % 20)), 1.7 + i * 0.05);
            if (!string.IsNullOrEmpty(k.Action)) cooldownActions.Add(k.Action);
        }
        int bigAfter = cooldownActions.FindAll(a => a == "meow" || a == "roll" || a == "purr360" || a == "loading").Count;
        Check("active: big action respects its cooldown", bigBefore == 1 && bigAfter == 1, "before=" + bigBefore + " after=" + bigAfter);
    }

    private static void TestMonitorSpecialKeys()
    {
        var m = new TypingMonitor { Mode = TypingMode.Light };
        TypingResult enter = Key(m, 0x0D, 1.0);
        int enterFlags = m.TakeFlags();
        Check("enter: raises Enter flag for the seated two-paw tap without a standing paw", (enterFlags & 1) != 0 && enter.Action == null, String.Format("flags={0} action={1}", enterFlags, enter.Action));
        TypingResult enter2 = Key(m, 0x0D, 1.1);
        Check("enter: rolls into the next flag", (m.TakeFlags() & 1) != 0 && enter2.Action == null);

        var b = new TypingMonitor { Mode = TypingMode.Light };
        Key(b, 0x08, 2.0); Key(b, 0x08, 2.15);
        int before = b.TakeFlags();
        Key(b, 0x08, 2.30);
        int after = b.TakeFlags();
        Check("backspace: three presses within 0.45s raise the ? flag", before == 0 && (after & 2) != 0, "after=" + after);
        Key(b, 0x08, 4.0); Key(b, 0x08, 4.6);
        Check("backspace: slow presses do not raise the ? flag", (b.TakeFlags() & 2) == 0);

        var sp = new TypingMonitor { Mode = TypingMode.Active };
        Key(sp, 0x20, 5.0); Key(sp, 0x20, 5.12);
        Key(sp, 0x20, 5.24);
        Check("space: three presses raise the jump flag", (sp.TakeFlags() & 4) != 0);

        var mods = new TypingMonitor { Mode = TypingMode.Active };
        mods.OnKeyDown(0x11, 1.0);
        TypingResult ctrlA = mods.OnKeyDown(0x41, 1.1);
        int pulseAfterCtrl = mods.TakePulse();
        mods.OnKeyUp(0x11, 1.2);
        mods.OnKeyUp(0x41, 1.2);
        TypingResult plainA = Key(mods, 0x41, 1.3);
        Check("modifiers: Ctrl+A is ignored, plain A counts", pulseAfterCtrl == 0 && ctrlA.Action == null && mods.TakePulse() == 1, "pulseAfterCtrl=" + pulseAfterCtrl + " plainWake=" + plainA.Wake);

        mods.OnKeyDown(0xA0, 2.0);
        TypingResult shiftA = mods.OnKeyDown(0x41, 2.05);
        mods.OnKeyUp(0xA0, 2.1); mods.OnKeyUp(0x41, 2.1);
        Check("modifiers: Shift+letter still counts as typing", mods.TakePulse() == 1, "action=" + shiftA.Action);

        mods.OnKeyDown(0x5B, 3.0);
        mods.OnKeyDown(0x45, 3.05);
        int winPulse = mods.TakePulse();
        mods.OnKeyUp(0x5B, 3.1); mods.OnKeyUp(0x45, 3.1);
        Check("modifiers: Win+E is ignored", winPulse == 0);

        var repeat = new TypingMonitor { Mode = TypingMode.Active };
        TypingResult first = repeat.OnKeyDown(0x41, 4.0);
        TypingResult second = repeat.OnKeyDown(0x41, 4.02);
        int repeatPulse = repeat.TakePulse();
        repeat.OnKeyUp(0x41, 4.05);
        TypingResult third = Key(repeat, 0x41, 4.10);
        Check("repeat: held key auto-repeat is ignored until key-up", repeatPulse == 1 && third != null && repeat.TakePulse() == 1, "pulse=" + repeatPulse);

        var ignore = new TypingMonitor { Mode = TypingMode.Active };
        Key(ignore, 0x26, 5.0); Key(ignore, 0x70, 5.05); Key(ignore, 0xAD, 5.1); Key(ignore, 0x1B, 5.15);
        Check("ignored: arrows, F-keys, volume and Esc are not typing", ignore.TakePulse() == 0);

        var stale = new TypingMonitor { Mode = TypingMode.Active };
        stale.OnKeyDown(0x11, 6.0);
        stale.ExpireStale(8.6);
        TypingResult afterStale = Key(stale, 0x41, 8.7);
        Check("stale keys: missed modifier key-up expires and typing recovers", stale.TakePulse() == 1, "wake=" + afterStale.Wake);
    }

    private static void TestAvoidance()
    {
        double tx, ty;
        const int minX = 32, maxX = 1888, minY = 52, maxY = 1052;
        RegionAvoidance.ComputeTarget(500, 500, -80, -120, 80, 40, new PixelRect(700, 100, 300, 50), minX, maxX, minY, maxY, 0, 0, out tx, out ty);
        Check("avoid: no overlap -> zero offset", tx == 0 && ty == 0, tx + "," + ty);

        RegionAvoidance.ComputeTarget(500, 500, -80, -120, 80, 40, new PixelRect(400, 530, 300, 60), minX, maxX, minY, maxY, 0, 0, out tx, out ty);
        Check("avoid: input below -> push up by overlap", tx == 0 && Math.Abs(ty + 10) < 0.01, tx + "," + ty);

        RegionAvoidance.ComputeTarget(500, 500, -80, -120, 80, 40, new PixelRect(420, 300, 300, 100), minX, maxX, minY, maxY, 0, 0, out tx, out ty);
        Check("avoid: input above -> push down by overlap", Math.Abs(tx) < 0.01 && Math.Abs(ty - 20) < 0.01, tx + "," + ty);

        RegionAvoidance.ComputeTarget(500, 500, -80, -120, 80, 40, new PixelRect(330, 440, 100, 80), minX, maxX, minY, maxY, 0, 0, out tx, out ty);
        Check("avoid: input left -> push right by overlap", Math.Abs(tx - 10) < 0.01 && Math.Abs(ty) < 0.01, tx + "," + ty);

        RegionAvoidance.ComputeTarget(500, 500, -80, -120, 80, 40, new PixelRect(515, 470, 300, 100), minX, maxX, minY, maxY, 0, 0, out tx, out ty);
        Check("avoid: without history picks the smallest displacement", Math.Abs(tx + 65) < 0.01 && Math.Abs(ty) < 0.01, tx + "," + ty);
        RegionAvoidance.ComputeTarget(500, 500, -80, -120, 80, 40, new PixelRect(515, 470, 300, 100), minX, maxX, minY, maxY, 0, -20, out tx, out ty);
        Check("avoid: previous upward side stays sticky within hysteresis", Math.Abs(tx) < 0.01 && Math.Abs(ty + 70) < 0.01, tx + "," + ty);

        RegionAvoidance.ComputeTarget(100, 500, -80, -120, 80, 40, new PixelRect(0, 440, 120, 80), minX, maxX, minY, maxY, 0, 0, out tx, out ty);
        Check("avoid: no room on left -> pushes to the right", Math.Abs(tx - 100) < 0.01 && Math.Abs(ty) < 0.01, tx + "," + ty);

        RegionAvoidance.ComputeTarget(500, 500, -80, -120, 80, 40, new PixelRect(0, 0, 1920, 1080), minX, maxX, minY, maxY, 0, 0, out tx, out ty);
        double ax = 500 + tx, ay = 500 + ty;
        Check("avoid: screen-size obstacle minimizes overlap at a valid edge", (Math.Abs(tx) + Math.Abs(ty)) > 200 && ax >= minX && ax <= maxX && ay >= minY && ay <= maxY, tx + "," + ty);

        RegionAvoidance.ComputeTarget(-1700, 500, -80, -120, 80, 40, new PixelRect(-1750, 300, 300, 150), -1888, -32, minY, maxY, 0, 0, out tx, out ty);
        double nx = -1700 + tx;
        Check("avoid: negative multi-monitor coordinates supported", Math.Abs(tx) < 0.01 && Math.Abs(ty - 70) < 0.01 && nx == -1700, tx + "," + ty);
    }

    private static void TestTrackerSmoke()
    {
        var clock = Stopwatch.StartNew();
        var tracker = new ActiveInputTracker(clock);
        bool ok = true;
        try
        {
            tracker.Request();
            System.Threading.Thread.Sleep(400);
            PixelRect rect; IntPtr fg; long age; string source;
            tracker.TryGetFresh(out rect, out fg, out age, out source);
        }
        catch (Exception ex)
        {
            ok = false;
            Console.WriteLine(ex.ToString());
        }
        finally
        {
            tracker.Dispose();
        }
        Check("tracker: background UIA/caret worker starts and stops cleanly", ok);
    }

    [STAThread]
    private static int Main()
    {
        TestMonitorModes();
        TestMonitorSpecialKeys();
        TestAvoidance();
        TestTrackerSmoke();
        Console.WriteLine("TypingCoreTests: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
