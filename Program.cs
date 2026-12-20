using System.Threading;

namespace SideSnap;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var instance = new Mutex(true, @"Local\SideSnap.Desktop.v1", out bool created);
        if (!created)
        {
            MessageBox.Show("SideSnap 已在任务栏右下角运行。请点击托盘里的截图图标。", "SideSnap");
            return;
        }
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => MessageBox.Show(e.Exception.Message, "SideSnap 操作未完成", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        Application.Run(new TrayApp());
        GC.KeepAlive(instance);
    }
}
