// SPDX-License-Identifier: Apache-2.0
using System.Threading;
using System.Windows;

namespace PawPal;

public partial class App : Application
{
    private Mutex? instance;
    private CompanionSession? session;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        instance = new Mutex(initiallyOwned: false, @"Local\PawPal.Desktop", out bool firstInstance);
        if (!firstInstance)
        {
            MessageBox.Show("PawPal is already open. Use its icon in the Windows notification area.",
                "PawPal", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        session = new CompanionSession(this);
        MainWindow = session.Dashboard;
        session.Open();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        session?.Dispose();
        instance?.Dispose();
        base.OnExit(e);
    }
}
