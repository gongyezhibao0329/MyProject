using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using MyProject.Logging;
using MyProject.Settings;

namespace MyProject;

internal static class Program
{
    private const string MutexName = @"Local\MyProject.SingleInstance"; // 单实例互斥量名称

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        AppSettings.Current = AppSettings.Load(); // 启动时加载设置，后续窗体统一从 Current 读取

        using var mutex = new Mutex(
            initiallyOwned: true,
            name: MutexName,
            out bool createdNew);

        if (!createdNew)
        {
            MessageBox.Show(
                "当前系统已运行，无需再次启动。",
                "提示",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            return;
        }

        using (var splash = new SplashForm())
        {
            splash.Show();
            splash.Refresh();
            Application.DoEvents();

            var stopwatch = Stopwatch.StartNew();
            while (stopwatch.ElapsedMilliseconds < 1500)
            {
                Application.DoEvents();
                Thread.Sleep(30);
            }

            splash.Close();
        }

        LogService.CleanupOldLogs(); // 启动时清理超过 30 天的日志文件

        Application.Run(new MainForm());

        GC.KeepAlive(mutex);
    }
}