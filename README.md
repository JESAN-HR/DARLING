# DARLING · The Mind Behind Your Screen

Open **artifacts\Darling\Darling.Desktop.exe** on Windows x64 with the .NET 10 Desktop Runtime. Keep the folder together. This is an unsigned, per-user portable build. No admin rights, account, cloud processing, service, firewall change or startup task required.

- Click the snowflake or use **Ctrl+Alt+Space**. Drag the header or the orb. The inward arrows switch to compact mode. Close hides to tray. Right-click the tray icon to exit.
- **Stop** or **Ctrl+Alt+Shift+F11** closes dispatch until Rearm. Change both shortcuts in Memory. Windows [reserves F12](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-registerhotkey). Desktop actions require a working emergency key and lock listener.
- Change **Glass opacity** from 32% to 100%. The background shows other windows through its tint. The app uses WPF transparency without capturing the desktop. High contrast forces an opaque base. The [Skydive icon](https://vibrant.design/feed/1gnt76d-skydive-macos-app-icon) informed the glass direction. DARLING uses its own blue snowflake.
- Try “Calculator kholo”, “এখন কয়টা বাজে?”, “Use short replies” or “Remind me in 1 minute: stretch”. Short replies suppress extra personality wording. Reminders need the app running to notify. Missed items are claimed on next launch.
- In **Access**, grant Sample 1, run “PDF gula shajao” and review the proposed moves. Decline or approve, then use **Undo moves**. Only disposable sample names can move. An optional local text search has a separate grant.
- In **Voice**, select a preset, sample language and tone. Click **Test Darling's Voice**. Speech is off by default unless requested. Save personality and voice separately. See [voice guide](docs/VOICE.md).
- **Language** explains a small set of C# diagnostics and built-in commands. **Lists** accepts [two local JSON snapshots](docs/LISTS.md). No Chrome or GitHub account integration.

## Build from source

Windows x64, .NET SDK 10.0.404 with desktop reference packs. Run PowerShell 7 at repository root. All NuGet sources are cleared. The core build works without the optional voice worker.

```powershell
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
dotnet restore Darling.slnx --configfile NuGet.Config --locked-mode
dotnet build Darling.slnx -c Release --no-restore
dotnet run --project Darling.Tests -c Release --no-build
dotnet run --project Darling.WindowsTests -c Release --no-build
dotnet run --project Darling.Desktop -c Release --no-build
dotnet publish Darling.Desktop -c Release --no-restore --no-self-contained -o artifacts/Darling
```

## Optional voice pack

The published folder on this machine includes the pack. A fresh source checkout does not. The first command below is the only network step. It fetches about 116 MB of pinned, publicly available software and weights. It does not install Python or change Windows. Allow 750 MiB of free space for setup. For an offline build, instead copy a previously verified **artifacts/voice-cache** directory and omit the first command.

```powershell
.\voice\Fetch.ps1 -Download
.\voice\Prepare.ps1
dotnet restore Darling.Voice --configfile NuGet.Config --locked-mode
.\voice\Package.ps1
dotnet run --project Darling.WindowsTests -c Release --no-build -- --worker --speech
.\artifacts\Darling\Darling.Desktop.exe
```

The voice pack is resolved relative to the executable. For the development build, optionally run ` .\voice\Package.ps1 -Destination Darling.Desktop/bin/Release/net10.0-windows/Voice` before launching with dotnet run. An interrupted setup can resume. Unexpected lengths or digests fail verification. Remove only the indicated corrupt cache file before retrying.

See [status](STATUS.md), [testing](docs/TESTING.md), [architecture](docs/ARCHITECTURE.md), [privacy and uninstall](docs/SECURITY.md) and [dependencies](docs/MODELS.md).
