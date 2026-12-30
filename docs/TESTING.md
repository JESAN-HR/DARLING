# Test procedure

Use the exact restore, build and publish commands in README first. These executable test suites exit nonzero on assertion failure. They use temporary directories and synthetic data. Exit any running DARLING instance before shortcut tests.

```powershell
dotnet run --project Darling.Tests -c Release --no-build
dotnet run --project Darling.WindowsTests -c Release --no-build
dotnet run --project Darling.WindowsTests -c Release --no-build -- --ui --render --uia --calculator --worker --speech
$app = Start-Process -FilePath .\artifacts\Darling\Darling.Desktop.exe -ArgumentList '--smoke','--play' -WindowStyle Hidden -Wait -PassThru
$app.ExitCode
dotnet run --project Darling.WindowsTests -c Release --no-build -- --ui --benchmark
.\artifacts\Darling\Voice\Darling.Voice.exe --benchmark --3
```

- --ui shows an isolated panel, registers temporary shortcuts and posts hotkey messages to its own window. --render writes synthetic WPF renders to artifacts, including a composited test backdrop. It never captures a desktop. --uia opens a dummy form. A denied foreground read is printed as PENDING and requires manual verification.
- --calculator optionally launches Calculator. If already open, only visibility is tested. --worker expects the published voice pack. --speech renders Windows speech to memory. --smoke runs the published app with a disposable profile and exits. --play additionally invokes the Voice test button at 18% app volume.
- --benchmark waits five minutes, measures the test process with the orb and tray, runs 30 clock commands and checks a dispatcher state change. Repeat under normal Chrome and busy workloads. Measure task manager totals including children when speech is active, available RAM, mapped files, queue time and visible Stop response separately.

## Owner and clean-profile checks

1. Confirm .NET Desktop Runtime 10 x64 is present. Disconnect networking, launch the published folder, inspect Today and Performance. Use the physical shortcut, drag both surfaces across mixed-DPI monitors, change glass opacity, minimize, reopen from tray, navigate by keyboard and screen reader. Check contrast over light and dark apps.
2. “Calculator kholo” should open Calculator. “How do I open Calculator?” and “Chrome kholo na” must leave it alone. Check registered shortcut conflicts, lock and unlock. “থামো” and the global Stop key must prevent new writes until Rearm.
3. Save “Short kore bolo”, exit via tray, reopen and inspect Memory. Set “Remind me in 1 minute: synthetic test”. Restart before delivery, wait for one alert, restart again, dismiss it. Repeat with quiet hours and Focus.
4. Grant Sample 1, preview four moves and three skips. Decline and verify no sample moved. Edit a sample after a fresh preview. Confirm stale approval fails. Refresh, approve and cancel after one move. Reopen and regrant the same demo. Check Undo only offers unchanged moves. Confirm no overwrites and no automatic restart of pending work.
5. Use a disposable study folder and approved apps. Test revoke and expiry. Search a folder containing only synthetic text. Confirm pasted instructions cannot trigger tools. For a button read open one Calculator, grant the read, leave DARLING focused, point at a visible Calculator button and press Enter. Switching foreground must refuse the read.
6. Test each voice and mode per VOICE.md. Remove the optional pack with the app closed, restart and repeat M1. Run the live microphone checks below separately. Wake detection is unavailable. Owner evaluation should score 10 English, 10 Bengali and 10 mixed utterances for intent, exact arguments, clarification and false actions. Use separate typed Banglish controls. Keep recording off.
7. Verify private sessions, reset, export, clearing and backup restore on synthetic data. Follow SECURITY.md for uninstall. A connected development machine cannot establish a disconnected clean-profile pass.

## Local chat and speech input

See [local model tests](LOCAL-AI.md) for pack setup and the published application smoke test. Run `dotnet run --project Darling.WindowsTests -c Release --no-build -- --models --greetings --recognition-only` with the Base pack and an installed Windows English desktop voice. This uses in-memory synthesized speech. It does not establish microphone, accent, Bangla or mixed-language quality.

With the owner's consent on an interactive Windows desktop, check these separately.

1. Check that launch, typing and the configured greeting do not open the microphone. Deny Windows microphone access and confirm Talk returns to a usable text field.
2. Click Talk. Confirm the default device activates only for this request. Say “Can you hear me?” and pause. The microphone should close before the draft appears. Correct it and press Run. Repeat with “এখন কয়টা বাজে?” and “Calculator kholo”. The app must wait for submission.
3. Try silence, continuous speech beyond 12 seconds, Done, Cancel, Mute, Stop, hiding, switching foreground, Focus and session lock. No cancelled result should reappear. Rearm after Stop. Check that Private mode blocks Talk.
4. Try an open question, a follow-up and Clear chat. Confirm separate opt-in read-aloud, interruption, and that a reply containing a command never launches a tool. Check memory use and Stop under load. Repeat disconnected and with each pack absent.
