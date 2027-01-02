# Local conversation and microphone input

The desktop build works without model files. Use the [Getting Started guide](../README.md#09--getting-started) to build and publish it, then close the app before installing packs from the repository root. Use local storage outside synced folders to keep model copies private. Model downloads are separate from normal use.

## Pick the packs

PowerShell 7, Windows x64, curl.exe for new downloads and a CPU compatible with the packaged runtimes are required. The commands below install into `artifacts/Darling`. Pick **one** combination.

| What to install | PowerShell |
| --- | --- |
| Hands-free with Fast replies, Qwen3 1.7B, Whisper Base and Wake | `.\local\Install.ps1 -Download -Light -Wake -FastVoice` |
| Hands-free with Qwen3 1.7B, Whisper Base and Wake | `.\local\Install.ps1 -Download -Light -Wake` |
| Wake only, for an existing setup | `.\local\Install.ps1 -Download -Wake -Speech None` |
| Whisper Base and Qwen3 4B | `.\local\Install.ps1 -Download -Chat` |
| Whisper Base only | `.\local\Install.ps1 -Download` |
| Whisper Small and Qwen3 1.7B | `.\local\Install.ps1 -Download -Light -Speech Small` |
| Qwen3 4B only | `.\local\Install.ps1 -Download -Chat -Speech None` |

To load an existing verified cache, copy the selected archives and weights under `artifacts/model-cache` and omit `-Download`. The [manifest](../local/manifest.json) pins URLs, byte lengths and SHA-256 digests. Transfers can resume. Discard only the named corrupt cache file after a failed check. Allow twice the selected download size plus 256 MiB for setup. The [installer](../local/Install.ps1) extracts selected executables and libraries, then writes a checksum inventory. Keep the Chat and Hearing subdirectories separate because they ship different native libraries. For a development build, add `-Destination Darling.Desktop/bin/Release/net10.0-windows`.

**Switch models locally** · With the app closed and both model files cached, run `.\local\Install.ps1 -Light -Speech None` for 1.7B or `.\local\Install.ps1 -Chat -Speech None` for 4B. This replaces only the installed chat pack. Whisper and the voice output pack stay in place.

Launch `artifacts\Darling\Darling.Desktop.exe` after setup. Today shows which packs it finds. With the app closed, move the Chat, Wake or Hearing folder out of the executable directory to disable it. Setup never turns on a microphone or registers a startup task.

## Hands-free in Today

The Wake pack needs Windows `tar.exe` for setup. Save an audible voice in [Voice](VOICE.md). Choose an installed Windows Zira or install the separate Voice pack. Start outside Focus and private mode with no pending draft. To enable app access in one step, choose **Voice + apps**.

1. For listening alone, switch on **Hands-free**. Wait for **Mic on**. The current Voice pack includes fixed English neural prompts for the default voice. Custom settings can take several seconds to prepare.
2. Say **Hey Darling, can you hear me?** in one breath or say **Hey Darling** by itself. After the greeting, wait for **Listening**, then ask **Can you hear me?** or a new question. Ask follow-ups after each reply. No Talk or Run click is required. Long chat answers stay on screen with only the opening sentence or up to 160 characters spoken. The app pauses input while thinking or speaking.
3. Try **Show me voice settings** or **Where is the speed control?** To locate a Calculator button, try **Show me the percent button in Calculator**. Put a single Standard Calculator beside DARLING and choose **Find once**. This one-use lookup is read-only. See [Desktop](DESKTOP-GUIDE.md) for live window control.
4. A pause of about 650 ms submits the turn. Each turn lasts at most 12 seconds. Eight seconds of initial silence or **go to sleep** returns to keyword monitoring. The detector is still active in the tray. Say **stop listening** during a turn, press **Mute**, use the tray menu or press the emergency shortcut to end. The session expires after 30 minutes. Speech is not authentication.

The wake phrase is fixed in English. The greeting setting in Memory applies to text. Real rooms, background audio and accents are unverified. Never rely on a spoken stop during playback. The default emergency shortcut is `Ctrl+Alt+Shift+F11`.

## What to try

- Type **Hey Darling** or **Can you hear me?** for an immediate greeting or mic status. These answers use templates even when Qwen is present.
- Ask a new question such as **Why does a rainbow form?** Then try **Explain it to a five-year-old.** Qwen can refer to up to two recent model exchanges, subject to a short prompt budget. Review important answers. The model can make factual mistakes and cannot operate the desktop.
- Select **Talk · 12s** to use the Windows default input for one utterance. Wait for **Listening** and ask **What time is it?** Pause, or choose **Done**. Questions send automatically. **Cancel** interrupts capture. App launches require the separate voice grant. Saying “yes” never approves file moves.
- In **Memory** select English or বাংলা to fix the recognition language. Auto and Banglish use Whisper language detection. Very short phrases, noise, speech in multiple languages and unusual accents can cause wrong words or scripts. Switch languages or type the request instead.
- **Chat → Read chat replies aloud this session** is separate from **Voice → Speak successful replies**. Choose an installed voice. Silent mode, Focus, missing voice files, long replies and low memory can prevent playback. [Voice settings](VOICE.md) explains the available engines.
- **Clear chat** clears the visible conversation and model context. **Stop**, locking Windows and switching private mode also clear the session. Private mode disables Talk and chat history. Focus pauses chat and listening. On a slow PC use Cancel to interrupt a request. Stop also blocks new commands until Rearm.

## Optional 4B model alongside 1.7B

With 1.7B as the standard Chat pack, use `.\local\Install.ps1 -Download -Chat -Speech None -Destination artifacts/Darling/Deep` to install the larger model alongside it. Omit `-Download` if both inputs are already cached. Launch the app and enable **Chat → Qwen3 4B for typed questions**. This switch lasts for the current session. It also applies to **Explain locally** on a reviewed [OCR result](VISION.md). Voice requests retain their existing model selection. The extra pack adds about 2.54 GB to the portable folder. Leave room for the separate installer cache.

## Fast replies

Quick is limited to at most eight words and 80 characters, with no digits or Bengali script, in English or Auto. Other voice turns use the standard model. Chat labels identify which model answered. When a generated reply begins by repeating the entire question, DARLING strips the repeated sentence before speech and conversation history. If the answer contains only that repetition, DARLING asks for clarification. This filter cannot catch all paraphrases.

Add `-FastVoice` to the install command or use `.\local\Install.ps1 -Download -FastVoice -Speech None` to add only the Quick pack. With the pack installed the switch on Today starts on. Quick chat uses Qwen3 0.6B for short English or Latin-script Auto turns. Turn it off to use the standard chat model. Both modes retain your selected voice and Whisper Base. The smaller model can make more mistakes. Typed chat uses the standard model unless the separate 4B switch is enabled. For faster recognition in English, select English in Memory and save preferences. Auto supports language switching.

With the neural Darling voice and Quick chat, synthetic English Calculator turns reached first audio in 1.14–1.44 seconds. A single combined wake and Paint command took 1.47–3.15 seconds from captured audio to acknowledgment. The geography question took 7.95–12.56 seconds across runs. Timings exclude capture, physical playback and session startup. Acknowledgment is separate from Windows opening or focusing a window.

In an earlier lightweight English synthetic run the cached greeting reached the PCM sink in 9 ms, the mic check in 666 ms, the geography answer in 3.27 seconds and spoken guidance in 1.35 seconds. With Auto, the geography answer took 5.90 seconds in a separate fast run. Measurements exclude capture, pause detection, initial session preparation and speaker hardware. A Whisper Tiny experiment misheard “Show me voice settings” as a phone brand. The active path uses Base.

## Earlier measurements

Windows x64, Release build, three CPU threads per worker. A test harness generated “What time is it?” in memory using Windows speech. Auto language detection returned the expected clock question for both models. Chat used the same two synthetic questions in each run, first about arithmetic and then about a favorite flower mentioned in the first question.

| Worker | First text callback | Completion |
| --- | --- | --- |
| Whisper Base Q5_1 | Final draft only | 4.83 s |
| Whisper Small Q5_1 | Final draft only | 16.23 s |
| Qwen3 4B Q4_K_M | 11.78 s, 11.11 s | 14.87 s, 12.53 s |
| Qwen3 1.7B Q4_K_M | 5.17 s, 4.27 s | 5.91 s, 4.71 s |

These are individual runs including verification and process startup, without speaker latency or physical microphone capture. The first update is a callback measurement, independent of display refresh. Both language models returned the requested digit and remembered the flower in this test. These samples cannot establish general quality or accuracy in Bangla. The 4B pack prioritizes capacity. This machine uses 1.7B for standard chat. The worker checks for at least 5,700 MiB of available memory before a 4B request, 4,500 MiB for 1.7B or Quick, and 4,100 MiB for recognition. These checks are conservative and do not guarantee a peak memory budget.

If the computer is too low on available RAM for a chat reply during hands-free, DARLING returns to wake detection. Wait for **Mic on** and say “Hey Darling” again with a command. App launches still need their own permission. If transcription also reports low memory, close a heavy app or type the command.

With the shorter Whisper context and precomputed greeting, a synthetic hidden-window run delivered the first greeting PCM to an in-memory sink 10 ms after detection. “Can you hear me?” took 2.88 s and a generated geography answer took 12.46 s from completed audio input to the first output packet. These timings exclude the initial session preparation, microphone capture, end-of-turn pause and speaker hardware. The greeting is cached. Open questions still run both chat and synthesis. For lower latency try **Lightweight** and set the input language to **English** if appropriate.

In a later synthetic voice test, Whisper returned “Show me voice settings” twice in one transcript. Identical repeated guidance requests now use the same page lookup. This normalization never applies to app launches.

## Test it without a microphone

Run these after the Release build and model setup. The speech fixture uses an installed Windows David or Zira desktop voice to generate synthetic audio in memory. The tests do not activate the input device.

```powershell
dotnet run --project Darling.WindowsTests -c Release --no-build -- --models --greetings
dotnet run --project Darling.WindowsTests -c Release --no-build -- --wake
# Requires all four packs including Voice. Uses synthetic devices and a temporary profile.
dotnet run --project Darling.WindowsTests -c Release --no-build -- --ui --handsfree
$app = Start-Process -FilePath .\artifacts\Darling\Darling.Desktop.exe -ArgumentList '--smoke','--chat' -WindowStyle Hidden -PassThru -Wait
$app.ExitCode
```

Optional comparison setup uses a separate output directory and the verified cache.

```powershell
.\local\Install.ps1 -Light -Speech Small -Destination artifacts/Compare
dotnet run --project Darling.WindowsTests -c Release --no-build -- --models --compare
```

For device testing, follow the [manual checklist](TESTING.md). No physical microphone test is implied by a synthetic transcription result.
