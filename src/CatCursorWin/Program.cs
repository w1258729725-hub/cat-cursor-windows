using System.Text;

namespace CatCursorWin;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length >= 2 && args[0] == "--render")
        {
            PreviewSheet.RenderContactSheet(args[1]);
            return 0;
        }
        if (args.Length >= 2 && args[0] == "--make-icon")
        {
            PreviewSheet.MakeIcon(args[1]);
            return 0;
        }
        if (args.Length >= 2 && args[0] == "--uitest")
        {
            return RunUiTest(args[1]);
        }
        if (args.Length >= 2 && args[0] == "--selftest")
        {
            var result = SelfTest.Run(args.Length >= 2 ? args[1] : null);
            return result.Passed ? 0 : 1;
        }
        if (args.Length >= 1 && args[0] == "--help")
        {
            const string help = "Cat Cursor Windows\n\n" +
                "交互：移动鼠标小猫跟随；左/右/中键分别出左爪/右爪/双爪；按住左键拖动会伸爪拉伸；滚轮触发翻滚；快速来回晃动鼠标会呼噜转圈或转晕摔倒；不动鼠标会坐下、趴下、睡着。\n" +
                "托盘：右键任务栏猫头可切换毛色、大小、动画预览、声音、毛线球、开机启动。\n\n" +
                "CLI：\n  --render out.png       生成全部状态的预览图\n  --make-icon out.ico    生成应用图标\n  --selftest report.txt  运行内置自检\n";
            string outPath = args.Length >= 2 ? args[1] : Path.Combine(Path.GetTempPath(), "cat-cursor-help.txt");
            File.WriteAllText(outPath, help, Encoding.UTF8);
            return 0;
        }

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.SetCompatibleTextRenderingDefault(false);

        using var mutex = new Mutex(true, @"Local\CatCursorWin.SingleInstance", out bool firstInstance);
        if (!firstInstance)
        {
            MessageBox.Show(
                "小猫已经在运行了。\n请到任务栏右下角的通知区域，右键猫头图标来调整设置或退出。",
                "Cat Cursor Windows",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return 0;
        }

        try
        {
            Application.Run(new CatOverlayForm());
            return 0;
        }
        catch (Exception ex)
        {
            try
            {
                Directory.CreateDirectory(SettingsStore.DataDirectory);
                File.WriteAllText(Path.Combine(SettingsStore.DataDirectory, "last-startup-error.txt"), ex.ToString(), Encoding.UTF8);
            }
            catch (Exception logEx) when (logEx is IOException or UnauthorizedAccessException)
            {
                // The error dialog remains the primary report if the log cannot be written.
            }
            MessageBox.Show(
                "Cat Cursor Windows 启动失败：\n" + ex.Message,
                "Cat Cursor Windows",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return 1;
        }
    }

    private static int RunUiTest(string reportPath)
    {
        var report = new StringBuilder();
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.SetCompatibleTextRenderingDefault(false);
        int exitCode = 1;
        try
        {
            using var form = new CatOverlayForm();
            var guard = new System.Windows.Forms.Timer { Interval = 1500 };
            guard.Tick += (_, _) =>
            {
                guard.Stop();
                report.AppendLine(form.Diagnostics());
                form.SaveLastSurface(Path.ChangeExtension(reportPath, ".png"));
                form.StopForTest();
            };
            guard.Start();
            Application.Run(form);
            report.AppendLine("messageLoopExited=true");
            exitCode = form.TickCount > 0 ? 0 : 1;
        }
        catch (Exception ex)
        {
            report.AppendLine("exception=" + ex);
        }
        string text = report.ToString();
        Console.WriteLine(text);
        string? dir = Path.GetDirectoryName(Path.GetFullPath(reportPath));
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        File.WriteAllText(reportPath, text, Encoding.UTF8);
        return exitCode;
    }
}
