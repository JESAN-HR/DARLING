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

For the optional [Vision pack](VISION.md), use `dotnet run --project Darling.WindowsTests -c Release --no-build -- --ui --vision` with Hearing and Voice installed. Click the temporary circle window and leave it in front until it closes. Synthetic speech passes through Whisper and routing. The test uses the resulting question on a red and a blue circle, synthesizes the first reply to memory, and checks editor rejection, revocation and occlusion. The overlap subtest isolates z-order with a same-process focus substitute. Adding `--fixture-focus` simulates foreground for the entire test and cannot establish real focus handling. The test skips the live microphone, wake detector, dashboard permission UI and physical playback.

Use `dotnet run --project Darling.WindowsTests -c Release --no-build -- --models --brain` to compare installed Qwen models on arithmetic, a follow-up and an antonym. Check the text manually. Verified here means inference returned successfully. It does not score correctness.

1. Confirm .NET Desktop Runtime 10 x64 is present. Disconnect networking, launch the published folder, inspect Today and Performance. Use the physical shortcut, drag both surfaces across mixed-DPI monitors, change glass opacity, minimize, reopen from tray, navigate by keyboard and screen reader. Check contrast over light and dark apps.
2. “Calculator kholo” should open Calculator. “How do I open Calculator?” and “Chrome kholo na” must leave it alone. Check registered shortcut conflicts, lock and unlock. “থামো” and the global Stop key must prevent new writes until Rearm.
3. Save “Short kore bolo”, exit via tray, reopen and inspect Memory. Set “Remind me in 1 minute: synthetic test”. Restart before delivery, wait for one alert, restart again, dismiss it. Repeat with quiet hours and Focus.
4. Grant Sample 1, preview four moves and three skips. Decline and verify no sample moved. Edit a sample after a fresh preview. Confirm stale approval fails. Refresh, approve and cancel after one move. Reopen and regrant the same demo. Check Undo only offers unchanged moves. Confirm no overwrites and no automatic restart of pending work.
5. Use a disposable study folder and approved apps. Test revoke and expiry. Search a folder containing only synthetic text. Confirm pasted instructions cannot trigger tools. For a button read open one Calculator, grant the read, leave DARLING focused, point at a visible Calculator button and press Enter. Switching foreground must refuse the read.
6. Test each voice and mode per VOICE.md. Remove the optional pack with the app closed, restart and repeat M1. Run the live microphone checks below separately. Owner evaluation should score 10 English, 10 Bengali and 10 mixed utterances for intent, exact arguments, clarification and false actions. Use separate typed Banglish controls. Keep recording off.
7. Verify private sessions, reset, export, clearing and backup restore on synthetic data. Follow SECURITY.md for uninstall. A connected development machine cannot establish a disconnected clean-profile pass.

## Local chat and speech input

See [local model tests](LOCAL-AI.md) for pack setup and the published application smoke test. Run `dotnet run --project Darling.WindowsTests -c Release --no-build -- --models --greetings --recognition-only` with the Base pack and an installed Windows English desktop voice. This uses in-memory synthesized speech. It does not establish microphone, accent, Bangla or mixed-language quality.

With the owner's consent on an interactive Windows desktop, check these separately.

1. Check that launch, typing and the configured greeting do not open the microphone. Deny Windows microphone access and confirm Talk returns to a usable text field.
2. Click Talk. Confirm the default device activates only for this request. Say “Can you hear me?” and pause. The microphone should close and a reply should arrive without Run. Repeat with “এখন কয়টা বাজে?”. Without app permissions “Calculator kholo” should remain a draft.
3. Try silence, continuous speech beyond 12 seconds, Done, Cancel, Mute, Stop, hiding, switching foreground, Focus and session lock. No cancelled result should reappear. Rearm after Stop. Check that Private mode blocks Talk.
4. Try an open question, a follow-up and Clear chat. Confirm separate opt-in read-aloud, interruption, and that a reply containing a command never launches a tool. Check memory use and Stop under load. Repeat disconnected and with each pack absent.

## Hands-free and desktop guidance

