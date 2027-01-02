<a name="darling"></a>
<p align="center">
  <img src="docs/assets/darling-banner.svg" width="100%" alt="DARLING — The Mind Behind Your Screen. A ribbon heart in rose glass, encircled by trails of light.">
</p>

<h3 align="center">“She hears you. She understands you. She remembers you.”</h3>
<p align="center"><em>Intelligence has never felt this personal.</em></p>

<p align="center">
  <strong>A local AI companion for Windows, in English, বাংলা and Banglish.</strong><br>
  Talk to Qwen3, open apps by name and read the words under your pointer.<br>
  Voice and AI run on your CPU. No account or paid API required.
</p>

<p align="center">
  <img src="docs/assets/windows.svg" alt="Windows x64">
  <img src="docs/assets/dotnet.svg" alt="C# and .NET 10">
  <img src="docs/assets/offline.svg" alt="Offline capable after setup">
  <img src="docs/assets/status.svg" alt="In development">
</p>

<p align="center">
  <a href="#01--meet-darling">Overview</a> ·
  <a href="#02--what-makes-her-special">Features</a> ·
  <a href="#04--interface-preview">Preview</a> ·
  <a href="#05--inside-her-mind">Architecture</a> ·
  <a href="#09--getting-started">Installation</a> ·
  <a href="#08--privacy-is-personal">Privacy</a> ·
  <a href="#10--development-roadmap">Roadmap</a> ·
  <a href="#11--contributing">Contributing</a>
</p>

## 01 — Meet DARLING

**Digital Assistant for Reasoning, Learning, Interaction, Navigation and Guidance**

<p align="center">
  <img src="docs/assets/orb.png" width="296" alt="DARLING’s floating rose-glass bar with a heart, Ready status, keyboard, microphone and Stop button.">
</p>

Keep a small heart at the edge of your screen. Tap it for the dashboard, choose the keyboard to type, or use the mic for one question. With hands-free listening enabled, you can leave the dashboard tucked away.

Try **“Hey Darling, open Brave browser.”** With app access enabled, DARLING searches the Windows app list on each request, including newly registered apps. If a name is hard to pronounce, give it a nickname for the session.

