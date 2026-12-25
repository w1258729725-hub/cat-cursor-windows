using System;
using System.Collections.Generic;

// Pure typing-rhythm state machine. It never receives or stores text: only
// virtual-key codes are classified into printable / Enter / Backspace / Space,
// and the pressed-key set is transient.
public enum TypingMode
{
    Off = 0,
    Light = 1,
    Active = 2
}

public sealed class TypingResult
{
    public string Action;
    public bool Wake;
}

public sealed class TypingMonitor
{
    private const ushort VK_BACK = 0x08;
    private const ushort VK_RETURN = 0x0D;
    private const ushort VK_SPACE = 0x20;

    private readonly HashSet<ushort> down = new HashSet<ushort>();
    private TypingMode mode = TypingMode.Active;
    private double lastKeyTime = -100.0;
    private double lastAnyKey = -100.0;
    private double lastBackspace = -100.0;
    private double lastSpace = -100.0;
    private double lastBigCue = -100.0;
    private int backspaceRun;
    private int spaceRun;
    private int typingStreak;
    private int bigIndex;
    private int pulse;
    private int flags;

    private static readonly string[] BigSequence = { "meow", "roll", "purr360", "loading", "meow", "purr360" };

    public double LastKeyTime { get { return lastKeyTime; } }
    public TypingMode Mode
    {
        get { return mode; }
        set
        {
            if (mode == value) return;
            mode = value;
            ResetTiming();
        }
    }

    public void ResetTiming()
    {
        lastKeyTime = -100.0;
        lastBackspace = -100.0;
        lastSpace = -100.0;
        lastBigCue = -100.0;
        backspaceRun = 0;
        spaceRun = 0;
        typingStreak = 0;
        bigIndex = 0;
        pulse = 0;
        flags = 0;
    }

    public void Reset()
    {
        down.Clear();
        ResetTiming();
        lastAnyKey = -100.0;
    }

    public void ExpireStale(double now)
    {
        if (down.Count > 0 && now - lastAnyKey > 2.5)
            down.Clear();
    }

    public void OnKeyUp(ushort vkey, double now)
    {
        down.Remove(vkey);
        lastAnyKey = now;
    }

    public TypingResult OnKeyDown(ushort vkey, double now)
    {
        var result = new TypingResult();
        lastAnyKey = now;
        if (down.Contains(vkey))
            return result;
        down.Add(vkey);
        if (mode == TypingMode.Off)
            return result;
        if (IsModifier(vkey) || IsIgnored(vkey))
            return result;
        if (HasShortcutModifier())
            return result;

        bool printable = IsPrintable(vkey);
        bool enter = vkey == VK_RETURN;
        bool back = vkey == VK_BACK;
        bool space = vkey == VK_SPACE;
        if (!printable && !enter && !back && !space)
            return result;

        double gap = lastKeyTime < -1.0 ? 1000.0 : now - lastKeyTime;
        if (gap > 1.5)
        {
            result.Wake = true;
            typingStreak = 0;
        }
        lastKeyTime = now;
        if (pulse < 8)
            pulse++;

        typingStreak = gap > 0.9 ? 1 : typingStreak + 1;

        if (enter)
        {
            flags |= 1;
        }
        if (back)
        {
            if (now - lastBackspace <= 0.45)
                backspaceRun++;
            else
                backspaceRun = 1;
            lastBackspace = now;
            if (backspaceRun >= 3)
            {
                flags |= 2;
                backspaceRun = 0;
                lastBackspace = -100.0;
            }
        }
        if (space)
        {
            if (now - lastSpace <= 0.45)
                spaceRun++;
            else
                spaceRun = 1;
            lastSpace = now;
            if (spaceRun >= 3)
            {
                flags |= 4;
                spaceRun = 0;
                lastSpace = -100.0;
            }
        }

        int bigThreshold = mode == TypingMode.Active ? 10 : 18;
        double bigCooldown = mode == TypingMode.Active ? 6.0 : 10.0;
        if (typingStreak >= bigThreshold && now - lastBigCue >= bigCooldown)
        {
            lastBigCue = now;
            typingStreak = 0;
            if (mode == TypingMode.Active)
            {
                result.Action = BigSequence[bigIndex % BigSequence.Length];
                bigIndex++;
            }
            else
            {
                result.Action = "meow";
            }
        }
        return result;
    }

    public int TakePulse()
    {
        int value = pulse;
        pulse = 0;
        return value;
    }

    public int TakeFlags()
    {
        int value = flags;
        flags = 0;
        return value;
    }

    private bool HasShortcutModifier()
    {
        foreach (ushort key in down)
            if (IsShortcutModifier(key))
                return true;
        return false;
    }

    private static bool IsShortcutModifier(ushort vkey)
    {
        switch (vkey)
        {
            case 0x11: case 0xA2: case 0xA3: // Ctrl
            case 0x12: case 0xA4: case 0xA5: // Alt / AltGr
            case 0x5B: case 0x5C:            // Win
                return true;
        }
        return false;
    }

    private static bool IsModifier(ushort vkey)
    {
        if (IsShortcutModifier(vkey))
            return true;
        switch (vkey)
        {
            case 0x10: case 0xA0: case 0xA1: // Shift
                return true;
        }
        return false;
    }

    private static bool IsIgnored(ushort vkey)
    {
        if (vkey == 0x1B || vkey == 0x09 || vkey == 0x14 || vkey == 0x5D)
            return true;
        if (vkey >= 0x90 && vkey <= 0x93) return true; // Num/Scroll Lock
        if (vkey >= 0x70 && vkey <= 0x87) return true; // F1-F24
        switch (vkey)
        {
            case 0x21: case 0x22: case 0x23: case 0x24: // PgUp/PgDn/End/Home
            case 0x25: case 0x26: case 0x27: case 0x28: // arrows
            case 0x2C: case 0x2D: case 0x2E:            // PrintScreen/Insert/Delete
            case 0xAD: case 0xAE: case 0xAF: case 0xB0: case 0xB1: case 0xB2: case 0xB3:
            case 0xA6: case 0xA7: case 0xA8: case 0xA9: case 0xAA: case 0xAB: case 0xAC:
                return true;
        }
        return false;
    }

    private static bool IsPrintable(ushort vkey)
    {
        if (vkey >= 0x30 && vkey <= 0x39) return true; // 0-9
        if (vkey >= 0x41 && vkey <= 0x5A) return true; // A-Z
        if (vkey >= 0x60 && vkey <= 0x6F) return true; // numpad
        if (vkey >= 0xBA && vkey <= 0xC0) return true; // OEM ; = , - . / `
        if (vkey >= 0xDB && vkey <= 0xDF) return true; // [ \ ] ' and OEM102
        return vkey == 0xE2;
    }
}