With the packs installed, run the synthetic tests in [LOCAL-AI.md](LOCAL-AI.md). For physical testing, use an isolated Windows session and obtain the owner's consent. Confirm no mic at startup. Enable hands-free, leave the panel in the tray, check the visible indicator, try normal background speech, then “Hey Darling”, a question, a follow-up, “go to sleep”, another wake and “stop listening”. Test Mute, the tray control, emergency Stop, lock, expiry, missing devices and Focus. Check the microphone is released. Record miss and false-wake counts without retaining audio.

Verify “Open Calculator” becomes a draft with app access unchecked. Try it again with the separate app grant. Check that ending the session clears that grant. Try “Show me voice settings” and “Where is the speed control?” Confirm “Show me the percent button in Calculator” waits for Find once. Place a single Standard Calculator beside DARLING and approve the lookup. Confirm the temporary outline matches the button. Repeat with the target hidden or focus changed and expect refusal.

## Windows app search and live controls

Run `dotnet run --project Darling.WindowsTests -c Release --no-build -- --appsearch --calculator` to transcribe “Open Chrome browser”, resolve the registered Chrome entry without opening a profile, and test real activation with Calculator. It needs Chrome, Paint and Calculator installed. No network, live voice or personal page is used.

Run `dotnet run --project Darling.WindowsTests -c Release --no-build -- --ui --control` to test site denial, focus checks, button invocation, reading, insertion and no overwrite using disposable controls. If Windows refuses foreground activation, the harness reports this and supplies a focus signal for its own window only. This cannot validate real cross-process focus. For a separate hands-free speed sample add `--english` to the hands-free test.

On an owner-approved test system, share one Calculator from Desktop. Confirm it pauses when obscured by a different active app. Test “click seven”, “show me plus”, “what does that do?” and the emergency shortcut. Share an empty disposable Notepad with a single tab. Test decline, stale approval, focus loss, changing the text before approval, and one successful insertion. Check Stop clears the preview. Try a harmless HTTPS site after checking the exact host and confirm expiry. Never use private or signed-in data for testing.

## Combined voice and browser regression checks

The following opt-in integration checks **open real browser windows**. They use synthesized speech, a temporary DARLING profile and the Windows Start catalog. No microphone or browser content is read. Install the local Wake, Hearing, Chat and Voice packs first. The test profile registers Ctrl+Alt+F9 for the panel and Ctrl+Alt+Shift+F10 for Stop. Keep the test window in front and let the requested browser take focus.

```powershell
dotnet run --project Darling.WindowsTests -c Release --no-build -- --ui --voiceopen
dotnet run --project Darling.WindowsTests -c Release --no-build -- --ui --voiceopen --brave
```

The first checks a Chrome request. The second includes the repeated words “Brave browser, Brave browser”. Both expect a matching foreground process. The separate `--appsearch --brave` check only looks up apps.

Run `dotnet run --project Darling.WindowsTests -c Release --no-build -- --ui --handsfree --english --low-memory --calculator` with the packs installed to cap the test model’s memory check at 4,300 MiB. This exercises a refused chat request, another synthetic wake and a real Calculator launch in the same session. The test does not allocate memory to simulate pressure or lower the real system guard.

Run the commands below from the repository root. The Windows speech tests require the installed packs. The combined run opens Paint and Calculator. Use a test account and a quiet desktop. The Chrome fixture uses Node.js and Windows Chrome with a separate temporary profile. No actual user microphone or page is involved.

```powershell
dotnet build Darling.slnx -c Release --no-restore
dotnet run --project Darling.Tests -c Release --no-build
dotnet run --project Darling.WindowsTests -c Release --no-build -- --tab --wake --appsearch --ui --control
dotnet run --project Darling.WindowsTests -c Release --no-build -- --ui --handsfree --english --calculator --combined
node browser/TestPage.cjs
.\browser\Setup.ps1
```

After installing the [OCR pack](VISION.md), use `dotnet run --project Darling.WindowsTests -c Release --no-build -- --ui --ocr` for a focused fixture with English and Bengali text, protected content and a local explanation. The fixture supplies the pointer location. The published executable supports `--smoke --deep` for the optional 4B pack. Both use temporary test data.

For the remaining [Chrome page interaction test](CHROME.md), use a dedicated disposable profile and a non-sensitive public fixture. Confirm the badge and label visibility, decline a link, approve a same-site link, verify navigation terminates sharing, then test a search draft with no submission. Confirm that a changed document, background tab, pending approval after disconnect and stale draft cannot act.
