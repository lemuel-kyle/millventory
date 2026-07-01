using System;
using System.Windows;
using System.Threading.Tasks;
using inventory_rice_mill;

namespace inventory_rice_mill
{
    public partial class App : Application
    {
        public App()
        {
            // Handle unhandled exceptions globally
            this.DispatcherUnhandledException += (sender, e) =>
            {
                // Log or handle exception here
                MessageBox.Show($"An error occurred: {e.Exception.Message}");
                e.Handled = true;  // Prevent default exception handler
            };
        }

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            this.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            await inventory_rice_mill.MainWindow.ShowSplashThenMainAsync();
            this.ShutdownMode = ShutdownMode.OnMainWindowClose;
        }
    }
}
