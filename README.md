<a name="darling"></a>
<p align="center">
  <img src="docs/assets/darling-banner.svg" width="100%" alt="DARLING — The Mind Behind Your Screen. A glowing rose-red orb encircled by fine threads of light.">
</p>

<h3 align="center">
  <sup>THE VISION</sup><br>
  “She hears you. She understands you. She remembers you.”
</h3>
<p align="center"><em>Intelligence has never felt this personal.</em></p>

<p align="center">
  <strong>A private Windows companion for Bangla, English and Banglish.</strong><br>
  Say “Hey Darling” for a hands-free conversation with local Qwen3.<br>Enable it once per session with the optional voice and AI packs.<br>
  No account, paid API or cloud processing required.
</p>

<p align="center">
  <img src="docs/assets/windows.svg" alt="Windows x64">
  <img src="docs/assets/dotnet.svg" alt="C# and .NET 10">
  <img src="docs/assets/offline.svg" alt="Offline capable">
  <img src="docs/assets/status.svg" alt="In development">
</p>

<p align="center">
  <a href="#01--meet-darling">Overview</a>&nbsp; ·
  <a href="#02--what-makes-her-special">Features</a>&nbsp; ·
  <a href="#05--inside-her-mind">Architecture</a>&nbsp; ·
  <a href="#09--getting-started">Installation</a>&nbsp; ·
  <a href="#08--privacy-is-personal">Privacy</a>&nbsp; ·
  <a href="#10--development-roadmap">Roadmap</a>&nbsp; ·
  <a href="#11--contributing">Contributing</a>
</p>

## 01 — Meet DARLING

**Digital Assistant for Reasoning, Learning, Interaction, Navigation and Guidance.**

It’s late, and you have one more problem set to finish. Tap the snowflake and type `Study mode chalu koro`. If you saved Calculator in **Routines**, DARLING opens it for you. Ask for the time in Bangla and she’ll answer in Bangla, with a little warmth and the nickname you picked.

