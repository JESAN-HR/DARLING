# DARLING status · 2 January 2027

**Runnable Windows checkpoint.** Start [Darling.Desktop.exe](artifacts/Darling/Darling.Desktop.exe) from the published folder. The app is unsigned and framework-dependent. This machine has the four standard packs plus Quick, Deep and [pointer OCR](docs/VISION.md) installed. Voice generates speech, Hearing uses multilingual Whisper Base, Wake detects “Hey Darling” and Chat runs Qwen3 1.7B Q4_K_M. See [setup and measurements](docs/LOCAL-AI.md). Runtime needs .NET 10 Desktop x64, ordinary user permissions and no account. No automatic downloads. Keep the folder together.

## Visual questions and spoken replies · M2 and M3 partial

- Installed [SmolVLM 500M Q8_0](docs/VISION.md) in the published build. The folder measured 4,944,757,172 bytes including existing packs, excluding setup caches. Visual questions are off until selected and confirmed for an app. No continuous image feed or model-directed actions. Whisper still handles speech input.
- Real foreground WPF fixture passed after earlier focus cancellations and a click-through overlay issue. Whisper routed the synthetic question about a circle. SmolVLM correctly answered red and blue after the pixels changed, in 5,873 and 5,645 ms respectively, excluding transcription and speech. The first answer produced non-silent synthesized audio in memory. The editor, revoked grant, overlapping window and missing permission checks passed. The overlap check used a same-process test focus value. A separate raw RGB test of the resized repository chat preview correctly described the chat window and upper-left heart in 5.94 s with about 649 MB peak worker working set. These are small samples.
- Three synthetic questions per installed Qwen pack took 1.95–2.28 s for Quick, 5.56–6.59 s for Standard and 9.26–21.54 s for Deep, excluding speech. Quick got the subtraction wrong. Standard and Deep answered it correctly. Longer prompts and prompts with digits now use Standard for voice. The echo filter removes exact leading repeats or asks for clarification. The owner's original utterance was unavailable for replay.
- Release build passed with zero warnings and errors. All 21 portable groups, default Windows checks, synthetic hands-free, pointer OCR and visual fixtures passed. A hands-free geography turn still took 11.00 s to first audio. Owner microphone accuracy, perceived speech quality, real third-party apps, the new color pointer crop, and voice through the dashboard sharing flow need further testing. Next, check one ordinary app using the [owner procedure](docs/VISION.md) and measure end-to-end latency.

```powershell
dotnet build Darling.slnx -c Release --no-restore
dotnet publish Darling.Desktop -c Release --no-build --no-self-contained -o artifacts/Darling
.\local\Install.ps1 -Vision -Speech None
dotnet run --project Darling.Tests -c Release --no-build
dotnet run --project Darling.WindowsTests -c Release --no-build
$tests = '.\Darling.WindowsTests\bin\Release\net10.0-windows\Darling.WindowsTests.exe'
& $tests --models --brain
& $tests --ui --vision
& $tests --ui --ocr
& $tests --ui --handsfree
.\artifacts\Darling\Darling.Desktop.exe
```

