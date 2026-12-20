namespace ClairSnap;

static class Program
{
    const string MutexName = "ClairSnap.SingleInstance";
    const string SignalName = "ClairSnap.SecondInstance";

    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, MutexName, out bool first);
        if (!first)
        {
            // 已经有一个在跑了：通知它，让它弹个提示，免得用户以为没打开。
            try
            {
                using var signal = EventWaitHandle.OpenExisting(SignalName);
                signal.Set();
            }
            catch { }
            return;
        }

        // 托盘程序一崩就是悄悄消失。兜住 UI 线程上的异常，记日志、提示一下，继续运行。
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            Log.Error("ui", e.Exception);
            MessageBox.Show(L.T("出了点问题，已经记到日志里：\n", "Something went wrong. It has been logged:\n") + e.Exception.Message,
                "ClairSnap", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Error("fatal", (Exception)e.ExceptionObject);
        TaskScheduler.UnobservedTaskException += (_, e) => { Log.Error("task", e.Exception); e.SetObserved(); };

        ApplicationConfiguration.Initialize();
        var app = new TrayApp();

        using var secondInstance = new EventWaitHandle(false, EventResetMode.AutoReset, SignalName);
        var wait = ThreadPool.RegisterWaitForSingleObject(secondInstance, (_, _) => app.OnSecondInstance(), null, Timeout.Infinite, false);

        Application.Run(app);
        wait.Unregister(null);
    }
}
