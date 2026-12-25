using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace CatCursorWin;

internal sealed class CoatPalette
{
    public required string Name { get; init; }
    public required Color FurA { get; init; }
    public required Color FurB { get; init; }
    public required Color FurSolid { get; init; }
    public required bool Striped { get; init; }
    public required Color Stripe { get; init; }
    public required Color Outline { get; init; }
    public required Color EarInner { get; init; }
    public required Color EyeWhite { get; init; }
    public required Color Pupil { get; init; }
    public required Color EyeLine { get; init; }
    public required Color Lid { get; init; }
    public required Color Mouth { get; init; }
    public required Color Nose { get; init; }
    public required Color Whisker { get; init; }
    public required Color Toe { get; init; }
    public required Color Rim { get; init; }

    public static readonly CoatPalette Black = new()
    {
        Name = "black",
        FurA = Color.FromArgb(41, 44, 54),
        FurB = Color.FromArgb(10, 11, 15),
        FurSolid = Color.FromArgb(17, 18, 23),
        Striped = false,
        Stripe = Color.FromArgb(17, 18, 23),
        Outline = Color.FromArgb(247, 247, 242),
        EarInner = Color.FromArgb(183, 98, 111),
        EyeWhite = Color.FromArgb(244, 185, 48),
        Pupil = Color.FromArgb(22, 14, 5),
        EyeLine = Color.FromArgb(20, 15, 8),
        Lid = Color.FromArgb(241, 184, 56),
        Mouth = Color.FromArgb(236, 160, 173),
        Nose = Color.FromArgb(240, 143, 160),
        Whisker = Color.FromArgb(200, 245, 245, 245),
        Toe = Color.FromArgb(58, 62, 77),
        Rim = Color.FromArgb(125, 77, 82, 102),
    };

    public static readonly CoatPalette Orange = new()
    {
        Name = "orange",
        FurA = Color.FromArgb(255, 183, 94),
        FurB = Color.FromArgb(229, 127, 38),
        FurSolid = Color.FromArgb(241, 145, 54),
        Striped = true,
        Stripe = Color.FromArgb(188, 87, 20),
        Outline = Color.FromArgb(248, 247, 243),
        EarInner = Color.FromArgb(247, 177, 164),
        EyeWhite = Color.FromArgb(255, 246, 226),
        Pupil = Color.FromArgb(43, 21, 8),
        EyeLine = Color.FromArgb(70, 34, 10),
        Lid = Color.FromArgb(77, 35, 10),
        Mouth = Color.FromArgb(107, 20, 32),
        Nose = Color.FromArgb(208, 103, 118),
        Whisker = Color.FromArgb(180, 86, 44, 16),
        Toe = Color.FromArgb(183, 86, 18),
        Rim = Color.FromArgb(115, 255, 233, 185),
    };

    public static CoatPalette Get(string coat) => coat == "orange" ? Orange : Black;
}

internal sealed class RenderBrushes : IDisposable
{
    public readonly Pen OutlineWide;
    public readonly Pen Outline;
    public readonly Pen TailOutline;
    public readonly Pen LegOutline;
    public readonly Pen TailFill;
    public readonly Pen LegFill;
    public readonly Pen StripePen;
    public readonly Pen ToePen;
    public readonly Pen EyeOutline;
    public readonly Pen LidPen;
    public readonly Pen WhiskerPen;
    public readonly Pen MouthPen;
    public readonly Pen RimPen;
    public readonly Pen ImpactWhite;
    public readonly Pen ImpactAmber;
    public readonly SolidBrush OutlineBrush;
    public readonly SolidBrush InnerEarBrush;
    public readonly SolidBrush EyeWhiteBrush;
    public readonly SolidBrush PupilBrush;
    public readonly SolidBrush NoseBrush;
    public readonly SolidBrush MouthDarkBrush;
    public readonly LinearGradientBrush FurBrush;
    public readonly Color OutlineColor;

    public RenderBrushes(CoatPalette p)
    {
        OutlineColor = p.Outline;
        OutlineWide = RoundPen(p.Outline, 25f);
        Outline = RoundPen(p.Outline, 9.5f);
        TailOutline = RoundPen(p.Outline, 25f);
        LegOutline = RoundPen(p.Outline, 24f);
        FurBrush = new LinearGradientBrush(
            new PointF(-86, -62),
            new PointF(52, 58),
            p.FurA,
            p.FurB);
        TailFill = new Pen(FurBrush, 15.5f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };
        LegFill = new Pen(FurBrush, 14.5f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };
        StripePen = RoundPen(p.Stripe, 6.0f);
        ToePen = RoundPen(p.Toe, 2.2f);
        EyeOutline = RoundPen(p.EyeLine, 1.9f);
        LidPen = RoundPen(p.Lid, 3.3f);
        WhiskerPen = RoundPen(p.Whisker, 2.0f);
        MouthPen = RoundPen(p.Mouth, 2.6f);
        RimPen = RoundPen(p.Rim, 4.2f);
        ImpactWhite = RoundPen(Color.FromArgb(245, 248, 248, 244), 7.0f);
        ImpactAmber = RoundPen(Color.FromArgb(238, 181, 50), 3.4f);
        OutlineBrush = new SolidBrush(p.Outline);
        InnerEarBrush = new SolidBrush(p.EarInner);
        EyeWhiteBrush = new SolidBrush(p.EyeWhite);
        PupilBrush = new SolidBrush(p.Pupil);
        NoseBrush = new SolidBrush(p.Nose);
        MouthDarkBrush = new SolidBrush(Color.FromArgb(89, 28, 34));
    }

    private static Pen RoundPen(Color color, float width) => new(color, width)
    {
        StartCap = LineCap.Round,
        EndCap = LineCap.Round,
        LineJoin = LineJoin.Round,
    };

    public void Dispose()
    {
        OutlineWide.Dispose();
        Outline.Dispose();
        TailOutline.Dispose();
        LegOutline.Dispose();
        TailFill.Dispose();
        LegFill.Dispose();
        FurBrush.Dispose();
        StripePen.Dispose();
        ToePen.Dispose();
        EyeOutline.Dispose();
        LidPen.Dispose();
        WhiskerPen.Dispose();
        MouthPen.Dispose();
        RimPen.Dispose();
        ImpactWhite.Dispose();
        ImpactAmber.Dispose();
        OutlineBrush.Dispose();
        InnerEarBrush.Dispose();
        EyeWhiteBrush.Dispose();
        PupilBrush.Dispose();
        NoseBrush.Dispose();
        MouthDarkBrush.Dispose();
    }
}