The commands above reuse the existing restored packages, voice packs and verified cache. See [setup](README.md#09--getting-started) for a new machine. The published executable also passed `--smoke --chat` with a disposable profile (exit 0).

## Voice launch repair

- Release built without warnings or errors. All 21 portable test groups passed. The published chat smoke test passed. The full synthetic hands-free run also verified Qwen3, sleep, wake, Mute and a one-shot Talk reply. The generated geography answer took 13.63 seconds to first audio on this run. Chat latency remains variable.
- A regression run exposed Quick chat using the 4B model's memory check and a skipped chat reply ending the active voice session. Quick now uses the 1.7B model's 4,500 MiB guard. With the inference test capped at 4,300 MiB, the chat request was skipped and DARLING returned to wake detection. A second synthetic wake and follow-up launched Calculator in the same session. The test verified a Calculator window and permission release. Physical room audio was excluded.
- The previous redacted event history showed two skipped registered-app requests and several local chat replies. It contains no transcripts, so the exact words behind those outcomes are unknown. One live microphone check timed out. Another detected the wake word and following speech but failed to match the combined Chrome command. A later attempt received no clear speech. The complete owner-microphone path remains unverified.
- Voice handling now accepts more wake punctuation, a clipped greeting after keyword detection, repeated app names and identical repeated launch requests. Ambiguous launch attempts prompt for an app name. App permission remains separate from keyword detection. The panel shows whether app launches are enabled.
- On this PC, [synthetic voice integration tests](docs/TESTING.md#combined-voice-and-browser-regression-checks) passed through wake detection, Whisper Base in Auto, app permission, Windows search and activation. Both Google Chrome and Brave came to the foreground. The Brave test included the repeated app name. When the registered target executable is available, DARLING checks it against the foreground process without reading titles or browser content. A handoff alone cannot confirm the window is visible.

## Rose glass, local models and screen reading · 31 December 2026

The final Release build had zero warnings and errors. All 20 portable test groups and both published chat smoke tests passed. With Wake and Hearing installed, `--ui --ocr` also verified the synthetic “Hey Darling, read near my pointer” request through the detector, Whisper Base in Auto and the command router. The pixel test ran separately with a known point inside the temporary window.

- The warm glass dashboard, orbital heart icon and compact floating controls replace the blue snowflake UI. WPF rendering checked the 48%, 70% and 100% glass surfaces. Fixture tests covered compact input, dashboard restore, floating Stop, microphone states and Mute. The README artwork is unchanged.
- The published folder measures about **4.37 GB** in decimal units, below the 5 GB target. The source tree and separate setup caches are excluded. The optional **Chat → Qwen3 4B** switch applies to typed model questions and requested OCR explanations in the current session. Qwen3 1.7B is standard, and Quick voice can use 0.6B. The published 4B smoke test returned Paris for a geography question. This is not a general accuracy comparison.
- **Desktop → Allow text recognition near my pointer on request** adds a separate grant to **Pick another app**. Each request reads up to 640 × 160 pixels. A foreground WPF fixture verified English, changed dark-mode text and Bengali, plus denial without permission, on a sensitive label, in an editor and after revocation. First English reads ranged from 284 to 924 ms in individual runs. The disposable test supplies a known point. It does not operate the owner's mouse. The local prompt first returned a warning instead of an explanation. After revision, Qwen3 correctly explained the recognized “Save as PDF” label. The full voice-to-pointer path, explanation button on an external app, nonstandard rendering and general accuracy remain unverified. No video or object recognition.
- The [Chrome adapter](docs/CHROME.md) and per-user host were installed here with permission. Compact Chrome document IDs now convert to the host format. On example.com the extension showed sharing and DARLING showed the paused origin after losing focus. Live foreground label readback, link approval and draft insertion still need end-to-end testing. The local browser fixture and registration check passed.
- With **Today → Voice + apps + Chrome**, a synthesized “Hey Darling, open Chrome and go to example dot com” opened the approved homepage without a second click. The repeated Brave phrase from the screenshot reached the Windows match for Brave. This lookup did not launch Brave. Other websites and shared page actions have their own review boundaries.
- A 35-second physical microphone check received 698 audio blocks but timed out before a complete wake request. Real-room wake and recognition remain unverified. With synthetic English audio and the default voice, a one-shot “Can you hear me?” reached verified cue playback in 561 ms. In that run the hands-free check took 780 ms and the generated geography reply took 8.34 s to first audio. Another run took 13.60 s. Times exclude physical capture, silence detection and speaker output. Hands-free can reuse a neural speech worker for up to 45 seconds.

## Earlier Windows and voice checks

- **Today → Voice + apps** grants both for up to 30 minutes. A two-second RAM buffer preserves speech overlapping the wake keyword. Combined synthetic calls for Chrome, Calculator and Paint transcribed with Whisper Base. Single-utterance Paint and a Calculator follow-up exercised Windows launch from the hidden WPF panel. A visible Paint window and Calculator verification event were observed. The Chrome name resolved without opening a personal profile. The one-button launch grant passed a UI test. The detector was ready in 2.13 seconds with the pre-rendered default prompts in that run.
- Windows returned 98 eligible names in one test. The app searches again for each request. A session nickname and the refreshed picker support difficult names. Windows registration and unambiguous matching are required.
- Quick chat keeps the user's voice. The default English Voice package includes three pre-rendered neural phrases. In a synthetic English run after packaging, Paint reached first audio in 1.47 s, the mic check in 0.89 s, Calculator in 1.14 s and the Qwen3 geography answer in 8.21 s. These are per-turn observations after capture. They exclude room audio, endpoint detection, setup and physical speaker playback. A prior neural answer took 12.56 s.
- General window sharing uses Windows accessibility labels. A disposable WPF window passed read, named invoke, stale-target denial and verified empty editor insertion. Some runs used synthetic focus and a later run obtained foreground focus. Other processes, complex interfaces, real microphone recognition, accents and subjective voice quality remain unverified.
- The [optional Chrome adapter](docs/CHROME.md) passed standalone host framing, pipe identity, replay, tab and origin checks. A temporary headless Chrome profile tested the injected page function against local HTML. Host registration and extension installation remain opt-in. The subsequent installation and public page connection are recorded above.

## Implementation and evidence

| Milestone | Implemented and exercised | Pending or blocked |
|---|---|---|
| M0 | Locked restore, Release build, per-user paths, validation, platform diagnostics, DPAPI, SQLite migration, backup, restart and temporary fixtures | Clean Windows profile and physical offline validation |
| M1 | Rose glass dashboard, compact mode, floating controls, tray, Stop, keyboard registration and conflict checks, 30 aliases, real Calculator window verification, saved preferences, reminders, study configuration, bounded queue, denial, stale approval, partial move and safe undo | Physical key chords, lock/unlock, tray interaction, mixed-DPI movement, accessible navigation, actual timed notifications, Notepad and folder launch, full disconnected exit checklist |
| M2 partial | English CPU neural output, English/Bengali lightweight fallback, two custom female mixes, configurable tone and voice, whisper variant, nickname, pronunciation, corrections, local C# help, interrupt tests, real Qwen3 follow-ups, greeting and mic status responses, Whisper transcriptions of synthetic English and CPU comparisons | The device produced audio blocks. Complete spoken commands still need a real microphone test. The optional wake detector has synthetic coverage. No model-directed tool execution. Banglish is heuristic. No neural Bengali. Owner listening and pronunciation acceptance pending |
| M3 partial | One-shot Calculator button grant, settings highlights, fixture UI Automation label and button lookups, transparent outline, rejection outside scope, scoped local text search with citations and revocation | Foreground availability varied across runs. The fixture passed with focus. Live Calculator button lookup and pointer success remain unverified. Pointer OCR is tested in a fixture only. Cross-process typing and clicks await owner verification |
| M4 partial | Local read-only JSON relationship report, pagination and stable-ID validation. Correct 200 mutual, 300 following-only, 100 followers-only. Empty, denied, duplicate, wrong owner, stale, inconsistent and incomplete cases tested | Optional Chrome adapter has separate page and native messaging fixture tests. Installed locally. Reviewed page operations and account verification remain pending. Import authenticity depends on the owner. No account writes |
| M5 partial | Local daily summary, focus, quiet hours, saved routine selections, pronunciation and command corrections, opt-in keyword monitoring and automatic follow-up turns | No completed real-room wake evaluation, Teach Me recording, project history, general proactive suggestions or duplicate finder |
| M6 partial | Per-user portable folder, first-run guidance, verified setup and offline cache, local export and clear controls, early latency measurements and recovery instructions | Signing, clean install/uninstall, disconnected test, owner workload scenarios and final glass-build idle benchmark pending |

## Verified checks

Windows 10.0.26300 x64, SDK 10.0.404, desktop runtime 10.0.15, system SQLite 3.53.4. Release built with zero warnings and errors. Source inputs preserved. Most checks use disposable fixtures. The microphone check and approved Chrome profile integration are described above. No service or firewall changes.

```powershell
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
dotnet restore Darling.slnx --locked-mode --configfile NuGet.Config
dotnet build Darling.slnx -c Release --no-restore
dotnet run --project Darling.Tests -c Release --no-build
dotnet publish Darling.Desktop -c Release --no-restore --no-self-contained -o artifacts/Darling
.\voice\Prepare.ps1
dotnet restore Darling.Voice --locked-mode --configfile NuGet.Config
.\voice\Package.ps1 -Destination (Join-Path $PWD 'artifacts/Darling/Voice')
.\local\Install.ps1 -Light -Wake
dotnet run --project Darling.WindowsTests -c Release --no-build -- --wake
dotnet run --project Darling.WindowsTests -c Release --no-build -- --ui --handsfree --render
# Also exercise the real Calculator launch with synthetic input
dotnet run --project Darling.WindowsTests -c Release --no-build -- --ui --handsfree --calculator
dotnet run --project Darling.WindowsTests -c Release --no-build -- --models
dotnet run --project Darling.WindowsTests -c Release --no-build -- --models --greetings --recognition-only
dotnet run --project Darling.WindowsTests -c Release --no-build -- --ui --render --uia --calculator --worker --speech
$app = Start-Process -FilePath .\artifacts\Darling\Darling.Desktop.exe -ArgumentList '--smoke','--play' -WindowStyle Hidden -Wait -PassThru
$app.ExitCode
```

These setup commands use verified local caches. See [the local model guide](docs/LOCAL-AI.md) for downloads, comparison commands and the published chat smoke test. On a new checkout see [README](README.md) for the separate 116 MB download. The ordinary desktop solution builds without it.

- Portable suite passed 20/20 groups. See the [combined regression commands](docs/TESTING.md#combined-voice-and-browser-regression-checks). The Windows suite passed control lookup, nonactivating outline, pointer read, wrong target, focus loss and revocation tests in a disposable fixture. Earlier runs without foreground access correctly refused the pointer read.
- The published app smoke test exited 0 after exercising the Bengali Voice test button at 18% app volume. Synthesis produced non-silent PCM and private pipe cancellation worked. Physical audibility, quality, accent and perceived tone remain owner checks. [Speech observations](docs/VOICE.md) include cold and warm timings.
- Glass alpha measured 178/255 at 70%, 122/255 at 48% and 255/255 at 100%. Tests verified independent controls and SQLite persistence. [Preview](artifacts/Glass-preview.png) composites the WPF render over a synthetic backdrop. This is adjustable clear tinted glass without live blur or desktop capture.
- The first UI denial test reused a partially moved fixture. It now uses an independent directory. A launch assertion still expected an English word after the Banglish response was added. It now checks the exact Banglish response and actual Calculator window. Both reruns passed.
- A five-minute earlier WPF fixture run recorded 300.68 s, 0.051% mean CPU, 63 MiB sampled peak private, 138 MiB sampled peak working set, minimum 6,352 MiB available, p95 18.08 ms across 30 clock calls, and Stop state after dispatcher drain in 32.21 ms. This predates glass and the neural pack. It is not a full process-tree benchmark or physical display measurement.
- The upstream Windows API reserves F12. The emergency key is Ctrl+Alt+Shift+F11 and can be changed in Memory. Startup, screen capture and browser access remain off. Background microphone access expires and starts off. Talk uses one opt-in request. Auto-read is opt-in. App and voice preferences are stored separately.

## M2 local conversation checkpoint

- Published WPF chat smoke passed with Qwen3 4B. The real model answered a geography question. The two-turn harness verified arithmetic, follow-up context and cancellation with both 4B and 1.7B. Chat outputs have no authority to execute commands. Greetings and microphone checks use direct templates.
- The first native worker test produced empty responses. Whisper needed explicit text output to stdout and llama-completion needed its output stream enabled. Retests passed. Multilingual Whisper Base and Small transcribed a synthetic English clock question. Base also transcribed “Hey Darling” and “Can you hear me?” using automatic language detection.
- Live device access, physical cancellation, accented and bilingual speech quality, realistic sustained inference memory and fully disconnected operation remain open. Talk sends conversational turns automatically. Hands-free conversations use a separate opt-in. No autonomous tool planning is enabled.
- README artwork, Windows app renders and the roadmap reflect the current build. The repository has no project license.

## Hands-free and guidance checkpoint

- Default setup on this machine uses 1.7B for speed. Quick chat uses Qwen3 0.6B and keeps the selected voice. The 4B pack remains cached. Published chat smoke passed with 1.7B. The arithmetic and follow-up tests returned first text after 4.03 and 3.92 seconds. Whisper Base recognized a synthetic English clock question in 2.66 seconds. These are individual CPU runs.
- Two synthetic English wake phrases triggered detection. Seven distractors and silence did not. Processing another 60 seconds of synthetic silence took 2.12 seconds in fast-forward and 2.06 CPU seconds. The test process used 60 MiB more private memory including fixtures and runtime initialization. This is not a wall-clock idle benchmark.
- With the panel hidden and synthetic input and output endpoints, the real detector, Whisper, Qwen3 and voice worker completed a mic check, geography answer, sleep, second wake and stop. Mute also released standby. A first model trial gave an incorrect Bengali answer to an English question. Language-specific prompting improved the repeated English fixture. General accuracy remains unverified.
- An opt-in synthetic “Open Calculator” reached the Windows launcher. An initial test checking window visibility after the following turn failed. A rerun verified one successful app.open event at launch and release of the voice app grant. Real Notepad launch and natural voice commands need owner validation. Guidance can navigate and highlight settings. A Calculator lookup requires an explicit Find once click. Newer window tests cover named actions and empty fields. Pixel streaming remains unavailable. See [the capability comparison](docs/DESKTOP-GUIDE.md).

- Whisper repeated an entire synthetic “Show me voice settings” request. The guide now recognizes identical repeated sentences for navigation only. The rerun reached the Voice page. Spoken chat is limited to the opening sentence or 160 characters. In this run the first audio packets arrived 9 ms after keyword recognition, 3.07 s after the mic-check fixture and 14.97 s after the geography fixture. Hardware capture and playback are excluded.

## Earlier app search and live window checks

- The Windows app adapter searches the registered Applications folder. A synthesized “Open Chrome browser” resolved Google Chrome. The test invoked Calculator through the same adapter and verified a visible window. Chrome was not opened. Unique matches can be launched by voice after opt-in. Not every installed app or shortcut is discoverable.
- The Desktop page previews HTTPS origins, requires approval and expires the exact grant after ten minutes. Preview and decline passed. Browser navigation, redirects and page success are unverified. There is no autonomous browsing.
- A five-minute window grant provides live Calculator display or Notepad editor reads, optional Calculator keys, pointer guidance and reviewed insertion into an empty editor. Disposable UI Automation controls passed read, point, click, insertion, revocation and overwrite checks. Windows denied foreground activation during the run. The fixture simulated foreground identity inside the test process. Real Calculator and Notepad control versions, input conflicts and cross-process focus still need validation.
- An earlier lightweight-voice run with Auto took 5.90 s to first audio on a synthetic geography question. English took 3.27 s and the English mic check took 666 ms. The earlier neural path took 12–15 s. Capture and hardware playback were excluded. The 0.6B model trades accuracy for speed. Whisper Tiny failed a settings request and was excluded from the installer. The standard Base recognizer remains active.
- The first hands-free test ended with an open fixture database during shutdown. Later sessions closed normally. An earlier tiny-model transcript misdirected guidance into chat. The Base rerun passed.

```powershell
.\local\Install.ps1 -FastVoice -Speech None
dotnet run --project Darling.WindowsTests -c Release --no-build -- --appsearch --calculator
dotnet run --project Darling.WindowsTests -c Release --no-build -- --ui --control
dotnet run --project Darling.WindowsTests -c Release --no-build -- --ui --handsfree --render --english
$app = Start-Process -FilePath .\artifacts\Darling\Darling.Desktop.exe -ArgumentList '--smoke','--chat' -WindowStyle Hidden -Wait -PassThru
$app.ExitCode
```

- The WPF Talk button consumed a synthetic voice sample, cleared the buffer, and delivered a spoken answer without Run. The latest Auto trial returned a mic check in 2.88 seconds and a geography answer in 5.45 seconds. The new search initially intercepted a saved “kalk kholo” correction. Corrections now take priority, and the WPF regression test passed. Final release build and published chat smoke passed.
- The voice and UI regression runs used `dotnet run --project Darling.WindowsTests -c Release --no-build -- --ui --handsfree` and `dotnet run --project Darling.WindowsTests -c Release --no-build -- --ui --render --uia --appsearch`. The pointer read requiring real foreground access was refused on the final run and remains pending.

## Next action

Run the [Windows exit checklist](docs/TESTING.md) on an isolated, interactive Windows desktop with networking disconnected and the optional pack removed. Recheck physical shortcuts, real notification delivery and Calculator foreground identity without weakening access checks. Then check the one-shot and hands-free microphone modes on an owner-approved input device and run the bilingual speech checklist. Keep other incomplete items labeled until their own checks pass.
