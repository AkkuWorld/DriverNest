using System;
using System.Runtime.InteropServices;
using System.Windows;

namespace DriverNest
{
    public static class Program
    {
        /// <summary>Modo simulación: datos de ejemplo, nunca instala nada real.</summary>
        public static bool Simulate { get; private set; }

        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("shcore.dll")]
        private static extern int SetProcessDpiAwareness(int value);

        /// <summary>
        /// PerMonitorV2 también por código, antes de crear la ventana: junto
        /// con el manifiesto y el TargetFramework 4.8 evita que Windows
        /// escale la app como bitmap borroso en monitores con escala alta.
        /// </summary>
        private static void EnablePerMonitorDpiAwareness()
        {
            try
            {
                // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = -4
                if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return;
            }
            catch { }
            try { SetProcessDpiAwareness(2); } catch { } // PROCESS_PER_MONITOR_DPI_AWARE
        }

        [STAThread]
        public static int Main(string[] args)
        {
            foreach (string a in args)
            {
                if (string.Equals(a, "--simulate", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(a, "/simulate", StringComparison.OrdinalIgnoreCase))
                    Simulate = true;
            }
            string env = Environment.GetEnvironmentVariable("DRIVERNEST_SIMULATE");
            if (!string.IsNullOrWhiteSpace(env) && env.Trim() != "0")
                Simulate = true;

            EnablePerMonitorDpiAwareness();
            Updater.CleanupOldVersion();
            try
            {
                string exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(exe))
                    System.IO.File.Delete(exe + ":Zone.Identifier");
            }
            catch { }
            try
            {
                var application = new Application();
                application.ShutdownMode = ShutdownMode.OnMainWindowClose;
                application.DispatcherUnhandledException += delegate(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
                {
                    try
                    {
                        MessageBox.Show(L.T("DriverNest encontró un problema inesperado:\n\n", "DriverNest ran into an unexpected problem:\n\n") + e.Exception.Message, "DriverNest", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                    catch { }
                    e.Handled = true;
                };
                var window = new MainWindow();
                application.Run(window);
                return 0;
            }
            catch (Exception ex)
            {
                try
                {
                    string details = ex.ToString();
                    try { System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "DriverNest-error.log"), details); } catch { }
                    MessageBox.Show(L.T("DriverNest no pudo iniciar:\n\n", "DriverNest could not start:\n\n") + details, "DriverNest", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                catch { }
                return 1;
            }
        }
    }
}
