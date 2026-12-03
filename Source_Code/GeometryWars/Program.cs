using System;
using System.Windows.Forms;
using GeometryWars.Forms;

namespace GeometryWars
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.ThreadException += (s, e) => CrashLog.Write(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => CrashLog.Write(e.ExceptionObject as Exception);
            Application.Run(new GameForm());
        }
    }

    static class CrashLog
    {
        public static void Write(Exception ex)
        {
            try
            {
                string dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GeometryWars");
                System.IO.Directory.CreateDirectory(dir);
                System.IO.File.AppendAllText(System.IO.Path.Combine(dir, "crash.log"), DateTime.Now + "\n" + ex + "\n\n");
            }
            catch { }
        }
    }
}
