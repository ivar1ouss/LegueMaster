using System.Windows;
using LeagueMaster.Data;

namespace LeagueMaster.App;

public partial class MainWindow : Window
{
    private readonly ConnectionStringProvider _connectionProvider;

    public MainWindow(ConnectionStringProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
        InitializeComponent();
    }
}
