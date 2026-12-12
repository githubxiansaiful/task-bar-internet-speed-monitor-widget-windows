using System;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Speed Monitor")]
[assembly: AssemblyProduct("Speed Monitor")]

namespace TraySpeedMonitor
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool firstInstance;
            using (var instance = new Mutex(true, @"Local\TraySpeedMonitor", out firstInstance))
            {
                if (!firstInstance)
                    return;

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var monitor = new TrayMonitor())
                    Application.Run(monitor);
            }
        }
    }
}
