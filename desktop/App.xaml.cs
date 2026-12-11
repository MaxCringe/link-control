using System;
using System.Windows;
using System.Windows.Threading;

namespace LinkControl
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            DispatcherUnhandledException += OnDispatcherUnhandledException;
            Core.Theme.Apply(true);
            MainWindow window = new MainWindow();
            window.Show();
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            // Keep the host alive: a broken frame must never kill the session.
            e.Handled = true;
        }
    }
}
