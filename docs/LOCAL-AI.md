# Local conversation and microphone input

The desktop build works without model files. Use the [Getting Started guide](../README.md#09--getting-started) to build and publish it, then close the app before installing packs from the repository root. Use local storage outside synced folders to keep model copies private. Model downloads are separate from normal use.

## Pick the packs

PowerShell 7, Windows x64, curl.exe for new downloads and a CPU compatible with the packaged runtimes are required. The commands below install into `artifacts/Darling`. Pick **one** combination.

| What to install | PowerShell |
| --- | --- |
| Whisper Base and Qwen3 4B | `.\local\Install.ps1 -Download -Chat` |
| Whisper Base only | `.\local\Install.ps1 -Download` |
| Whisper Small and Qwen3 1.7B | `.\local\Install.ps1 -Download -Light -Speech Small` |
| Qwen3 4B only | `.\local\Install.ps1 -Download -Chat -Speech None` |

To load an existing verified cache, copy the selected archives and weights under `artifacts/model-cache` and omit `-Download`. The [manifest](../local/manifest.json) pins URLs, byte lengths and SHA-256 digests. Transfers can resume. Discard only the named corrupt cache file after a failed check. Allow twice the selected download size plus 256 MiB for setup. The [installer](../local/Install.ps1) extracts selected executables and libraries, then writes a checksum inventory. Keep the Chat and Hearing subdirectories separate because they ship different native libraries. For a development build, add `-Destination Darling.Desktop/bin/Release/net10.0-windows`.

**Switch models locally** · With the app closed and both model files cached, run `.\local\Install.ps1 -Light -Speech None` for 1.7B or `.\local\Install.ps1 -Chat -Speech None` for 4B. This replaces only the installed chat pack. Whisper and the voice output pack stay in place.

Launch `artifacts\Darling\Darling.Desktop.exe` after setup. Today shows which packs it finds. With the app closed, move the Chat or Hearing folder out of the executable directory to disable it. Setup never turns on a microphone or registers a startup task.

## What to try

- Type **Hey Darling** or **Can you hear me?** for an immediate greeting or mic status. These answers use templates even when Qwen is present. There is no background wake listener.
- Ask a new question such as **Why does a rainbow form?** Then try **Explain it to a five-year-old.** Qwen can refer to up to two recent model exchanges, subject to a short prompt budget. Review important answers. The model can make factual mistakes and cannot operate the desktop.
- Select **Talk · 12s** to use the Windows default input for one utterance. Wait for **Listening** and ask **What time is it?** Pause, or choose **Done**. Check every word in the draft. Edit and press **Run** or Enter. **Cancel** discards the draft. Saying “yes” never approves file moves.
- In **Memory** select English or বাংলা to fix the recognition language. Auto and Banglish use Whisper language detection. Very short phrases, noise, speech in multiple languages and unusual accents can cause wrong words or scripts. Switch languages or edit the draft before submitting.
- **Chat → Read chat replies aloud this session** is separate from **Voice → Speak successful replies**. Choose an installed voice. Silent mode, Focus, missing voice files, long replies and low memory can prevent playback. [Voice settings](VOICE.md) explains the available engines.
- **Clear chat** clears the visible conversation and model context. **Stop**, locking Windows and switching private mode also clear the session. Private mode disables Talk and chat history. Focus pauses chat and listening. On a slow PC use Cancel to interrupt a request. Stop also blocks new commands until Rearm.

## What was measured

Windows x64, Release build, three CPU threads per worker. A test harness generated “What time is it?” in memory using Windows speech. Auto language detection returned the expected clock question for both models. Chat used the same two synthetic questions in each run, first about arithmetic and then about a favorite flower mentioned in the first question.

| Worker | First text callback | Completion |
| --- | --- | --- |
| Whisper Base Q5_1 | Final draft only | 4.83 s |
| Whisper Small Q5_1 | Final draft only | 16.23 s |
| Qwen3 4B Q4_K_M | 11.78 s, 11.11 s | 14.87 s, 12.53 s |
| Qwen3 1.7B Q4_K_M | 5.17 s, 4.27 s | 5.91 s, 4.71 s |

These are individual runs including verification and process startup, without speaker latency or physical microphone capture. The first update is a callback measurement, independent of display refresh. Both language models returned the requested digit and remembered the flower in this test. These samples cannot establish general quality or accuracy in Bangla. The default 4B pack prioritizes capacity. Try the 1.7B option for shorter waits. The worker checks for at least 5,700 MiB of available memory before a 4B request, 4,500 MiB for 1.7B, and 4,100 MiB for recognition. These checks are conservative and do not guarantee a peak memory budget.

## Test it without a microphone

Run these after the Release build and model setup. The speech fixture uses an installed Windows David or Zira desktop voice to generate synthetic audio in memory. The tests do not activate the input device.

```powershell
dotnet run --project Darling.WindowsTests -c Release --no-build -- --models
$app = Start-Process -FilePath .\artifacts\Darling\Darling.Desktop.exe -ArgumentList '--smoke','--chat' -WindowStyle Hidden -PassThru -Wait
$app.ExitCode
```

Optional comparison setup uses a separate output directory and the verified cache.

```powershell
.\local\Install.ps1 -Light -Speech Small -Destination artifacts/Compare
dotnet run --project Darling.WindowsTests -c Release --no-build -- --models --compare
```

For device testing, follow the [manual checklist](TESTING.md). No physical microphone test is implied by a synthetic transcription result.
