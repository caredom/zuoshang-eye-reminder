using System;
using System.Threading;
using System.Windows;

namespace EyePet
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            bool created = false;
            using (Mutex mutex = new Mutex(true, "EyePet_SingleInstance_v1", out created))
            {
                if (!created)
                {
                    MessageBox.Show(AppInfo.Name + "已经在运行啦～\n看看屏幕右下角的托盘图标。", AppInfo.Name);
                    return;
                }

                AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
                {
                    EyePetApp.Log(e.ExceptionObject.ToString());
                };

                EyePetApp app = new EyePetApp(args);
                app.Run();
                GC.KeepAlive(mutex);
            }
        }
    }
}
