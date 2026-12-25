using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace CatCursorWin;

internal static class PreviewSheet
{
    private static readonly (CatState State, string Label)[] Cells =
    {
        (CatState.Idle, "站立 · idle"),
        (CatState.Walk, "走路 · walk"),
        (CatState.Run, "奔跑 · run"),
        (CatState.Sit, "坐下 · sit"),
        (CatState.LieDown, "趴下 · lieDown"),
        (CatState.Sleep, "睡觉 · sleep"),
        (CatState.Wake, "醒来 · wake"),
        (CatState.PawLeft, "左爪 · pawLeft"),
        (CatState.PawRight, "右爪 · pawRight"),
        (CatState.PawBoth, "双爪 · pawBoth"),
        (CatState.Stretch, "拖拽 · stretch"),
        (CatState.Roll, "翻滚 · roll"),
        (CatState.Purr, "呼噜转圈 · purr"),
        (CatState.SpinFall, "转晕摔倒 · spinFall"),
        (CatState.Meow, "喵 · meow"),
    };

    public static void RenderContactSheet(string path)
    {
        const int cols = 5;
        const int cellW = 280;
        const int cellH = 232;
        const int margin = 28;
        const int header = 78;
        int rowsPerCoat = (int)Math.Ceiling(Cells.Length / (double)cols);
        int sectionH = rowsPerCoat * cellH + 34;
        int width = margin * 2 + cols * cellW;
        int height = header + 2 * sectionH + margin;

        using var bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.Clear(Color.FromArgb(236, 235, 231));

        using (var ink = new SolidBrush(Color.FromArgb(27, 29, 36)))
        using (var dim = new SolidBrush(Color.FromArgb(98, 100, 108)))
        using (var titleFont = new Font("Microsoft YaHei UI", 21f, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var subFont = new Font("Microsoft YaHei UI", 12f, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var labelFont = new Font("Microsoft YaHei UI", 12f, FontStyle.Bold, GraphicsUnit.Pixel))
        {
            g.DrawString("Cat Cursor Windows", titleFont, ink, margin, 16);
            g.DrawString("原生 Windows 桌面宠物 · 程序化矢量渲染 · 不依赖 WebView2 / Electron", subFont, dim, margin + 2, 48);

            using var renderer = new CatRenderer();
            string[] coats = { "black", "orange" };
            string[] coatNames = { "黑猫 / black", "橘猫 / orange" };
            using var cardFill = new SolidBrush(Color.FromArgb(247, 246, 242));
            using var cardLine = new Pen(Color.FromArgb(220, 219, 214), 1f);
            using var coatFill = new SolidBrush(Color.FromArgb(34, 36, 44));
            using var coatText = new SolidBrush(Color.FromArgb(248, 248, 244));
            using var pillFont = new Font("Microsoft YaHei UI", 12.5f, FontStyle.Bold, GraphicsUnit.Pixel);

            for (int ci = 0; ci < coats.Length; ci++)
            {
                int sectionTop = header + ci * sectionH;
                g.FillRectangle(coatFill, margin + 4, sectionTop + 2, 132, 25);
                g.DrawString(coatNames[ci], pillFont, coatText, margin + 4, sectionTop + 2);

                for (int i = 0; i < Cells.Length; i++)
                {
                    int col = i % cols;
                    int row = i / cols;
                    var rect = new RectangleF(margin + col * cellW + 5, sectionTop + 30 + row * cellH + 4, cellW - 10, cellH - 8);
                    using (var card = RoundedRect(rect, 18f))
                    {
                        g.FillPath(cardFill, card);
                        g.DrawPath(cardLine, card);
                    }
                    var frame = BuildFrame(Cells[i].State);
                    renderer.DrawCat(g, rect.X + rect.Width / 2f, rect.Y + rect.Height * 0.56f, frame, coats[ci], 0.70f);
                    using var labelBrush = new SolidBrush(Color.FromArgb(50, 53, 62));
                    g.DrawString(Cells[i].Label, labelFont, labelBrush, rect.X + 13, rect.Y + 10);
                }
            }
        }

        string? dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        bmp.Save(path, ImageFormat.Png);
    }

    public static void MakeIcon(string path)
    {
        using var bmp = new Bitmap(256, 256, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);
            using var renderer = new CatRenderer();
            renderer.DrawIconArt(g, 256f);
        }
        string? dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        if (path.EndsWith(".ico", StringComparison.OrdinalIgnoreCase))
        {
            using var png = new MemoryStream();
            bmp.Save(png, ImageFormat.Png);
            byte[] pngBytes = png.ToArray();
            using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
            using var bw = new BinaryWriter(fs);
            bw.Write((ushort)0);
            bw.Write((ushort)1);
            bw.Write((ushort)1);
            bw.Write((byte)0);
            bw.Write((byte)0);
            bw.Write((byte)0);
            bw.Write((byte)0);
            bw.Write((ushort)1);
            bw.Write((ushort)32);
            bw.Write((uint)pngBytes.Length);
            bw.Write((uint)22);
            bw.Write(pngBytes);
            bw.Flush();
        }
        else
        {
            bmp.Save(path, ImageFormat.Png);
        }
    }

    private static GraphicsPath RoundedRect(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        float d = radius * 2f;
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static CatFrame BuildFrame(CatState state)
    {
        var frame = new CatFrame
        {
            State = state,
            GlobalTime = 2.65,
            Heading = 0,
            Speed = state is CatState.Walk or CatState.Run ? 180 : 0,
            GaitPhase = 2.15,
            LookX = 0.25,
            LookY = 0.15,
            PawLocalX = 100,
            PawLocalY = 26,
            ActivePaw = 0,
        };
        switch (state)
        {
            case CatState.Idle:
                frame.Progress = 0.35;
                break;
            case CatState.Walk:
                frame.Progress = 0.33;
                break;
            case CatState.Run:
                frame.Progress = 0.5;
                frame.Speed = 430;
                break;
            case CatState.Sit:
                frame.Progress = 0.4;
                break;
            case CatState.LieDown:
                frame.Progress = 0.86;
                break;
            case CatState.Sleep:
                frame.Progress = 1.2;
                frame.GlobalTime = 3.4;
                break;
            case CatState.Wake:
                frame.Progress = 0.45;
                break;
            case CatState.PawLeft:
                frame.Progress = 0.46;
                frame.ActivePaw = -1;
                frame.PawLocalX = 102;
                frame.PawLocalY = 26;
                frame.HeldPaw = false;
                break;
            case CatState.PawRight:
                frame.Progress = 0.46;
                frame.ActivePaw = 1;
                frame.PawLocalX = 102;
                frame.PawLocalY = 38;
                frame.HeldPaw = false;
                break;
            case CatState.PawBoth:
                frame.Progress = 0.48;
                frame.ActivePaw = 2;
                frame.PawLocalX = 104;
                frame.PawLocalY = 34;
                frame.HeldPaw = true;
                break;
            case CatState.Stretch:
                frame.Progress = 1;
                frame.StateTime = 0.35;
                frame.ActivePaw = 2;
                frame.PawLocalX = 108;
                frame.PawLocalY = 28;
                frame.HeldPaw = true;
                break;
            case CatState.Roll:
                frame.Progress = 0.31;
                frame.RollSign = 1;
                break;
            case CatState.Purr:
                frame.Progress = 0.46;
                break;
            case CatState.SpinFall:
                frame.Progress = 0.80;
                frame.GlobalTime = 1.72;
                break;
            case CatState.Meow:
                frame.Progress = 0.45;
                break;
        }
        return frame;
    }
}
