# DARLING status · 30 December 2026

**Runnable Windows checkpoint.** Start [Darling.Desktop.exe](artifacts/Darling/Darling.Desktop.exe) from the published folder. The app is unsigned and framework-dependent. This machine’s published folder includes the Voice pack, multilingual Whisper Base under Hearing and Qwen3 4B Q4_K_M under Chat. See [setup and measurements](docs/LOCAL-AI.md). Runtime needs .NET 10 Desktop x64, ordinary user permissions and no account. No automatic downloads. Keep the folder together.

## Implementation and evidence

| Milestone | Implemented and exercised | Pending or blocked |
|---|---|---|
| M0 | Locked restore, Release build, per-user paths, validation, platform diagnostics, DPAPI, SQLite migration, backup, restart and temporary fixtures | Clean Windows profile and physical offline validation |
| M1 | Glass dashboard, compact mode, orb, tray, Stop, keyboard registration and conflict checks, 27 aliases, real Calculator window verification, saved preferences, reminders, study configuration, bounded queue, denial, stale approval, partial move and safe undo | Physical key chords, lock/unlock, tray interaction, mixed-DPI movement, accessible navigation, actual timed notifications, Notepad and folder launch, full disconnected exit checklist |
| M2 partial | English CPU neural output, English/Bengali lightweight fallback, two custom female mixes, configurable tone and voice, whisper variant, nickname, pronunciation, corrections, local C# help, interrupt tests, real Qwen3 follow-ups, greeting and mic status responses, Whisper transcriptions of synthetic English and CPU comparisons | One-shot microphone capture is implemented but live hardware validation is pending. No background wake word or model-directed tool execution. Banglish is heuristic. No neural Bengali. Owner listening and pronunciation acceptance pending |
| M3 partial | One-shot Calculator button grant, fixture UI Automation label read, rejection outside scope, scoped local text search with citations and revocation | Windows reported a different foreground window during the positive pointer test. The guard refused it. Live Calculator pointer success remains unverified. No OCR, screen capture, cross-app typing or clicking |
| M4 partial | Local read-only JSON relationship report, pagination and stable-ID validation. Correct 200 mutual, 300 following-only, 100 followers-only. Empty, denied, duplicate, wrong owner, stale, inconsistent and incomplete cases tested | No Chrome extension, native host, browsing or live account verification. Import authenticity depends on the owner. No account writes |
| M5 partial | Local daily summary, focus, quiet hours, saved routine selections, pronunciation and command corrections | No active wake detector, Teach Me recording, continuous conversation, project history, general proactive suggestions or duplicate finder |
| M6 partial | Per-user portable folder, first-run guidance, verified setup and offline cache, local export and clear controls, early latency measurements and recovery instructions | Signing, clean install/uninstall, disconnected test, owner workload scenarios and final glass-build idle benchmark pending |

## Verified checks

Windows 10.0.26300 x64, SDK 10.0.404, desktop runtime 10.0.15, system SQLite 3.53.4. Release built with zero warnings and errors. Source inputs preserved. No real account, personal document, physical microphone, service changes or firewall changes were used in testing.

```powershell
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
dotnet restore Darling.slnx --locked-mode --configfile NuGet.Config
dotnet build Darling.slnx -c Release --no-restore
dotnet run --project Darling.Tests -c Release --no-build
dotnet publish Darling.Desktop -c Release --no-restore --no-self-contained -o artifacts/Darling
.\voice\Prepare.ps1
dotnet restore Darling.Voice --locked-mode --configfile NuGet.Config
.\voice\Package.ps1 -Destination (Join-Path $PWD 'artifacts/Darling/Voice')
.\local\Install.ps1 -Chat
dotnet run --project Darling.WindowsTests -c Release --no-build -- --models
dotnet run --project Darling.WindowsTests -c Release --no-build -- --models --greetings --recognition-only
dotnet run --project Darling.WindowsTests -c Release --no-build -- --ui --render --uia --calculator --worker --speech
$app = Start-Process -FilePath .\artifacts\Darling\Darling.Desktop.exe -ArgumentList '--smoke','--play' -WindowStyle Hidden -Wait -PassThru
$app.ExitCode
```

These setup commands use verified local caches. See [the local model guide](docs/LOCAL-AI.md) for downloads, comparison commands and the published chat smoke test. On a new checkout see [README](README.md) for the separate 116 MB download. The ordinary desktop solution builds without it.

- Portable suite passed 14/14 groups. Windows suite exited 0 with an explicit pending foreground-pointer check. Synthetic UI Automation succeeded by window handle. The wrong target, unfocused and revoked cases did not dispatch. Those rejections occurred on a desktop where foreground access was already unavailable.
- The published app smoke test exited 0 after exercising the Bengali Voice test button at 18% app volume. Synthesis produced non-silent PCM and private pipe cancellation worked. Physical audibility, quality, accent and perceived tone remain owner checks. [Speech observations](docs/VOICE.md) include cold and warm timings.
- Glass alpha measured 178/255 at 70%, 122/255 at 48% and 255/255 at 100%. Tests verified independent controls and SQLite persistence. [Preview](artifacts/Glass-preview.png) composites the WPF render over a synthetic backdrop. This is adjustable clear tinted glass without live blur or desktop capture.
- The first UI denial test reused a partially moved fixture. It now uses an independent directory. A launch assertion still expected an English word after the Banglish response was added. It now checks the exact Banglish response and actual Calculator window. Both reruns passed.
- A five-minute earlier WPF fixture run recorded 300.68 s, 0.051% mean CPU, 63 MiB sampled peak private, 138 MiB sampled peak working set, minimum 6,352 MiB available, p95 18.08 ms across 30 clock calls, and Stop state after dispatcher drain in 32.21 ms. This predates glass and the neural pack. It is not a full process-tree benchmark or physical display measurement.
- The upstream Windows API reserves F12. The emergency key is Ctrl+Alt+Shift+F11 and can be changed in Memory. Startup, screen capture, background listening and browser access remain off. Talk uses one opt-in request. Auto-read is opt-in. App and voice preferences are stored separately.

## M2 local conversation checkpoint

- Published WPF chat smoke passed with Qwen3 4B. The real model answered a geography question. The two-turn harness verified arithmetic, follow-up context and cancellation with both 4B and 1.7B. Chat outputs have no authority to execute commands. Greetings and microphone checks use direct templates.
- The first native worker test produced empty responses. Whisper needed explicit text output to stdout and llama-completion needed its output stream enabled. Retests passed. Multilingual Whisper Base and Small transcribed a synthetic English clock question. Base also transcribed “Hey Darling” and “Can you hear me?” using automatic language detection.
- Live device access, physical cancellation, accented and bilingual speech quality, realistic sustained inference memory and fully disconnected operation remain open. The transcript must be submitted explicitly. No wake detection, always-on mic or autonomous tool planning is enabled.
- README artwork, seven real app renders and the roadmap reflect the current build. The repository has no project license.

## Next action

Run the [Windows exit checklist](docs/TESTING.md) on an isolated, interactive Windows desktop with networking disconnected and the optional pack removed. Recheck physical shortcuts, real notification delivery and Calculator foreground identity without weakening access checks. Then check the one-shot microphone on an owner-approved input device and run the bilingual speech checklist. Keep other incomplete items labeled until their own checks pass.
