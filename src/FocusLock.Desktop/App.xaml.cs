using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
namespace FocusLock.Desktop;
public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if(e.Args.Contains("--agent"))
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            await CloseAgent.Run();
            Shutdown();
            return;
        }
        if(Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\FocusLock Ultimate","Owner",null) is string)
            Process.Start(new ProcessStartInfo(Environment.ProcessPath!,"--agent"){UseShellExecute=false});
        new MainWindow().Show();
    }
}
