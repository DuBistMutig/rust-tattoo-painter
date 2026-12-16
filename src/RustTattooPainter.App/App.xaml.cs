using System.Threading;
using System.Windows;

namespace RustTattooPainter.App;

public partial class App : Application
{
    private Mutex? _instanceMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        _instanceMutex = new Mutex(true, "RustTattooPainter.SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            MessageBox.Show(
                Texts.AlreadyRunning,
                Texts.AppTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Shutdown();
            return;
        }

        DispatcherUnhandledException += (_, args) =>
        {
            AppLog.Write(Texts.UnhandledLog(args.Exception));
            MessageBox.Show(
                args.Exception.ToString(),
                Texts.ErrorTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            args.Handled = true;
        };

        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_instanceMutex is not null)
        {
            try
            {
                _instanceMutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
            }
            _instanceMutex.Dispose();
        }
        base.OnExit(e);
    }
}
