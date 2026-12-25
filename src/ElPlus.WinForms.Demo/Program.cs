namespace ElPlus.WinForms.Demo;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        if (args.Length >= 2 && string.Equals(args[0], "--screenshot", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                ScreenshotRunner.CaptureAll(Path.GetFullPath(args[1]));
                return 0;
            }
            catch (Exception ex)
            {
                try
                {
                    File.WriteAllText(Path.Combine(Path.GetFullPath(args[1]), "screenshot-error.txt"), ex.ToString());
                }
                catch
                {
                    // 截图错误记录失败时忽略，仍以退出码返回
                }

                return 1;
            }
        }

        Application.Run(new MainForm());
        return 0;
    }
}