The base app handles typed commands, reminders and routines. Add the [optional packs](#09--getting-started) for local conversation, speech and screen text recognition.

## 02 — What Makes Her Special

### A voice session that fits the task

With the [voice and AI packs](#09--getting-started) ready, choose one option in **Today**. Wait for **Mic on**, say “Hey Darling” and pause after your request. Wait for the reply before following up. DARLING turns off the mic while thinking and speaking.

| Today | Try saying |
| --- | --- |
| **Hands-free** | “Hey Darling, can you hear me?” Then ask a question or follow up on the last answer. |
| **Voice + apps** | “Open Chrome browser, then open Calculator.” Windows needs a unique match for each app. |
| **Voice + apps + Chrome** | “Open Chrome and go to YouTube.” Review the homepage list before starting. Listed sites open without another click. |

Anyone nearby can use the permissions you enable for up to **30 minutes**. Say **“go to sleep”** to return to wake detection or **“stop listening”** during a listening turn to end the session. **Mute** also works during playback.

### Three sizes of local chat

| Qwen3 model | When it runs |
| --- | --- |
| **0.6B · Quick chat** | Short English and Latin-script Auto voice turns when Quick is installed and enabled. Keeps your selected voice. |
| **1.7B · Standard** | Everyday chat and follow-ups in the recommended setup. The model can use two recent exchanges. |
| **4B · Optional** | Select it in **Chat** for typed questions and local explanations. It takes longer to answer. Spoken questions keep using the same chat model as before. |

### What’s under your pointer?

**“Hey Darling, look at my screen, what color is the circle?”** The optional [Vision pack](docs/VISION.md) answers an English question about one image of a shared app. Choose **Desktop → Allow visual questions → Pick another app** and confirm the window. Leave it in front. For a smaller area, try **“Look near my pointer, what is this?”** This is experimental. It can miss details or invent them.

With [pointer OCR](docs/VISION.md) enabled for a shared app, say **“Read near my pointer.”** DARLING reads a small area of English or Bangla text. Review the words in **Desktop**, then choose **Explain locally** to ask Qwen what they mean. The explanation stays out of your chat history.

**Experimental** · [Window sharing](docs/DESKTOP-GUIDE.md) can also read accessible labels, point to a control, scroll, and request approval for a named click or a draft in an empty field. The [Chrome extension](docs/CHROME.md) works with one explicitly shared public page. Support varies by app and page.

<details>
<summary><strong>Voice, personality, routines and local tools</strong></summary>

- **Voice** — Preview the original Darling and Velvet English voices. Adjust pitch, speed, volume and expression. Save pronunciations, use lightweight Bangla speech or choose text only. [Voice guide](docs/VOICE.md)
- **Personality** — Choose Professional, Caring, Playful, Romantic or Silent. Save a nickname and tone independently of speech settings.
- **Language** — Browse [30 example phrases](Darling.Core/Commands.cs) for ten tasks. Auto uses the command language to guide the reply.
- **Guidance** — Ask “Where is the speed control?” to highlight the slider in DARLING. Try a one-use lookup with “Show me the percent button in Calculator.”
- **Routines** — Set up Study mode, check your daily summary and schedule reminders. Use quiet hours or Focus to limit interruptions.
- **Files** — Search an approved folder of text or Markdown files with line references. Preview, approve and undo moves on sample PDFs.
- **Developer tools** — Get help with selected C# errors and compare [two GitHub relationship snapshots](docs/LISTS.md) offline.

</details>

**Still being tested** · The physical microphone picked up audio, but a complete real-room wake request remains unverified. Synthetic English tests covered wake detection and commands. Bangla and mixed speech need listening tests. Banglish pronunciation uses a small dictionary. Neural Bangla is unavailable.

## 03 — A Conversation With DARLING

*An illustrative exchange using Auto language, Caring mode and the nickname Shona. The time is an example.*

> **You** &nbsp; এখন কয়টা বাজে?<br>
> **Darling** &nbsp; এই নাও, Shona. এখন 8:30 PM।

> **You** &nbsp; Use short replies<br>
> **Darling** &nbsp; Short replies saved.

> **You** &nbsp; Calculator kholo<br>
> **Darling** &nbsp; Calculator khola ache.

She still remembers “Shona.” Short replies simply leave the nickname out.

<img src="docs/assets/pulse.svg" width="100%" alt="">

## 04 — Interface Preview

<p align="center">
  <img src="docs/assets/dashboard.png" width="858" alt="The rose-glass Today dashboard with voice sessions, Chrome homepage permissions, Quick chat and a command bar.">
</p>

<p align="center"><em>Today · Voice sessions, quick actions and an always-visible Stop button.</em></p>

<p align="center">
  <img src="docs/assets/compact.png" width="858" alt="Compact view with the command field, Talk, Run, Stop and glass opacity controls.">
</p>

Drag the heart to move the floating bar. Its keyboard opens compact view. **Glass opacity** ranges from 32% to 100%. High contrast makes the window opaque.

<details>
<summary><strong>Chat and Voice · Local models, conversation and speech controls</strong></summary>

**Chat** shows a synthetic microphone check and a real Qwen3 answer. The optional 4B switch applies for this session.

<img src="docs/assets/chat.png" width="858" alt="Chat with a 4B model switch and a Qwen3 reply identifying Paris as the capital of France.">

**Voice** lets you sample a voice before saving. The pink pointer highlights the speed control in response to a guidance request.

<img src="docs/assets/voice.png" width="858" alt="Voice Settings with Darling selected, the Test Darling's Voice button and a pointer highlighting the speed slider.">

</details>

<details>
<summary><strong>Desktop, Memory and Performance · Access and local settings</strong></summary>

**Desktop** separates app search, Chrome tab access, window controls and pointer OCR.

<img src="docs/assets/desktop-controls.png" width="858" alt="Desktop settings with separate permissions for window controls and text recognition near the pointer.">

**Memory** holds language, shortcut and data controls. The temporary profile path is hidden.

<img src="docs/assets/memory.png" width="858" alt="Memory settings with language selection, keyboard shortcuts, export and clear controls.">

**Performance** shows a moment in a test session. The desktop process readings exclude the separate AI and voice workers.

<img src="docs/assets/performance.png" width="858" alt="Local diagnostics showing the Windows build, free RAM, disk space and process memory.">

</details>

*All interface images are renders of DARLING’s Windows controls using temporary profiles.*

## 05 — Inside Her Mind

The [command router](Darling.Core/Commands.cs) matches requests to known tasks. The [permission checks](Darling.Core/Tools.cs) cover the tool, its target and the access you granted. Model replies can appear on screen or be read aloud. They cannot authorize actions.

```mermaid
flowchart TD
    T([Keyboard]) --> R(Command router)
    H([Hey Darling or Talk]) --> W(Whisper)
    W --> P(Voice policy)
    P -->|Needs review| T
    P -->|Allowed request| Q
    R --> Q(Plan and queue)
    S([Emergency Stop]) -.-> Q
    Q --> G(Permission checks)
    G --> A(Local tasks)
    A <--> M[(Preferences)]
    G --> D(Shared window or tab)
    G --> O(Pointer OCR)
    G --> I(One approved image)
    I --> F(SmolVLM)
    F --> V
    G --> C(Qwen3)
    O -->|Explain locally on request| C
    O --> V(On-screen result)
    C --> V
    D --> V
    A --> V
    V -.-> B([Optional speech])
    classDef core fill:#1C1015,stroke:#E67890,color:#FFF5F6
    classDef control fill:#561425,stroke:#FF8096,color:#FFF5F6
    classDef extra fill:#23171B,stroke:#F6A8AC,color:#FFF5F6,stroke-dasharray:4 3
    class T,H,R,Q,A,M,V,D core
    class G,S,P control
    class W,O,C,B extra
    linkStyle default stroke:#DA526D,stroke-width:1.6px
```

The queue allows one active task and up to eight waiting tasks. File moves, general window clicks and text insertion require review. Screen text, imported lists and document excerpts cannot trigger actions. [Explore the architecture](docs/ARCHITECTURE.md).

**Future work** includes understanding diagrams and proposing multi-step plans for review. See the [original blueprint](DARLING-Blueprint.md).

## 06 — Technology Stack

| Technology | Role in DARLING |
| --- | --- |
| **C# · .NET 10 · WPF** | Native Windows controls and transparent panels |
| **Win32 · Windows Forms** | Global shortcuts, session lock events and the tray icon |
| **UI Automation** | Reads visible labels and operates selected controls in a shared window |
| **Tesseract · tessdata_fast** | Reads English and Bangla text in a small, approved area near the pointer |
| **Chrome · Native Messaging** | Connects one shared tab to the Windows app through an optional local host |
| **SQLite · DPAPI** | Stores records locally and protects personal fields with your Windows identity |
| **Qwen3 · llama.cpp** | Local replies via a CPU worker with no open server port |
| **SmolVLM 500M · llama.cpp** | Optional CPU image descriptions and visual questions on request |
| **sherpa-onnx · Zipformer** | Detects the fixed English wake phrase locally on one CPU thread |
| **Whisper · whisper.cpp** | Transcribes short voice turns locally |
| **Kokoro · ONNX Runtime** | Generates English speech on the CPU without a dedicated GPU |
| **eSpeak NG · SAPI** | The pack adds lightweight Bangla and English speech. SAPI can use an installed English Zira voice without the pack. |

[Dependencies, versions and third-party terms](docs/MODELS.md) · [Voice pack manifest](voice/manifest.json)

## 07 — Built for Everyday Hardware

The base app runs without a model. Chat and transcription workers start on demand. Hands-free can reuse a neural speech worker for up to 45 seconds when memory permits. Below **3,800 MiB of available RAM**, choose Lightweight or Text only.

| Scope | Configuration |
| --- | --- |
| **Target** | AMD Ryzen 5 3400G · 16 GB RAM · integrated Radeon Vega 11 · 256 GB SSD · 1 TB HDD |
| **Tested** | Windows 10.0.26300 x64 · .NET SDK 10.0.404 · Desktop Runtime 10.0.15. The test record does not identify the CPU or GPU. |
| **Required** | Windows x64 build 19045 or later and .NET 10 Desktop Runtime x64. Minimum CPU and RAM have yet to be established. |

The tested portable folder took **4.95 GB** with all three Qwen3 models, Whisper Base, wake detection, voice output, OCR and Vision. Setup caches and source files require additional disk space.

| Sample on the test PC | Observed time |
| --- | --- |
| “Can you hear me?” with a verified default voice clip | 0.56–0.63 s to first audio |
| A generated answer to “What is the capital of France?” | 8.34–13.60 s to first audio |
| First English pointer read in a test window | 0.28–0.92 s to recognized text |

These are individual [test runs](STATUS.md). Speech timings start after synthetic input capture and exclude speaker playback. [Compare model timings](docs/LOCAL-AI.md) · [Speech measurements](docs/VOICE.md)

<img src="docs/assets/pulse.svg" width="100%" alt="">

## 08 — Privacy Is Personal

**You decide what she gets to see.** The microphone starts off. Screen reading requires a separate grant. DARLING processes commands on your PC and has no telemetry service. You’ll need internet access to clone the repository, download missing components or visit websites. Other apps and sync services can still use the network.

- **Hands-free** starts with listening only. The two app presets also allow registered app launches. **Voice + apps + Chrome** adds the exact HTTPS homepages on your list. Anyone nearby can use those permissions. **Mute** ends the voice session.
- **Window sharing** refreshes accessible labels while the approved app is in front. **Pointer OCR** needs an additional opt-in. Each request reads up to 640 × 160 pixels from that window. DARLING keeps the image in memory and does not save a screenshot. Only **Explain locally** sends the recognized excerpt to local Qwen. Sensitive filters can miss content, so avoid private or restricted windows.
- **Talk** closes the mic after a pause or at 12 seconds. Mute, Cancel, Stop or leaving the window interrupts recording. Audio is processed in memory. Questions go directly to the conversation.
- **Visual questions** require separate consent and can expose the chosen window’s entire client area to a local worker. Anyone nearby can trigger them while hands-free is active. Images and visual answers stay out of chat history.
- **Chat** keeps up to six exchanges on screen during the session. **Clear chat** removes them and the context for follow-up questions. No chat log is saved by DARLING.
- **Access expires.** Text search covers one folder for 10 minutes, without subfolders. One button inspection lasts 45 seconds. Desktop sharing expires after five minutes. A separate default-browser approval covers one homepage for ten minutes. The optional extension has a separate five-minute document grant. Revoking access ends the grant.
- **Moves need consent.** A 15-minute sample grant lets you preview demo moves. Approval is single-use and expires within two minutes. DARLING rechecks files, refuses overwrites and offers a fresh Undo review for verified moves.
- **Memory has limits.** DARLING keeps preferences, reminders, a move journal and up to 60 operational events under `%LOCALAPPDATA%\Darling`. Windows DPAPI protects personal fields. Metadata can remain readable, and other processes under your Windows account may access the data.
- **Private session** clears chat, disables the mic, hides history and reminders, revokes grants and pauses reminder delivery. Existing settings still apply. **Clear records** deletes preferences, reminders, events and undo history. Demo files, readable exports and backups remain.

> **Emergency Stop** · Press **Stop** or `Ctrl+Alt+Shift+F11` to interrupt speech, discard pending reviews and block new actions until **Rearm**. A step already in progress may finish. Stop cannot undo completed changes.

[Privacy, recovery and uninstall guide](docs/SECURITY.md)

## 09 — Getting Started

### Build and run

On Windows x64, install **PowerShell 7**, Git and the **.NET 10 x64 SDK** with Windows Desktop reference packs. Use SDK **10.0.404** or a later patch in the [same feature band](global.json). The [desktop solution](Darling.slnx) has no external NuGet packages.

```powershell
git clone https://github.com/JESAN-HR/DARLING-AI.git DARLING
Set-Location DARLING
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
dotnet restore Darling.slnx --configfile NuGet.Config --locked-mode
dotnet build Darling.slnx -c Release --no-restore
dotnet run --project Darling.Desktop -c Release --no-build
```

### Your first minute

1. Click the floating heart or use `Ctrl+Alt+Space`. Type `Hey Darling`, `এখন কয়টা বাজে?` or `Calculator kholo`. Voice input needs the optional packs below.
2. Try `Remind me in 1 minute: stretch`. Leave DARLING running for notifications. Closing the panel hides it in the tray. Right-click the tray icon to exit. DARLING checks overdue reminders at the next launch.
3. To try moving sample files, choose **Access → Grant Sample 1**. Type `PDF gula shajao`. In **Tasks**, inspect the proposed moves and decline or approve them. Try `Undo moves` after approval.

<details>
<summary><strong>Run the tests</strong></summary>

Exit DARLING from the tray first. Run both test programs from the repository root after the Release build.

```powershell
dotnet run --project Darling.Tests -c Release --no-build
dotnet run --project Darling.WindowsTests -c Release --no-build
```

See the [Windows test checklist](docs/TESTING.md) for optional desktop, accessibility, speech, performance and disconnected checks.

</details>

<details>
<summary><strong>Build a portable folder</strong></summary>

```powershell
dotnet publish Darling.Desktop -c Release --no-restore --no-self-contained -o artifacts/Darling
```

Keep the output folder together. Open `artifacts\Darling\Darling.Desktop.exe` on a PC with the .NET 10 Desktop Runtime x64. This unsigned build runs as an ordinary user. No startup task, service or firewall change is required.

</details>

<details>
<summary><strong>Add local chat and microphone input</strong></summary>

Publish the portable folder above, then run the setup from the repository root in PowerShell 7. Use a private, local folder outside cloud sync if you want to keep downloaded weights off sync services.

```powershell
.\local\Install.ps1 -Download -Light -Wake
.\artifacts\Darling\Darling.Desktop.exe
```

This downloads about 1.23 GB for Qwen3 1.7B, multilingual Whisper Base and the English wake detector. Allow 3 GB for setup. Windows `tar.exe` extracts the wake pack. Use `-Chat` instead of `-Light` for the larger Qwen3 4B. For the faster spoken model add `-FastVoice` (397 MB extra). For one-shot speech input alone omit both `-Light` and `-Wake`. To reuse a verified `artifacts\model-cache` offline omit `-Download`. Run the published executable to use the installed packs.

- **Hands-free** · Install the Voice pack below or select an installed Windows Zira in **Voice** and save. In **Today**, choose **Voice + apps** or **Hands-free** for listening alone. Wait for **Mic on** and say “Hey Darling, open Paint” or “Hey Darling, can you hear me?” Use **Mute** to end at any time.
- **Ask** · Try “What makes a sunset red?” and then “Explain that in one sentence.” Read the reply in **Chat**. Generation can take several seconds.
- **Talk** · Choose **Talk · 12s** and say “What time is it?” Pause or select **Done**. DARLING answers without a Run click. If needed, check Windows microphone access for desktop apps. **Memory** lets you set English or বাংলা explicitly if Auto misidentifies the language.
- **Listen** · Enable **Read chat replies aloud this session** in **Chat**. Choose an available voice in **Voice**. [Setup, benchmarks and limits](docs/LOCAL-AI.md).

</details>

<details>
<summary><strong>Add offline speech output</strong></summary>

Publish the portable folder above first. The pack needs PowerShell 7, `curl.exe` for downloads and 750 MiB of free space. On a fresh checkout, the first command downloads about 116 MB of pinned assets and verifies their sizes and hashes. For offline setup, copy a previously verified `artifacts\voice-cache` directory into place and skip that first line.

```powershell
.\voice\Fetch.ps1 -Download
.\voice\Prepare.ps1
dotnet restore Darling.Voice --configfile NuGet.Config --locked-mode
.\voice\Package.ps1 -Destination (Join-Path $PWD 'artifacts/Darling/Voice')
.\artifacts\Darling\Darling.Desktop.exe
```

In **Voice**, choose a preset and sample language, then select **Test Darling's Voice**. Save voice and personality separately. Auto-read starts off. Without the pack, choose **Zira** if installed or **Text only**.

For `dotnet run`, package the worker beside the development executable as well. See [local pack setup](docs/LOCAL-AI.md) to install chat, hearing and wake files in that same folder.

```powershell
.\voice\Package.ps1 -Destination (Join-Path $PWD 'Darling.Desktop/bin/Release/net10.0-windows/Voice')
```

To test the published worker and Windows speech together, exit the app first. The speech check requires an installed Windows David or Zira voice.

```powershell
dotnet run --project Darling.WindowsTests -c Release --no-build -- --worker --speech
```

</details>

<details>
<summary><strong>Add the 4B model alongside 1.7B, Vision, pointer OCR or Chrome sharing</strong></summary>

After publishing, exit DARLING and run only the commands for the packs you want. Keep **1.7B** as your standard Chat pack to use the additional 4B switch.

```powershell
# Optional Qwen3 4B for typed questions and reviewed explanations
.\local\Install.ps1 -Download -Chat -Speech None -Destination artifacts/Darling/Deep

# Optional English and Bangla text recognition
.\local\Install-Ocr.ps1 -Download

# Optional visual questions
.\local\Install.ps1 -Download -Vision -Speech None
```

1. Launch `artifacts\Darling\Darling.Desktop.exe`. In **Chat**, turn on **Qwen3 4B for typed questions** to use the larger model for this session.
2. For [pointer OCR](docs/VISION.md), open **Desktop**, allow text recognition and choose **Pick another app · 4s**. Switch to a non-sensitive app, confirm it, then return to it. Ask “Read near my pointer” during a hands-free session. With listening off, use **Read near pointer · 4s** instead.
3. For Chrome homepages, review the list in **Today** and choose **Voice + apps + Chrome**. To interact with one page, follow the [extension and per-user host setup](docs/CHROME.md). Opening a homepage works without the extension.

</details>

<details>
<summary><strong>Troubleshoot startup, shortcuts and speech</strong></summary>

- **Restore fails** · Check the SDK feature band and Windows Desktop reference packs. [NuGet.Config](NuGet.Config) clears package sources by design.
- **Actions disabled** · Check the shortcut status at the bottom of the panel. Change conflicting shortcuts in **Memory**. Confirm the Stop shortcut and Windows session lock listener are available. Both are required for desktop actions.
- **Download interrupted** · Rerun the fetch step to resume. If verification fails, remove only the identified corrupt cache file before retrying.
- **No sound** · Check Silent mode, Focus, volume and the Voice pack status. The `Voice` directory must be beside the executable you launched. [Voice setup and limitations](docs/VOICE.md).

</details>

## 10 — Development Roadmap

A checked item marks a delivered step. The [status log](STATUS.md) tracks the evidence and remaining tests for each milestone.

- [x] **M0 — Foundation** · The Release build and tests for storage, migration, backup and restart passed. Clean-profile and disconnected checks are pending.
- [ ] **M1 — Desktop Assistant** · The floating bar, compact view and dashboard are available. Verify physical shortcuts, mixed-DPI displays, locks and reminders.
- [ ] **M2 — Local AI and Voice** · Validate live bilingual dictation, improve chat latency and evaluate spoken replies. Model-assisted planning remains open.
- [ ] **M3 — Screen Intelligence** · Test pointer OCR, local explanations and reviewed controls across more apps and display settings.
- [ ] **M4 — Browser Intelligence** · A public tab connected in testing. Verify foreground reading, link review and draft insertion on live pages.
- [ ] **M5 — Personalization and Advanced Automation** · Measure real-room wake accuracy and explore teachable routines and proactive suggestions.
- [ ] **M6 — Optimization and Release** · Measure the full app under everyday workloads, verify disconnected setup and removal, and address signing.

**Next test** · Run the [exit checklist](docs/TESTING.md) on a clean Windows profile with the network disconnected and the voice pack removed.

## 11 — Contributing

Start with the [blueprint](DARLING-Blueprint.md), [engineering instructions](DARLING-Codex-Prompt.md) and [current status](STATUS.md). Discuss larger changes with the owner first. Keep changes focused, preserve the offline path and include the tests you ran and any checks still pending.

Use synthetic data in examples and bug reports. Keep private documents, profile paths, account exports, voice weights and local build outputs out of submissions.

## 12 — License

This repository does not include a project license. Ask the owner before redistributing DARLING. Review the [OCR licenses](docs/VISION.md#optional-installation) and [third-party notices](docs/MODELS.md) for the optional packs, particularly the GPL terms for eSpeak NG and the linked worker.

<img src="docs/assets/pulse.svg" width="100%" alt="">

<p align="center"><sub>13 &nbsp; / &nbsp; GOODNIGHT</sub></p>

<p align="center"><strong>Every machine deserves a little soul.</strong></p>

<p align="center">
  <img src="docs/assets/darling-footer.svg" width="100%" alt="DARLING — The Mind Behind Your Screen. A single star rises over a rose-lit horizon.">
</p>

<p align="center">
  <em>Made with passion, curiosity and a little obsession.</em><br><br>
  <a href="#darling">Back to top ↑</a>
</p>
