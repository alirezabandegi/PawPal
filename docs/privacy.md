# Privacy and offline design

The Foundation does not have any application-level network clients, accounts, remote assets, analytics, AI, or update checks. Art is embedded in the executable assembly. The standalone ZIP includes the runtime. Neither editor reads the desktop image or captures keystrokes outside its own window. Monitor integration reads monitor work areas and Windows device labels.

Settings are stored at `%LOCALAPPDATA%\PawPal\preferences.json`. The file contains a schema version, pet species and name, display device label and habitat rectangle, and overlay options. The backup `preferences.json.bak` holds the previous readable save. There is no cloud sync or usage log.

Run-time network observation and disconnected Windows execution are open verification items. See [the test procedure](testing.md).
