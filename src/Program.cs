using System;
using System.IO;
using System.Threading;
using System.Windows;

namespace TodoApp
{
    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            string customDataDir = null;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--data-dir", StringComparison.OrdinalIgnoreCase) &&
                        i + 1 < args.Length)
                    {
                        customDataDir = args[i + 1];
                        i++;
                    }
                }
            }

            // Ensure only normal crashes show a friendly message instead of vanishing silently.
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                Exception ex = e.ExceptionObject as Exception;
                string message = ex != null ? ex.Message : "An unexpected error occurred.";
                MessageBox.Show(message, "To-Do Error", MessageBoxButton.OK, MessageBoxImage.Error);
            };

            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            app.DispatcherUnhandledException += delegate(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
            {
                MessageBox.Show(e.Exception.Message, "To-Do Error", MessageBoxButton.OK, MessageBoxImage.Error);
                e.Handled = true;
            };

            TodoStore store = new TodoStore(customDataDir);
            MainWindow window = new MainWindow(store);
            app.Run(window);
            return 0;
        }
    }
}
