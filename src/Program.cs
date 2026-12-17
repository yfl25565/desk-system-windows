using System;
using System.Linq;
using System.Threading;
using System.Windows;

namespace DeskSystem
{
    static class Program
    {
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
                var card = new Card(Settings.Load(Settings.DefaultPath));
                card.Start();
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
