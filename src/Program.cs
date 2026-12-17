using System;
using System.IO;
using System.Threading;
using System.Windows;

namespace DeskSystem
{
    static class Program
    {
        // 意外結束時留下原因，方便回報
        static void Log(object error)
        {
            try
            {
                File.WriteAllText(Path.Combine(Path.GetDirectoryName(Settings.DefaultPath), "error.log"), DateTime.Now + Environment.NewLine + error);
            }
            catch (IOException)
            {
                // 寫不了就算了
            }
        }

        [STAThread]
        static int Main(string[] args)
        {
            int test = Array.IndexOf(args, "--selftest");
            if (test >= 0 && test + 1 < args.Length) return SelfTest.Run(args[test + 1]);

            using (var mutex = new Mutex(true, "DeskSystem-Instance", out bool isFirst))
            using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, "DeskSystem-Show"))
            {
                if (!isFirst)
                {
                    show.Set();     // 已經在執行了，請它出現在最上面
                    return 0;
                }
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                AppDomain.CurrentDomain.UnhandledException += (a, b) => Log(b.ExceptionObject);
                var card = new Card(Settings.Load(Settings.DefaultPath));
                app.Startup += (a, b) => card.Start();      // 要等 app.Run 之後，背景讀完的資料才回得到畫面
                var waiter = ThreadPool.RegisterWaitForSingleObject(show, (a, b) => card.Dispatcher.BeginInvoke(new Action(() =>
                {
                    card.Rebuild();     // 順便把跑到螢幕外的拉回來
                    card.Raise();
                })), null, -1, false);
                app.Run();
                waiter.Unregister(null);
                return 0;
            }
        }
    }
}
