using System.Windows;
using RepoMonitor.Desktop.ViewModels;
using RepoMonitor.Desktop.Views;

namespace RepoMonitor.Desktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        WidgetViewModel vm = new();
        vm.LoadPreviewData();
        MainWindow = new WidgetWindow(vm);
        MainWindow.Show();
    }
}
