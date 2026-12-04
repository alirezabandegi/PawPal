// SPDX-License-Identifier: Apache-2.0
using System;
using System.IO;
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

        string? dataDirectory = null;
        int dataArgument = Array.IndexOf(e.Args, "--data-dir");
        if (dataArgument >= 0)
        {
            try
            {
                if (dataArgument == e.Args.Length - 1 || !Path.IsPathFullyQualified(e.Args[dataArgument + 1]))
                    throw new ArgumentException("Expected a fully qualified directory.");
                dataDirectory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(e.Args[dataArgument + 1]));
                if (dataDirectory.StartsWith(@"\", StringComparison.Ordinal))
                    throw new ArgumentException("Expected a local directory.");
            }
            catch (Exception error) when (error is ArgumentException or IOException or NotSupportedException)
            {
                MessageBox.Show("Use --data-dir followed by the full path of a writable local folder.",
                    "PawPal", MessageBoxButton.OK, MessageBoxImage.Warning);
                Shutdown(2);
                return;
            }
        }

        session = new CompanionSession(this, dataDirectory);
        MainWindow = session.Dashboard;
        if (!System.Array.Exists(e.Args, value => value == "--tray"))
            session.Open();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        session?.Dispose();
        instance?.Dispose();
        base.OnExit(e);
    }
}
