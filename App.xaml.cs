using System.Windows;

namespace X4EdgeShell;

// Le projet reference Windows Forms (pour Screen.AllScreens), ce qui rend
// "Application" et "StartupEventArgs" ambigus : ils existent aussi dans
// System.Windows.Forms. On nomme donc explicitement les types WPF.
public partial class App : System.Windows.Application
{
    protected override void OnStartup(System.Windows.StartupEventArgs e)
    {
        base.OnStartup(e);

        // Un cockpit s'affiche en permanence : une exception non geree ne doit pas
        // fermer la fenetre en pleine partie.
        DispatcherUnhandledException += (_, args) =>
        {
            System.Windows.MessageBox.Show(
                args.Exception.ToString(), "X4EdgeShell — exception");
            args.Handled = true;
        };
    }
}
