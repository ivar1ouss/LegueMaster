using System.Windows;
using LeagueMaster.Core.Exceptions;
using LeagueMaster.Data;

namespace LeagueMaster.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ConnectionStringProvider connectionProvider;
        try
        {
            connectionProvider = ConnectionStringProvider.FromEnvironment();
        }
        catch (DataAccessException ex)
        {
            MessageBox.Show(ex.Message, "LeagueMaster", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        var window = new MainWindow(connectionProvider);
        MainWindow = window;
        window.Show();
    }
}