/// <summary>
/// Clean-room vector renderer for the Windows companion. All shapes are emitted
/// into a 32-bit ARGB canvas, which the overlay uploads as a layered window.
/// </summary>
public sealed class CatRenderer : IDisposable
{
    private readonly Dictionary<string, RenderBrushes> _brushes = new();
    private readonly FontFamily _uiFont;
    private readonly FontFamily _bubbleFont;
    private readonly SolidBrush _whiteBrush = new(Color.FromArgb(248, 248, 244));
    private readonly SolidBrush _effectAmber = new(Color.FromArgb(255, 205, 72));
    private readonly SolidBrush _effectPink = new(Color.FromArgb(255, 108, 138));
    private readonly SolidBrush _effectText = new(Color.FromArgb(63, 68, 82));
    private readonly Pen _effectOutline = new(Color.FromArgb(248, 248, 244), 3.8f)
    {
        LineJoin = LineJoin.Round,
        StartCap = LineCap.Round,
        EndCap = LineCap.Round,
    };

    public CatRenderer()
    {
        _uiFont = new FontFamily("Segoe UI");
        _bubbleFont = new FontFamily("Arial");
        _brushes["black"] = new RenderBrushes(CoatPalette.Black);
        _brushes["orange"] = new RenderBrushes(CoatPalette.Orange);
    }

    public void Dispose()
    {
        foreach (var b in _brushes.Values)
            b.Dispose();
        _uiFont.Dispose();
        _bubbleFont.Dispose();
        _whiteBrush.Dispose();
        _effectAmber.Dispose();
        _effectPink.Dispose();
        _effectText.Dispose();
        _effectOutline.Dispose();
    }

