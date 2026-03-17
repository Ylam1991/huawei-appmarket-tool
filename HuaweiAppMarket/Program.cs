using System;
using System.Windows.Forms;

namespace HuaweiAppMarket;

static class Program
{
    [STAThread]
    static void Main()
    {
        // 声明 Per-Monitor DPI 感知，确保高 DPI 屏幕下窗口尺寸正确
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        ApplicationConfiguration.Initialize();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        ThemeManager.Initialize();
        Application.Run(new MainForm());
        ThemeManager.Dispose();
    }
}
