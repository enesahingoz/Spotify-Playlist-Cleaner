using System;
using System.IO;
using System.Net;
using System.Reflection;
using System.Windows;
using System.Windows.Markup;

namespace SpotifyManager
{
    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            ConfigureTls();

            var app = new Application();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            app.DispatcherUnhandledException += delegate(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
            {
                MessageBox.Show(
                    L.F("msg_unexpected_error", e.Exception.Message),
                    L.AppTitle,
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                e.Handled = true;
            };

            Window mainWindow = LoadMainWindow();
            var controller = new MainWindowController(mainWindow);
            app.Run(mainWindow);
        }

        private static void ConfigureTls()
        {
            try
            {
                // Enable TLS 1.2 (3072) and TLS 1.3 (12288) on .NET Framework 4.x
                ServicePointManager.SecurityProtocol =
                    SecurityProtocolType.Tls12 | (SecurityProtocolType)3072 | (SecurityProtocolType)12288;
            }
            catch
            {
                try
                {
                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | (SecurityProtocolType)3072;
                }
                catch
                {
                }
            }
        }

        private static Window LoadMainWindow()
        {
            var asm = Assembly.GetExecutingAssembly();
            using (var stream = asm.GetManifestResourceStream("MainWindow.xaml"))
            {
                if (stream != null)
                {
                    return (Window)XamlReader.Load(stream);
                }
            }

            // Fallback to file next to executable for development
            var localPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "src", "MainWindow.xaml");
            if (File.Exists(localPath))
            {
                using (var fs = File.OpenRead(localPath))
                {
                    return (Window)XamlReader.Load(fs);
                }
            }

            throw new FileNotFoundException("MainWindow.xaml kaynağı bulunamadı.");
        }
    }
}