    public void DrawCat(Graphics g, float cx, float cy, CatFrame f, string coat, float scale)
    {
        var palette = CoatPalette.Get(coat);
        var b = _brushes[palette.Name];
        double p = f.Progress;
        double t = f.GlobalTime;

        bool walk = f.State == CatState.Walk;
        bool run = f.State == CatState.Run;
        bool sitting = f.State == CatState.Sit;
        bool lying = f.State == CatState.LieDown;
        bool sleeping = f.State == CatState.Sleep;
        bool waking = f.State == CatState.Wake;
        bool stretching = f.State == CatState.Stretch;
        bool rolling = f.State == CatState.Roll;
        bool purring = f.State == CatState.Purr;
        bool spinning = f.State == CatState.SpinFall;
        bool meowing = f.State == CatState.Meow;
        bool pawState = f.State is CatState.PawLeft or CatState.PawRight or CatState.PawBoth;

        double lieAmount = sleeping ? 1 : lying ? Smooth(Clamp((p - 0.08) / 0.82)) : 0;
        double wakeAmount = waking ? Smooth(Clamp(p / 0.62)) : 1;
        double spinTip = spinning ? Smooth(Clamp((p - 0.52) / 0.28)) : 0;
        double purrProgress = purring ? Smooth(Clamp(p)) : 0;
        double rollAngle = rolling ? p * Math.PI * 2 * f.RollSign : 0;
        double rollCos = rolling ? Math.Cos(rollAngle) : 1;
        if (Math.Abs(rollCos) < 0.035)
            rollCos = rollCos < 0 ? -0.035 : 0.035;

        double bodyDx = 0, bodyDy = 0, bodySx = 1, bodySy = 1;
        double headDx = 0, headDy = 0, headTurn = 0;
        if (sitting)
        {
            bodySx = 0.89;
            bodySy = 1.07;
            headDx = 6;
            bodyDy = -1.5;
        }
        if (lieAmount > 0)
        {
            bodySx = 1 + 0.06 * lieAmount;
            bodySy = 1 + 0.085 * lieAmount;
            headDx = 8 * lieAmount;
            headDy = 15 * lieAmount;
            headTurn = 0.23 * lieAmount;
        }
        if (waking)
        {
            // Start slightly compressed, then rise into the normal stance.
            double start = 1 - wakeAmount;
            bodySx *= 1 + 0.06 * start;
            bodySy *= 1 + 0.085 * start;
            headDx += 8 * start;
            headDy += 14 * start;
            headTurn += 0.22 * start;
        }
        if (walk)
        {
            bodyDy = -Math.Abs(Math.Sin(f.GaitPhase)) * 2.4;
            bodySx = 1.015;
        }
        if (run)
        {
            bodyDy = -Math.Abs(Math.Sin(f.GaitPhase)) * 4.0;
            bodySx = 1.07;
            bodySy = 0.97;
        }
        if (stretching)
        {
            bodySx = 1.12;
            bodyDy = 2;
            headDx = 12;
        }
        if (meowing)
        {
            headDy -= 3 * Math.Sin(Math.PI * Clamp(p));
            headTurn -= 0.09 * Math.Sin(Math.PI * Clamp(p));
        }
        double breathe = sleeping || lying ? Math.Sin(t * 1.45) * 1.8 : Math.Sin(t * 2.1) * 0.8;
        bodySy += breathe * 0.012;
        headDy += breathe * 0.16;
        headTurn += Math.Clamp(f.LookY, -1, 1) * 0.18;

        double extraRotation = 0;
        if (purring)
            extraRotation += Math.PI * 2 * purrProgress;
        if (spinning)
            extraRotation += Math.PI * 6 * EaseOutCubic(Clamp(p / 0.62));

        var outer = g.Save();
        g.TranslateTransform(cx, cy);
        g.ScaleTransform(scale, scale);
        DrawShadow(g, f, lieAmount, spinning, spinTip);

        var bodyState = g.Save();
        g.RotateTransform((float)((f.Heading + extraRotation) * 180.0 / Math.PI));
        if (rolling)
            g.ScaleTransform(1f, (float)rollCos);
        if (spinTip > 0)
            g.ScaleTransform((float)(1 + 0.12 * spinTip), (float)(1 - 0.32 * spinTip));
        g.TranslateTransform((float)bodyDx, (float)bodyDy);

        // Geometry: body, head, ears, tail.
        float bRx = 49f * (float)bodySx;
        float bRy = 40f * (float)bodySy;
        var bodyMainRect = new RectangleF(-20f - bRx, -bRy, bRx * 2, bRy * 2);
        var bodyRumpRect = new RectangleF(-48f - 35f * (float)bodySx, -33f * (float)bodySy, 70f * (float)bodySx, 66f * (float)bodySy);
        var bodyShoulderRect = new RectangleF(4f - 35f * (float)bodySx, -35f * (float)bodySy, 70f * (float)bodySx, 70f * (float)bodySy);

        using var bodyMain = new GraphicsPath();
        using var bodyRump = new GraphicsPath();
        using var bodyShoulder = new GraphicsPath();
        bodyMain.AddEllipse(bodyMainRect);
        bodyRump.AddEllipse(bodyRumpRect);
        bodyShoulder.AddEllipse(bodyShoulderRect);

        float hx = 42f + (float)headDx;
        float hy = (float)headDy;
        float pivotX = 28f + (float)headDx;
        var headBase = new GraphicsPath();
        headBase.AddEllipse(hx - 32f, hy - 34f, 64f, 68f);
        using var earL = PolygonPath(
            new PointF(hx - 21f, hy - 27f),
            new PointF(hx + 9f, hy - 22f),
            new PointF(hx + 6f, hy - 57f));
        using var earR = PolygonPath(
            new PointF(hx - 21f, hy + 27f),
            new PointF(hx + 9f, hy + 22f),
            new PointF(hx + 6f, hy + 57f));
        using var headMatrix = new Matrix();
        headMatrix.RotateAt((float)(headTurn * 180.0 / Math.PI), new PointF(pivotX, hy));
        headBase.Transform(headMatrix);
        earL.Transform(headMatrix);
        earR.Transform(headMatrix);
        using var headPath = headBase;

        double swaySpeed = purring ? 7.8 : sleeping || lying ? 1.35 : walk || run ? 4.8 : 2.4;
        double swayAmp = purring ? 18 : sleeping || lying ? 4.5 : walk || run ? 8.5 : 10;
        double sway = Math.Sin(t * swaySpeed + 0.35) * swayAmp;
        PointF tail0, tail1, tail2, tail3;
        if (sleeping || lieAmount > 0.55)
        {
            tail0 = new PointF(-63, 2);
            tail1 = new PointF(-92, 5);
            tail2 = new PointF(-102 - (float)sway * 0.25f, 36);
            tail3 = new PointF(-66, 54);
        }
        else if (spinTip > 0.3)
        {
            tail0 = new PointF(-63, 0);
            tail1 = new PointF(-100, -10);
            tail2 = new PointF(-92 - (float)(20 * spinTip), 44);
            tail3 = new PointF(-55, 52);
        }
        else
        {
            tail0 = new PointF(-64, 3);
            tail1 = new PointF(-91 + (float)sway * 0.3f, 8);
            tail2 = new PointF(-108 + (float)sway, 33);
            tail3 = new PointF(-86 + (float)sway * 0.8f, 55);
        }
        using var tailPath = new GraphicsPath();
        tailPath.AddBezier(tail0, tail1, tail2, tail3);

        // Paw placement (indices: FL, FR, BL, BR).
        float frontX = 20f, rearX = -44f, frontY = 43f, rearY = 41f;
        if (sitting)
        {
            frontX = 27f;
            rearX = -35f;
            frontY = 39f;
            rearY = 38f;
        }
        if (lieAmount > 0.1)
        {
            frontX = 20f + 4f * (float)lieAmount;
            rearX = -42f + 4f * (float)lieAmount;
            frontY = 43f - 11f * (float)lieAmount;
            rearY = 41f - 10f * (float)lieAmount;
        }
        if (stretching)
        {
            rearX = -46f;
            rearY = 42f;
        }
        float gait = 0f;
        if (walk)
            gait = (float)Math.Sin(f.GaitPhase) * 13f;
        else if (run)
            gait = (float)Math.Sin(f.GaitPhase) * 22f;
        PointF FL = new(frontX + gait + 1f, -frontY);
        PointF FR = new(frontX - gait + 1f, frontY);
        PointF BL = new(rearX - gait, -rearY);
        PointF BR = new(rearX + gait, rearY);
        if (rolling)
        {
            FL.Y -= 3f;
            FR.Y += 3f;
            BL.Y -= 3f;
            BR.Y += 3f;
        }

        int pawMask = f.ActivePaw;
        bool hideFL = (pawState || stretching) && (pawMask == -1 || pawMask == 2);
        bool hideFR = (pawState || stretching) && (pawMask == 1 || pawMask == 2);

        var pawCenters = new[] { FL, FR, BL, BR };
        var hidden = new[] { hideFL, hideFR, false, false };
        var shoulderPts = new[]
        {
            new PointF(frontX - 2f, -29f * (float)bodySy),
            new PointF(frontX - 2f, 29f * (float)bodySy),
            new PointF(rearX + 2f, -27f * (float)bodySy),
            new PointF(rearX + 2f, 27f * (float)bodySy),
        };

        var legPaths = new GraphicsPath?[4];
        var pawPaths = new GraphicsPath?[4];
        for (int i = 0; i < 4; i++)
        {
            if (hidden[i])
                continue;
            var leg = new GraphicsPath();
            leg.AddLine(shoulderPts[i], pawCenters[i]);
            legPaths[i] = leg;
            var paw = new GraphicsPath();
            paw.AddEllipse(pawCenters[i].X - 12.5f, pawCenters[i].Y - 9.4f, 25f, 18.8f);
            pawPaths[i] = paw;
        }

        // Sticker outline pass (all white halos first, then fills removes inner seams).
        g.DrawPath(b.TailOutline, tailPath);
        for (int i = 0; i < 4; i++)
        {
            if (legPaths[i] is not null)
                g.DrawPath(b.LegOutline, legPaths[i]!);
            if (pawPaths[i] is not null)
                g.DrawPath(b.Outline, pawPaths[i]!);
        }
        g.DrawPath(b.Outline, bodyRump);
        g.DrawPath(b.Outline, bodyShoulder);
        g.DrawPath(b.Outline, bodyMain);
        g.DrawPath(b.Outline, earL);
        g.DrawPath(b.Outline, earR);
        g.DrawPath(b.Outline, headPath);

        // Fur pass.
        g.DrawPath(b.TailFill, tailPath);
        for (int i = 0; i < 4; i++)
        {
            if (legPaths[i] is not null)
                g.DrawPath(b.LegFill, legPaths[i]!);
            if (pawPaths[i] is not null)
                g.FillPath(b.FurBrush, pawPaths[i]!);
        }
        g.FillPath(b.FurBrush, bodyRump);
        g.FillPath(b.FurBrush, bodyShoulder);
        g.FillPath(b.FurBrush, bodyMain);
        g.FillPath(b.FurBrush, earL);
        g.FillPath(b.FurBrush, earR);
        g.FillPath(b.FurBrush, headPath);

        // Back stripes / rim light.
        var clipState = g.Save();
        g.SetClip(bodyMain, CombineMode.Intersect);
        if (palette.Striped)
        {
            for (int i = 0; i < 6; i++)
            {
                float sx = -62f + i * 15.2f;
                using var stripe = new GraphicsPath();
                stripe.AddBezier(
                    sx - 4f, -bRy - 3f,
                    sx + 8f, -bRy * 0.4f,
                    sx + 8f, bRy * 0.4f,
                    sx - 3f, bRy + 3f);
                g.DrawPath(b.StripePen, stripe);
            }
        }
        else
        {
            using var rim1 = new GraphicsPath();
            rim1.AddBezier(-59, -13, -38, -28, -8, -31, 16, -24);
            g.DrawPath(b.RimPen, rim1);
            using var rim2 = new GraphicsPath();
            rim2.AddBezier(-45, 21, -24, 29, 1, 26, 12, 19);
            g.DrawPath(b.RimPen, rim2);
        }
        g.Restore(clipState);

        // Tail rings on the orange coat.
        if (palette.Striped)
        {
            double[] ts = { 0.26, 0.42, 0.58, 0.74 };
            foreach (double tt in ts)
            {
                PointF pt = BezierPoint(tail0, tail1, tail2, tail3, tt);
                PointF tangent = BezierTangent(tail0, tail1, tail2, tail3, tt);
                float len = MathF.Sqrt(tangent.X * tangent.X + tangent.Y * tangent.Y);
                if (len < 0.01f)
                    continue;
                float nx = -tangent.Y / len;
                float ny = tangent.X / len;
                float half = 6.5f - (float)tt * 1.5f;
                g.DrawLine(b.StripePen, pt.X - nx * half, pt.Y - ny * half, pt.X + nx * half, pt.Y + ny * half);
            }
        }

        // Paw toes.
        for (int i = 0; i < 4; i++)
        {
            if (hidden[i])
                continue;
            var c = pawCenters[i];
            float ly = i < 2 ? 3.2f : 3.0f;
            g.DrawLine(b.ToePen, c.X + 4.2f, c.Y - ly, c.X + 8.0f, c.Y - ly);
            g.DrawLine(b.ToePen, c.X + 4.2f, c.Y + ly, c.X + 8.0f, c.Y + ly);
        }

        // Head details, drawn under the head rotation about the neck pivot.
        var headState = g.Save();
        g.TranslateTransform(pivotX, hy);
        g.RotateTransform((float)(headTurn * 180.0 / Math.PI));
        g.TranslateTransform(-pivotX, -hy);

        using (var innerL = PolygonPath(
                   new PointF(hx - 12f, hy - 29f),
                   new PointF(hx + 2f, hy - 25f),
                   new PointF(hx + 1f, hy - 46f)))
            g.FillPath(b.InnerEarBrush, innerL);
        using (var innerR = PolygonPath(
                   new PointF(hx - 12f, hy + 29f),
                   new PointF(hx + 2f, hy + 25f),
                   new PointF(hx + 1f, hy + 46f)))
            g.FillPath(b.InnerEarBrush, innerR);

        if (palette.Striped)
        {
            using var forehead = new GraphicsPath();
            forehead.AddBezier(hx - 23f, hy - 8f, hx - 20f, hy - 7f, hx - 16f, hy - 6f, hx - 11f, hy - 4f);
            forehead.AddBezier(hx - 25f, hy, hx - 20f, hy, hx - 15f, hy, hx - 8f, hy);
            forehead.AddBezier(hx - 23f, hy + 8f, hx - 20f, hy + 7f, hx - 16f, hy + 6f, hx - 11f, hy + 4f);
            g.DrawPath(b.StripePen, forehead);
            using var cheekL = new GraphicsPath();
            cheekL.AddLine(hx - 7f, hy - 31f, hx - 1f, hy - 22f);
            cheekL.AddLine(hx - 16f, hy - 30f, hx - 11f, hy - 23f);
            g.DrawPath(b.StripePen, cheekL);
            using var cheekR = new GraphicsPath();
            cheekR.AddLine(hx - 7f, hy + 31f, hx - 1f, hy + 22f);
            cheekR.AddLine(hx - 16f, hy + 30f, hx - 11f, hy + 23f);
            g.DrawPath(b.StripePen, cheekR);
        }
        else
        {
            using var brow = new GraphicsPath();
            brow.AddBezier(hx - 18f, hy - 21f, hx - 9f, hy - 27f, hx + 1f, hy - 26f, hx + 8f, hy - 20f);
            g.DrawPath(b.RimPen, brow);
        }

        // Eyes.
        double blink = 0;
        if (!sleeping && !lying && !waking && !spinning && !purring)
        {
            double blinkAt = (t + 1.25) % 4.2;
            if (blinkAt < 0.14)
                blink = Math.Sin(Math.PI * blinkAt / 0.14);
        }
        double eyeOpen = 1.0;
        if (sleeping)
            eyeOpen = 0;
        else if (lying)
            eyeOpen = 1 - Smooth(Clamp((p - 0.25) / 0.55));
        else if (waking)
            eyeOpen = Smooth(Clamp((p - 0.12) / 0.38));
        else
            eyeOpen = 1 - blink;
        bool happyEyes = purring && p > 0.12 && p < 0.9;
        bool dizzyEyes = spinning && p > 0.5;
        DrawEyes(g, b, palette, hx, hy, f.LookX, f.LookY, eyeOpen, happyEyes, dizzyEyes);

        // Nose and mouth.
        PointF noseTip = new(hx + 29.0f, hy);
        using (var nose = PolygonPath(
                   new PointF(hx + 26.0f, hy - 4.2f),
                   new PointF(hx + 26.0f, hy + 4.2f),
                   new PointF(hx + 31.2f, hy),
                   new PointF(hx + 26.0f, hy - 4.2f)))
            g.FillPath(b.NoseBrush, nose);

        double mouthOpen = meowing ? Math.Sin(Math.PI * Clamp(p)) * 0.95 : 0;
        if (mouthOpen > 0.16)
        {
            float mw = 7.0f;
            float mh = 3.0f + 8.5f * (float)mouthOpen;
            g.FillEllipse(b.MouthDarkBrush, hx + 24.5f - mw, hy - mh * 0.55f, mw * 2f, mh * 1.7f);
            g.DrawEllipse(b.MouthPen, hx + 24.5f - mw, hy - mh * 0.55f, mw * 2f, mh * 1.7f);
        }
        else
        {
            using var mouth = new GraphicsPath();
            mouth.AddBezier(hx + 27.5f, hy, hx + 25.5f, hy + 3.6f, hx + 21.5f, hy + 4.4f, hx + 19.5f, hy + 1.2f);
            mouth.AddBezier(hx + 27.5f, hy, hx + 25.5f, hy - 3.6f, hx + 21.5f, hy - 4.4f, hx + 19.5f, hy - 1.2f);
            g.DrawPath(b.MouthPen, mouth);
        }

        // Whiskers.
        using (var whisk = new GraphicsPath())
        {
            whisk.AddBezier(hx + 15f, hy - 30f, hx + 27f, hy - 36f, hx + 38f, hy - 39f, hx + 48f, hy - 42f);
            whisk.AddBezier(hx + 17f, hy - 25f, hx + 29f, hy - 29f, hx + 40f, hy - 31f, hx + 51f, hy - 32f);
            whisk.AddBezier(hx + 15f, hy + 30f, hx + 27f, hy + 36f, hx + 38f, hy + 39f, hx + 48f, hy + 42f);
            whisk.AddBezier(hx + 17f, hy + 25f, hx + 29f, hy + 29f, hx + 40f, hy + 31f, hx + 51f, hy + 32f);
            g.DrawPath(b.WhiskerPen, whisk);
        }
        g.Restore(headState);

        // Reaching front paws render above the body and head.
        if ((pawState || stretching) && f.ActivePaw != 0)
        {
            double kick;
            if (stretching)
            {
                kick = EaseOutCubic(Clamp((f.StateTime <= 0 ? 0.25 : f.StateTime) / 0.14));
                kick = Math.Max(0.78, kick);
            }
            else
            {
                double pp = Clamp(p);
                if (f.HeldPaw)
                    kick = pp < 0.42 ? EaseOutCubic(pp / 0.42) : 1.0;
                else
                    kick = pp < 0.42 ? EaseOutCubic(pp / 0.42) : 1.0 - EaseInCubic(Clamp((pp - 0.42) / 0.58));
            }

            var sides = f.ActivePaw == 2 ? new[] { -1, 1 } : new[] { f.ActivePaw };
            foreach (int side in sides)
            {
                float spread;
                float targetX;
                if (f.ActivePaw == 2)
                {
                    spread = (float)Math.Clamp(Math.Abs(f.PawLocalY) + (stretching ? 10 : 0), stretching ? 28 : 20, stretching ? 62 : 58);
                    targetX = (float)Math.Clamp(f.PawLocalX, stretching ? 88 : 58, 126);
                }
                else
                {
                    spread = (float)Math.Clamp(Math.Abs(f.PawLocalY), 20, 58);
                    targetX = (float)Math.Clamp(f.PawLocalX, 58, 126);
                }
                PointF shoulder = new(22f, side * 27f);
                PointF target = new(targetX, side * spread);
                PointF end = new(
                    shoulder.X + (target.X - shoulder.X) * (float)kick,
                    shoulder.Y + (target.Y - shoulder.Y) * (float)kick);

                using var reach = new GraphicsPath();
                reach.AddBezier(
                    shoulder,
                    new PointF(shoulder.X + (end.X - shoulder.X) * 0.35f, shoulder.Y + (end.Y - shoulder.Y) * 0.35f + side * 8f * (float)kick),
                    new PointF(shoulder.X + (end.X - shoulder.X) * 0.75f, shoulder.Y + (end.Y - shoulder.Y) * 0.75f + side * 3f * (float)kick),
                    end);
                g.DrawPath(b.TailOutline, reach);
                g.DrawPath(b.TailFill, reach);
                g.FillEllipse(b.OutlineBrush, end.X - 14.6f, end.Y - 12.3f, 29.2f, 24.6f);
                g.FillEllipse(b.FurBrush, end.X - 12.2f, end.Y - 9.8f, 24.4f, 19.6f);
                var dirLen = MathF.Sqrt((end.X - shoulder.X) * (end.X - shoulder.X) + (end.Y - shoulder.Y) * (end.Y - shoulder.Y));
                if (dirLen > 1f)
                {
                    float ux = (end.X - shoulder.X) / dirLen;
                    float uy = (end.Y - shoulder.Y) / dirLen;
                    float nx = -uy;
                    float ny = ux;
                    for (int k = -1; k <= 1; k += 2)
                    {
                        float ox = end.X + ux * 4f + nx * k * 3.2f;
                        float oy = end.Y + uy * 4f + ny * k * 3.2f;
                        g.DrawLine(b.ToePen, ox, oy, ox + ux * 4.2f, oy + uy * 4.2f);
                    }
                }

                bool showImpact = pawState && kick > 0.86 &&
                                  ((f.HeldPaw && p >= 0.42 && p < 0.62) || (!f.HeldPaw && p >= 0.32 && p < 0.68));
                if (showImpact)
                    DrawImpact(g, b, shoulder, end);
            }
        }

        g.Restore(bodyState);

        // Screen-facing effects are drawn after undoing the heading rotation.
        if (spinning && p > 0.46)
            DrawStars(g, f, spinTip);
        if ((sleeping || (lying && p > 0.62)) && !spinning)
            DrawZzz(g, f, lying ? Clamp((p - 0.62) / 0.38) : 1.0);
        if (purring)
            DrawHearts(g, f);
        if (meowing)
            DrawMeowBubble(g, p);

        g.Restore(outer);
        for (int i = 0; i < 4; i++)
        {
            legPaths[i]?.Dispose();
            pawPaths[i]?.Dispose();
        }
    }