**The desktop works without a model.** Add the [optional packs](#09--getting-started) for local Qwen3 conversations, Whisper speech input or spoken replies. Type “Hey Darling” for an immediate greeting. For voice, enable **Hands-free · Hey Darling** in Today and wait for **Mic on**.

## 02 — What Makes Her Special

| Available now | What you can do |
| --- | --- |
| **Conversation** | Ask Qwen3 a question and follow up. It can use up to two recent exchanges from this session. Chat answers can be wrong and cannot trigger tools. |
| **Hands-free** | Choose **Start hands-free + allow app launches**. At **Mic on**, say “Hey Darling, open Paint” in one breath or pause after the wake phrase. Pause to send. Follow up after the reply. Say “go to sleep” for standby or “stop listening” to end. |
| **Show me** | Ask “Where is the speed control?” for a highlight inside DARLING. Try “Show me the percent button in Calculator” for an experimental one-use lookup. |
| **Talk** | Ask once and pause. Questions send automatically. Sensitive actions still require approval. |
| **App search** | Try “Open Chrome browser, then open Calculator”. Windows provides fresh app names. Set a session nickname under **Desktop** for hard-to-pronounce names. |
| **Websites** | “Go to YouTube” asks permission to open the site in your default browser. The [optional Chrome adapter](docs/CHROME.md) adds experimental single-tab controls. |
| **Language** | Browse 30 example phrases for ten tasks. In **Auto**, the command language guides the reply. [See the phrases](Darling.Core/Commands.cs). |
| **Voice** | With the optional pack, preview **Darling** and **Velvet**, two original synthetic female voice blends for English. Adjust pitch, speed, volume and expression. Mute mid-sentence or stay text-only. |
| **Personality** | Save a nickname, pronunciation rules and a reply style independently of the voice. Choose **Professional**, **Caring**, **Playful**, **Romantic** or **Silent**. Each mode uses preset wording. |
| **Routines** | Open Calculator or Notepad, choose a Study routine, check the daily summary and schedule reminders. Set quiet hours or use Focus. |
| **Files** | Search a folder of text or Markdown files with line references. Preview, approve and undo moves on disposable sample PDFs. |
| **Local tools** | Get help with selected C# errors and commands. Compare [two GitHub relationship snapshots](docs/LISTS.md) offline without connecting your account. |

**Experimental** · Share a foreground Windows app for five minutes. Read visible accessibility labels, point to a control, scroll, review a named click or type a draft into an empty field. App support varies. [Desktop guide and limits](docs/DESKTOP-GUIDE.md).

**Speed** · Quick chat keeps your selected voice. Synthetic English tests reached a neural acknowledgment in 1.14–1.44 seconds for Calculator. Open-ended answers took longer. [Method and limitations](docs/LOCAL-AI.md).

**In progress** · The microphone path still needs a live device test. Whisper transcribed synthetic English in tests. Bangla and mixed speech need evaluation. Bangla speech uses a lightweight engine. Banglish pronunciation relies on a small dictionary. The synthetic whisper sounds robotic. Neural Bangla is unavailable, and voice quality still needs listening tests. [Read the voice guide](docs/VOICE.md).

## 03 — A Conversation With DARLING

*A simulated exchange using the app’s reply templates. Here, the language is set to Auto, the tone is Caring and the nickname is Shona. The time is illustrative.*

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
  <img src="docs/assets/dashboard.png" width="700" alt="DARLING’s glass dashboard with Today selected, command examples, a text field and the Stop control.">
</p>

<p align="center"><em>The Windows dashboard, rendered from the app with demo data.</em></p>

Drag the dashboard by its header or move the snowflake separately. The inward arrows switch to compact view. **Glass opacity** ranges from 32% to 100%. The tint lets other windows show through without capturing the desktop. High contrast makes the background opaque.

<details>
<summary><strong>See Chat, the floating orb and compact panel</strong></summary>

<p align="center">
  <img src="docs/assets/chat.png" width="700" alt="Hands-free test showing a synthetic mic check and a Qwen3 answer to a geography question.">
</p>
<p align="center">
  <img src="docs/assets/orb.png" alt="Floating blue snowflake with Ready status and Stop button.">
</p>
<p align="center">
  <img src="docs/assets/compact.png" width="700" alt="Compact panel with a single command field, response area, Run and Stop controls.">
</p>

</details>

<details>
<summary><strong>Explore Voice, Memory and Performance</strong></summary>

**Desktop** · Review the sharing controls and website permissions.

<p align="center">
  <img src="docs/assets/desktop-controls.png" width="700" alt="Desktop controls for sharing a window and enabling Calculator key presses.">
</p>

**Voice** · Choose a sample language and select **Test Darling's Voice** before saving.

<p align="center">
  <img src="docs/assets/voice.png" width="700" alt="Voice settings showing a local voice pack, sample controls, pitch, speed, expression and volume.">
</p>

**Memory** · Review shortcuts, export preferences or clear records. The temporary profile path is hidden.

<p align="center">
  <img src="docs/assets/memory.png" width="700" alt="Memory settings in a temporary profile with language, shortcut and record controls.">
</p>

**Performance** · These readings describe one moment in a test session. They are separate from the [speech benchmarks](docs/VOICE.md).

<p align="center">
  <img src="docs/assets/performance.png" width="700" alt="Performance view showing the Windows build, free RAM, disk space and process memory.">
</p>

</details>

## 05 — Inside Her Mind

The [router](Darling.Core/Commands.cs) matches a typed phrase to a known task. DARLING builds a plan from predefined steps. The [permission checks](Darling.Core/Tools.cs) cover each tool, its target and the access you granted.

```mermaid
flowchart TD
    H([Hands-free opt-in]) --> K(Hey Darling)
    K --> U(Whisper turn)
    U --> B(Voice policy)
    B -->|Conversation or allowed task| Q
    B -->|Needs review| T
    L([Talk once]) --> U
    I([Type]) --> T
    T([Review and Run]) --> R(Command router)
    R --> Q(Plan and queue)
    S([Emergency Stop]) -.-> Q
    Q --> G(Permission checks)
    G --> A(Local task)
    G --> W(Shared window controls)
    G --> X(Optional Chrome tab)
    W --> V
    X --> V
    G --> C(Qwen3 chat)
    G --> D(PDF review)
    D --> F(Move PDFs)
    A <--> M[(Memory)]
    A --> V(On-screen result)
    F --> V
    C --> V
    V -.-> O([Optional speech])
    classDef core fill:#1C1015,stroke:#E67890,color:#FFF5F6
    classDef control fill:#561425,stroke:#FF8096,color:#FFF5F6
    classDef extra fill:#23171B,stroke:#F6A8AC,color:#FFF5F6,stroke-dasharray:4 3
    class T,R,Q,A,F,M,V,L,I core
    class G,S,D control
    class U,C,O extra
    linkStyle default stroke:#DA526D,stroke-width:1.6px
```

Type directly into the same field to skip dictation. Unmatched questions can go to Qwen3. PDF moves require approval. Window sharing and browser handoff have separate grants. Chat speech has its own session switch. Document excerpts, imported lists and button labels cannot trigger actions. The queue allows one active task and up to eight waiting tasks. [Explore the architecture](docs/ARCHITECTURE.md).

**Proposed** · Pixel-level interpretation and model-generated plans for human review are future work. See the [original blueprint](DARLING-Blueprint.md).

## 06 — Technology Stack

| Technology | Role in DARLING |
| --- | --- |
| **C# · .NET 10 · WPF** | Native Windows controls and transparent panels |
| **Win32 · Windows Forms** | Global shortcuts, session lock events and the tray icon |
| **UI Automation** | Reads visible labels and operates selected controls in a shared window |
| **SQLite · DPAPI** | Stores records locally and protects personal fields with your Windows identity |
| **Qwen3 · llama.cpp** | Local replies via a CPU worker with no open server port |
| **sherpa-onnx · Zipformer** | Detects the fixed English wake phrase locally on one CPU thread |
| **Whisper · whisper.cpp** | Transcribes short voice turns locally |
| **Kokoro · ONNX Runtime** | Generates English speech on the CPU without a dedicated GPU |
| **eSpeak NG · SAPI** | The pack adds lightweight Bangla and English speech. SAPI can use an installed English Zira voice without the pack. |

[Dependencies, versions and third-party terms](docs/MODELS.md) · [Voice pack manifest](voice/manifest.json)

## 07 — Built for Everyday Hardware

The desktop app runs without a model. Local workers use three CPU threads and exit after each request. Below **3,800 MiB of available RAM**, choose Lightweight or Text only.

| Scope | Configuration |
| --- | --- |
| **Target** | AMD Ryzen 5 3400G · 16 GB RAM · integrated Radeon Vega 11 · 256 GB SSD · 1 TB HDD |
| **Tested** | Windows 10.0.26300 x64 · .NET SDK 10.0.404 · Desktop Runtime 10.0.15. The test record does not identify the CPU or GPU. |
| **Required** | Windows x64 build 19045 or later and .NET 10 Desktop Runtime x64. Minimum CPU and RAM have yet to be established. |

On the first English model load in one trial, the worker produced its first audio buffer in **3,449 ms** and reached a **255 MiB** peak working set. The timing excludes process startup and speaker latency. [Compare the speech trials](docs/VOICE.md).

<img src="docs/assets/pulse.svg" width="100%" alt="">

## 08 — Privacy Is Personal

**You decide what she gets to see.** The microphone starts off. Choose **Talk** for one request or **Hands-free** for a timed conversation. There is no screen capture or telemetry service. Cloning, installing missing prerequisites and fetching uncached model files need a connection. Command processing stays on your PC. Other apps and sync services can still use the network.

- **Hands-free** can listen in the tray for 30 minutes. Anyone nearby can trigger it and hear answers. A separate switch permits launching registered Windows apps for this session. Other recognized actions require review. **Mute** revokes listening and voice launches.
- **Talk** closes the mic after a pause or at 12 seconds. Mute, Cancel, Stop or leaving the window interrupts recording. Audio is processed in memory. Questions go directly to the conversation.
- **Chat** keeps up to six exchanges on screen during the session. **Clear chat** removes them and the context for follow-up questions. No chat log is saved by DARLING.
- **Access expires.** Text search covers one folder for 10 minutes, without subfolders. One button inspection lasts 45 seconds. Desktop sharing expires after five minutes. Website access covers the approved home page for ten minutes. The optional extension has a separate five-minute document grant. Revoking access ends the grant.
- **Moves need consent.** A 15-minute sample grant lets you preview demo moves. Approval is single-use and expires within two minutes. DARLING rechecks files, refuses overwrites and offers a fresh Undo review for verified moves.
- **Memory has limits.** DARLING keeps preferences, reminders, a move journal and up to 60 operational events under `%LOCALAPPDATA%\Darling`. Windows DPAPI protects personal fields. Metadata can remain readable, and other processes under your Windows account may access the data.
- **Private session** clears chat, disables the mic, hides history and reminders, revokes grants and pauses reminder delivery. Existing settings still apply. **Clear records** deletes preferences, reminders, events and undo history. Demo files, readable exports and backups remain.

> **Emergency Stop** · Press **Stop** or `Ctrl+Alt+Shift+F11` to interrupt speech, discard pending reviews and block new actions until **Rearm**. A step already in progress may finish. Stop cannot undo completed changes.

[Privacy, recovery and uninstall guide](docs/SECURITY.md)

## 09 — Getting Started

### Build and run

Use **PowerShell 7**, Git and the **.NET 10 x64 SDK** with Windows Desktop reference packs on Windows x64. Use SDK **10.0.404** or a later patch in the [same feature band](global.json). The [desktop solution](Darling.slnx) has no external NuGet packages.

```powershell
git clone https://github.com/JESAN-HR/DARLING.git
Set-Location DARLING
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
dotnet restore Darling.slnx --configfile NuGet.Config --locked-mode
dotnet build Darling.slnx -c Release --no-restore
dotnet run --project Darling.Desktop -c Release --no-build
```

### Your first minute

1. Click the snowflake or use `Ctrl+Alt+Space`. Try `Hey Darling`, `এখন কয়টা বাজে?` or `Calculator kholo`.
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

- **Hands-free** · Install the Voice pack below or select an installed Windows Zira in **Voice** and save. In **Today**, choose **Start hands-free + allow app launches** or **Hands-free · Hey Darling** for listening alone. Wait for **Mic on** and say “Hey Darling, open Paint” or “Hey Darling, can you hear me?” Use **Mute** to end at any time.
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

For `dotnet run`, package the worker beside the development executable as well.

```powershell
.\voice\Package.ps1 -Destination (Join-Path $PWD 'Darling.Desktop/bin/Release/net10.0-windows/Voice')
```

To test the published worker and Windows speech together, exit the app first. The speech check requires an installed Windows David or Zira voice.

```powershell
dotnet run --project Darling.WindowsTests -c Release --no-build -- --worker --speech
```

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
- [ ] **M1 — Desktop Assistant** · Verify physical shortcuts, lock events, real reminders, Notepad and folder launches on a clean desktop.
- [ ] **M2 — Local AI and Voice** · Validate live bilingual dictation, improve chat latency and evaluate spoken replies. Model-assisted planning remains open.
- [ ] **M3 — Screen Intelligence** · Check live Calculator and Notepad versions, focus and owner interruption.
- [ ] **M4 — Browser Intelligence** · Validate the optional Chrome adapter end to end.
- [ ] **M5 — Personalization and Advanced Automation** · Measure real-room wake accuracy and explore teachable routines and proactive suggestions.
- [ ] **M6 — Optimization and Release** · Measure the full app under everyday workloads, verify disconnected setup and removal, and address signing.

**Next test** · Run the [exit checklist](docs/TESTING.md) on a clean Windows profile with the network disconnected and the voice pack removed.

## 11 — Contributing

Start with the [blueprint](DARLING-Blueprint.md), [engineering instructions](DARLING-Codex-Prompt.md) and [current status](STATUS.md). Discuss larger changes with the owner first. Keep changes focused, preserve the offline path and include the tests you ran and any checks still pending.

Use synthetic data in examples and bug reports. Keep private documents, profile paths, account exports, voice weights and local build outputs out of submissions.

## 12 — License

This repository does not include a project license. Ask the owner before redistributing DARLING. Review the [third-party notices](docs/MODELS.md) for the optional voice pack, particularly the GPL terms for eSpeak NG and the linked worker.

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
