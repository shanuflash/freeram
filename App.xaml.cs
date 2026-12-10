using System.Threading;
using System.Windows;

namespace FreeRam2
{
    public partial class App : Application
    {
        private const string MutexName = "Global\\FreeRam2_SingleInstance";

        private static Mutex? _mutex;
        private TrayApp? _tray;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            _mutex = new Mutex(true, MutexName, out bool createdNew);
            if (!createdNew)
            {
                _mutex.Dispose();
                _mutex = null;
                MessageBox.Show("FreeRam is already running in the tray.", "FreeRam",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown();
                return;
            }

            _tray = new TrayApp();
        }

        public static void ReleaseMutex()
        {
            try
            {
                _mutex?.ReleaseMutex();
                _mutex?.Dispose();
            }
            catch
            {
                // Ignore.
            }
            _mutex = null;
        }
    }
}