    private void DrawShadow(Graphics g, CatFrame f, double lieAmount, bool spinning, double spinTip)
    {
        float w = (float)(1 + 0.08 * lieAmount + 0.04 * spinTip);
        float alphaScale = f.State == CatState.Run ? 0.82f : 1f;
        for (int i = 0; i < 3; i++)
        {
            float grow = 1f + i * 0.11f;
            int a = (int)((7 + i * 3) * alphaScale);
            using var brush = new SolidBrush(Color.FromArgb(Math.Clamp(a, 0, 255), 0, 0, 0));
            g.FillEllipse(brush, 4f - 82f * grow * w, 15f - 46f * grow, 164f * grow * w, 92f * grow);
        }
    }

    private static void DrawEyes(Graphics g, RenderBrushes b, CoatPalette p, float hx, float hy, double lookX, double lookY, double open, bool happy, bool dizzy)
    {
        float[] eyeY = { -14.5f, 14.5f };
        foreach (float dy in eyeY)
        {
            float ex = hx + 17.5f;
            float ey = hy + dy;
            if (dizzy)
            {
                float r = 7.2f;
                g.DrawLine(b.LidPen, ex - r, ey - r, ex + r, ey + r);
                g.DrawLine(b.LidPen, ex - r, ey + r, ex + r, ey - r);
                continue;
            }
            if (happy)
            {
                using var arc = new GraphicsPath();
                arc.AddBezier(ex - 8f, ey + 2.5f, ex - 4.5f, ey - 6.5f, ex + 4.5f, ey - 6.5f, ex + 8f, ey + 2.5f);
                g.DrawPath(b.LidPen, arc);
                continue;
            }
            if (open <= 0.1)
            {
                using var arc = new GraphicsPath();
                arc.AddBezier(ex - 8f, ey - 1.0f, ex - 4.5f, ey + 5.0f, ex + 4.5f, ey + 5.0f, ex + 8f, ey - 1.0f);
                g.DrawPath(b.LidPen, arc);
                g.DrawLine(b.LidPen, ex + (dy < 0 ? -8f : 8f), ey - 1f, ex + (dy < 0 ? -11f : 11f), ey - 4.2f);
                continue;
            }

            float rx = 10.6f;
            float ry = 12.2f * (float)open;
            float lx = (float)Math.Clamp(lookX, -1, 1) * 2.3f;
            float ly = (float)Math.Clamp(lookY, -1, 1) * 2.0f;
            g.FillEllipse(b.EyeWhiteBrush, ex - rx, ey - ry, rx * 2, ry * 2);
            g.DrawEllipse(b.EyeOutline, ex - rx, ey - ry, rx * 2, ry * 2);
            float prx = 4.5f;
            float pry = 8.4f * (float)open;
            g.FillEllipse(b.PupilBrush, ex + lx - prx, ey + ly - pry, prx * 2, pry * 2);
            using var shine = new SolidBrush(Color.FromArgb(235, 255, 255, 255));
            g.FillEllipse(shine, ex + lx - 4.1f, ey + ly - pry * 0.78f, 3.2f, 3.4f);
            using var spark = new SolidBrush(Color.FromArgb(160, 255, 255, 255));
            g.FillEllipse(spark, ex + lx + 1.3f, ey + ly + pry * 0.18f, 1.7f, 1.9f);
        }
    }

