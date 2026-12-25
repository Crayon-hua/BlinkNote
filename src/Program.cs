using System;
using System.Threading;
using System.Windows.Forms;

namespace BlinkNote
{
    internal static class Program
    {
        private const string MutexName = @"Local\BlinkNote_SingleInstance_Mutex_v1";
        private const string ActivateMessageName = "BlinkNote_Activate_Instance_v1";

        [STAThread]
        private static void Main(string[] args)
        {
            NativeMethods.EnablePerMonitorDpi();

            uint activateMsg = NativeMethods.RegisterWindowMessage(ActivateMessageName);

            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    NativeMethods.PostMessage((IntPtr)NativeMethods.HWND_BROADCAST, activateMsg, IntPtr.Zero, IntPtr.Zero);
                    return;
                }

                bool startSilent = false;
                if (args != null)
                {
                    foreach (string arg in args)
                    {
                        if (string.Equals(arg, "--silent", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(arg, "/silent", StringComparison.OrdinalIgnoreCase))
                        {
                            startSilent = true;
                        }
                    }
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm(activateMsg, startSilent));
            }
        }
    }
}
