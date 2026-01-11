using System.Configuration;
using System.Data;
using System.Windows;
using System.Threading;
using System.Diagnostics;
using System;
using System.Runtime.InteropServices;

namespace MicWidget
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : System.Windows.Application
    {
        private const string MutexName = "MicWidget_SingleInstance_Mutex";
        private static Mutex? _mutex;

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindowAsync(IntPtr hWnd, int nCmdShow);

        private const int SW_RESTORE = 9;

        protected override void OnStartup(StartupEventArgs e)
        {
            bool createdNew;
            try
            {
                _mutex = new Mutex(true, MutexName, out createdNew);
            }
            catch
            {
                createdNew = false;
            }

            if (!createdNew)
            {
                try
                {
                    var current = Process.GetCurrentProcess();
                    var processes = Process.GetProcessesByName(current.ProcessName);
                    foreach (var proc in processes)
                    {
                        if (proc.Id == current.Id)
                            continue;

                        var handle = proc.MainWindowHandle;
                        if (handle != IntPtr.Zero)
                        {
                            ShowWindowAsync(handle, SW_RESTORE);
                            SetForegroundWindow(handle);
                            break;
                        }
                    }
                }
                catch
                {
                    // ignore
                }

                // another instance is running - exit this one
                Shutdown();
                return;
            }

            base.OnStartup(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                _mutex?.ReleaseMutex();
                _mutex?.Dispose();
                _mutex = null;
            }
            catch
            {
                // ignore
            }

            base.OnExit(e);
        }
    }

}