    private void DrawImpact(Graphics g, RenderBrushes b, PointF shoulder, PointF end)
    {
        float vx = end.X - shoulder.X;
        float vy = end.Y - shoulder.Y;
        float len = MathF.Sqrt(vx * vx + vy * vy);
        if (len < 1f)
            return;
        float ux = vx / len, uy = vy / len;
        float baseX = end.X + ux * 13f;
        float baseY = end.Y + uy * 13f;
        for (int i = -1; i <= 1; i++)
        {
            double a = i * 0.55;
            float dx = ux * (float)Math.Cos(a) - uy * (float)Math.Sin(a);
            float dy = ux * (float)Math.Sin(a) + uy * (float)Math.Cos(a);
            float x1 = baseX + dx * (i == 0 ? 3f : 6f);
            float y1 = baseY + dy * (i == 0 ? 3f : 6f);
            float x2 = baseX + dx * (i == 0 ? 17f : 16f);
            float y2 = baseY + dy * (i == 0 ? 17f : 16f);
            g.DrawLine(b.ImpactWhite, x1, y1, x2, y2);
            g.DrawLine(b.ImpactAmber, x1, y1, x2, y2);
        }
    }

    private void DrawHearts(Graphics g, CatFrame f)
    {
        double p = Clamp(f.Progress);
        for (int i = 0; i < 3; i++)
        {
            double phase = (p * 1.25 + i / 3.0) % 1.0;
            float alpha = (float)(Math.Sin(Math.PI * phase) * (0.95 - 0.25 * phase));
            if (alpha <= 0.03f)
                continue;
            float x = 42f + i * 16f + (float)Math.Sin(phase * Math.PI * 2 + i) * 7f;
            float y = -62f - (float)phase * 52f;
            float s = 0.72f + (float)phase * 0.42f;
            using var heart = HeartPath(x, y, s);
            using var fill = new SolidBrush(Color.FromArgb((int)(alpha * 255), 255, 108, 138));
            g.FillPath(fill, heart);
            using var outline = new Pen(Color.FromArgb((int)(alpha * 235), 248, 248, 244), 2.7f)
            {
                LineJoin = LineJoin.Round,
            };
            g.DrawPath(outline, heart);
        }
        // Tiny purr vibration arcs near the cheeks.
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 2; i++)
            {
                float ox = -2f - i * 9f;
                float oy = side * (62f + i * 10f);
                float wobble = (float)Math.Sin(f.GlobalTime * 18f + i) * 3f;
                using var arc = new GraphicsPath();
                arc.AddBezier(ox, oy - 8f, ox - 7f + wobble, oy - 4f, ox - 7f + wobble, oy + 4f, ox, oy + 8f);
                g.DrawPath(_effectOutline, arc);
            }
        }
    }

    private void DrawStars(Graphics g, CatFrame f, double tip)
    {
        double t = f.GlobalTime;
        for (int i = 0; i < 4; i++)
        {
            double a = t * 4.2 + i * Math.PI / 2;
            float x = (float)Math.Cos(a) * 43f;
            float y = -74f + (float)Math.Sin(a) * 13f;
            using var star = StarPath(x, y, 9.5f + (float)tip * 2.5f, a * 1.7f);
            g.FillPath(_effectAmber, star);
            g.DrawPath(_effectOutline, star);
        }
        if (tip > 0.5)
        {
            using var puff1 = new GraphicsPath();
            puff1.AddBezier(-28f, -30f, -44f, -42f, -54f, -40f, -62f, -28f);
            g.DrawPath(_effectOutline, puff1);
        }
    }

    private void DrawZzz(Graphics g, CatFrame f, double fade)
    {
        double t = f.GlobalTime;
        for (int i = 0; i < 3; i++)
        {
            double ph = (t * 0.34 + i / 3.0) % 1.0;
            float x = 36f + (float)ph * 35f;
            float y = -62f - (float)ph * 56f;
            float size = 15f + (float)ph * 14f;
            float alpha = (float)((1 - ph) * Math.Min(1, ph * 5) * fade * 0.95);
            if (alpha < 0.04f)
                continue;
            DrawOutlinedText(g, "Z", _uiFont, size, x, y, Color.FromArgb((int)(alpha * 255), 72, 78, 96), Color.FromArgb((int)(alpha * 250), 248, 248, 244), 3.6f, (float)((ph - 0.5) * -16));
        }
    }

    private void DrawMeowBubble(Graphics g, double p)
    {
        float env = (float)(Math.Sin(Math.PI * Clamp(p)) * 1.0);
        if (env < 0.1f)
            return;
        float x = 58f + (1 - env) * 8f;
        float y = -70f;
        float a = Math.Clamp(env * 1.35f, 0f, 1f);
        using var bubble = new GraphicsPath();
        bubble.AddEllipse(x - 43f, y - 19f, 86f, 38f);
        bubble.AddPolygon(new[]
        {
            new PointF(x - 25f, y + 12f),
            new PointF(x - 34f, y + 26f),
            new PointF(x - 12f, y + 17f),
        });
        using var white = new SolidBrush(Color.FromArgb((int)(a * 250), 250, 250, 246));
        g.FillPath(white, bubble);
        using var line = new Pen(Color.FromArgb((int)(a * 235), 34, 38, 48), 2.6f) { LineJoin = LineJoin.Round };
        g.DrawPath(line, bubble);
        DrawOutlinedText(g, "MEOW!", _bubbleFont, 14.5f, x - 1f, y - 1f, Color.FromArgb((int)(a * 255), 30, 32, 42), Color.FromArgb(0, 255, 255, 255), 0f, 0f);
    }

    public void DrawBall(Graphics g, float x, float y, float radius, double rotationDeg, float scale = 1f)
    {
        var state = g.Save();
        g.TranslateTransform(x, y);
        g.ScaleTransform(scale, scale);

        using (var shadow = new SolidBrush(Color.FromArgb(34, 0, 0, 0)))
            g.FillEllipse(shadow, -radius * 0.85f + 3f, radius * 0.52f + 4f, radius * 2.15f, radius * 1.15f);

        var white = Color.FromArgb(248, 247, 242);
        var amber = Color.FromArgb(226, 164, 42);
        var light = Color.FromArgb(255, 231, 150);
        var dark = Color.FromArgb(166, 107, 16);
        using (var tailOutlinePath = new Pen(white, 8.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        using (var tailPen = new Pen(amber, 4.0f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        using (var thread = new GraphicsPath())
        {
            float r = radius;
            thread.AddBezier(r * 0.75f, r * 0.28f, r * 1.35f, r * 0.92f, r * 1.55f, r * 0.15f, r * 2.2f, r * 0.62f);
            thread.AddBezier(r * 2.2f, r * 0.62f, r * 2.5f, r * 0.86f, r * 1.95f, r * 1.0f, r * 2.38f, r * 1.2f);
            g.DrawPath(tailOutlinePath, thread);
            g.DrawPath(tailPen, thread);
        }

        using (var halo = new SolidBrush(white))
            g.FillEllipse(halo, -radius - 3.6f, -radius - 3.6f, radius * 2 + 7.2f, radius * 2 + 7.2f);

        g.RotateTransform((float)rotationDeg);
        using (var fill = new LinearGradientBrush(new PointF(-radius, -radius), new PointF(radius, radius), Color.FromArgb(247, 207, 88), Color.FromArgb(220, 156, 42)))
            g.FillEllipse(fill, -radius, -radius, radius * 2, radius * 2);
        using (var rim = new Pen(Color.FromArgb(246, 246, 238), 1.8f))
            g.DrawEllipse(rim, -radius, -radius, radius * 2, radius * 2);
        using (var strand = new Pen(dark, 2.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        using (var strandLight = new Pen(light, 2.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            float r = radius;
            for (int i = -2; i <= 2; i++)
            {
                float off = i * r * 0.34f;
                using var curve = new GraphicsPath();
                curve.AddBezier(-r * 0.82f, off - r * 0.25f, -r * 0.12f, off + r * 0.45f, r * 0.3f, off - r * 0.55f, r * 0.88f, off + r * 0.13f);
                g.DrawPath(i % 2 == 0 ? strand : strandLight, curve);
            }
            for (int i = -1; i <= 1; i++)
            {
                float off = i * r * 0.44f;
                using var curve = new GraphicsPath();
                curve.AddBezier(off - r * 0.2f, -r * 0.86f, off + r * 0.42f, -r * 0.1f, off - r * 0.5f, r * 0.22f, off + r * 0.2f, r * 0.88f);
                g.DrawPath(strand, curve);
            }
        }
        using (var shine = new SolidBrush(Color.FromArgb(105, 255, 255, 255)))
            g.FillEllipse(shine, -radius * 0.62f, -radius * 0.67f, radius * 0.56f, radius * 0.38f);
        g.Restore(state);
    }

    public void DrawIconArt(Graphics g, float size)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        float s = size / 96f;
        var state = g.Save();
        g.TranslateTransform(size / 2f, size / 2f + 2f * s);
        g.ScaleTransform(s, s);
        var pal = CoatPalette.Orange;
        var outline = new SolidBrush(pal.Outline);
        var fur = new SolidBrush(pal.FurSolid);
        using var ears = new GraphicsPath();
        ears.AddPolygon(new[] { new PointF(-30, -19), new PointF(-17, -39), new PointF(-5, -24) });
        ears.AddPolygon(new[] { new PointF(30, -19), new PointF(17, -39), new PointF(5, -24) });
        using var head = new GraphicsPath();
        head.AddEllipse(-31, -27, 62, 56);
        using var whitePen = new Pen(pal.Outline, 11f) { LineJoin = LineJoin.Round };
        g.DrawPath(whitePen, ears);
        g.DrawPath(whitePen, head);
        g.FillPath(fur, ears);
        g.FillPath(fur, head);
        using (var inner = new SolidBrush(pal.EarInner))
        {
            g.FillPolygon(inner, new[] { new PointF(-24, -24), new PointF(-18, -35), new PointF(-11, -26) });
            g.FillPolygon(inner, new[] { new PointF(24, -24), new PointF(18, -35), new PointF(11, -26) });
        }
        using (var stripe = new Pen(pal.Stripe, 3.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            g.DrawLine(stripe, -7, -24, -6, -17);
            g.DrawLine(stripe, 0, -25, 0, -16);
            g.DrawLine(stripe, 7, -24, 6, -17);
        }
        using (var eye = new SolidBrush(pal.EyeWhite))
        using (var pupil = new SolidBrush(pal.Pupil))
        {
            g.FillEllipse(eye, -19, -9, 13, 15);
            g.FillEllipse(eye, 6, -9, 13, 15);
            g.FillEllipse(pupil, -14.2f, -4, 4.4f, 8.5f);
            g.FillEllipse(pupil, 10.8f, -4, 4.4f, 8.5f);
        }
        using (var noseBrush = new SolidBrush(pal.Nose))
            g.FillPolygon(noseBrush, new[] { new PointF(-3.4f, 7), new PointF(3.4f, 7), new PointF(0, 11.4f) });
        using (var mouth = new Pen(pal.Mouth, 2.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            using var m = new GraphicsPath();
            m.AddBezier(0, 11, 0, 14.5f, -4.5f, 15.5f, -6, 13);
            m.AddBezier(0, 11, 0, 14.5f, 4.5f, 15.5f, 6, 13);
            g.DrawPath(mouth, m);
        }
        g.Restore(state);
    }

    private void DrawOutlinedText(Graphics g, string text, FontFamily family, float size, float x, float y, Color fill, Color outline, float outlineWidth, float rotateDeg = 0)
    {
        using var path = new GraphicsPath();
        path.AddString(text, family, (int)FontStyle.Bold, size, new PointF(0, 0), StringFormat.GenericTypographic);
        var bounds = path.GetBounds();
        using var matrix = new Matrix();
        matrix.Translate(-bounds.Width / 2f, -bounds.Height / 2f);
        if (rotateDeg != 0)
            matrix.Rotate(rotateDeg);
        matrix.Translate(x, y);
        path.Transform(matrix);
        if (outlineWidth > 0)
        {
            using var pen = new Pen(outline, outlineWidth) { LineJoin = LineJoin.Round };
            g.DrawPath(pen, path);
        }
        using var brush = new SolidBrush(fill);
        g.FillPath(brush, path);
    }

    private static GraphicsPath HeartPath(float x, float y, float s)
    {
        var path = new GraphicsPath();
        path.AddBezier(x, y + 6f * s, x - 12f * s, y - 3f * s, x - 10.5f * s, y - 14f * s, x, y - 7f * s);
        path.AddBezier(x, y - 7f * s, x + 10.5f * s, y - 14f * s, x + 12f * s, y - 3f * s, x, y + 6f * s);
        path.CloseFigure();
        return path;
    }

    private static GraphicsPath StarPath(float x, float y, float r, double rotation)
    {
        var path = new GraphicsPath();
        var pts = new PointF[10];
        for (int i = 0; i < 10; i++)
        {
            float rr = i % 2 == 0 ? r : r * 0.46f;
            double a = rotation - Math.PI / 2 + i * Math.PI / 5;
            pts[i] = new PointF(x + (float)Math.Cos(a) * rr, y + (float)Math.Sin(a) * rr);
        }
        path.AddPolygon(pts);
        return path;
    }

    private static GraphicsPath PolygonPath(params PointF[] pts)
    {
        var path = new GraphicsPath();
        path.AddPolygon(pts);
        return path;
    }

    private static PointF BezierPoint(PointF p0, PointF p1, PointF p2, PointF p3, double t)
    {
        double u = 1 - t;
        double a = u * u * u, b = 3 * u * u * t, c = 3 * u * t * t, d = t * t * t;
        return new PointF(
            (float)(a * p0.X + b * p1.X + c * p2.X + d * p3.X),
            (float)(a * p0.Y + b * p1.Y + c * p2.Y + d * p3.Y));
    }

    private static PointF BezierTangent(PointF p0, PointF p1, PointF p2, PointF p3, double t)
    {
        double u = 1 - t;
        double x = 3 * u * u * (p1.X - p0.X) + 6 * u * t * (p2.X - p1.X) + 3 * t * t * (p3.X - p2.X);
        double y = 3 * u * u * (p1.Y - p0.Y) + 6 * u * t * (p2.Y - p1.Y) + 3 * t * t * (p3.Y - p2.Y);
        return new PointF((float)x, (float)y);
    }

    private static double Clamp(double v) => Math.Clamp(v, 0, 1);
    private static double Smooth(double t) => t * t * (3 - 2 * t);
    private static double EaseOutCubic(double t) => 1 - Math.Pow(1 - t, 3);
    private static double EaseInCubic(double t) => t * t * t;
}
