# Running PawPal Foundation

Requires Windows 11 on x64. This is the unsigned Foundation development build. Windows may show a publisher warning. Only run a copy from a source you trust after verifying its checksum. Follow your Windows security settings.

1. Save the ZIP and its checksum file together.
2. Run `Get-FileHash .\PawPal-v0.1.0-win-x64-portable.zip -Algorithm SHA256` in PowerShell and compare the result with the accompanying checksum.
3. Extract the entire ZIP into a folder you can write to, such as a new folder under Downloads.
4. Open `PawPal.exe` from the extracted folder. The ZIP includes the runtime.
5. Choose a companion and name it. Select a display, then apply a corner preset or draw a custom habitat.
6. Close the dashboard to keep the pet running. Open the Windows notification area and choose **Exit PawPal** to stop it.

PawPal keeps preferences at `%LOCALAPPDATA%\PawPal\preferences.json` with a backup beside it. To remove the portable build, exit PawPal and delete the extracted folder. Delete the local PawPal data directory only if you also want to remove the companion and settings. There is no installer for this milestone.

Interactive Windows 11 validation is pending for this development candidate.


## Per-user installer

From v0.8.0 onward, GitHub prereleases include a Windows x64 installer. Exit PawPal from the notification area before installing or upgrading. Run the setup EXE to install PawPal for your Windows user and add a Start menu shortcut. For an upgrade, use the same install location. Downloads contain the runtime, so the installer and installed app work offline. Setup and the portable build share the same local preferences, including the companion and habitat. Uninstall from Windows Settings to remove the installed copy and shortcut. Your local companion data is retained.

### Choose a save folder

PawPal uses `%LOCALAPPDATA%\PawPal` for standard launches. If your Windows account or test session restricts that directory, pass an absolute path to a folder you can write to.

```powershell
.\PawPal.exe --data-dir "C:\Users\YourName\Documents\PawPal Data"
```

Use the same path for each launch of that profile. An existing profile can be transferred with **Companions, routines and backups**.
