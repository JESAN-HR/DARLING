# Architecture

Darling.Core targets net10.0. It contains the exact multilingual router, typed plans, effect registry, policy, bounded single-writer queue, demo workflow, search, relationship comparison, tone and speech preparation. TimeProvider controls time-dependent decisions. Darling.Windows handles SQLite, Windows DPAPI, shortcut messages, registered application launch, window checks and local audio. Darling.Desktop is the WPF and tray composition root. Darling.Tests and Darling.WindowsTests are independent executable harnesses.

## Commands and approval

Visual questions use a dedicated `window.vision` step. Its grant covers a single chosen window for up to five minutes, with one frame per deliberate request. The worker receives a square RGB image and a bounded question over stdin. It verifies its Windows x64 b13833 library and model inventory before inference. The pinned SmolVLM projector produces one tile and an overview of the same square. The worker encodes the tile once and decodes both positions. ABI offsets, inventory hash and expected chunk layout must be checked again before upgrading. Results go only to the display and optional speech. Ordinary Qwen chat never receives this image.

Typed commands, explicit UI events and narrowly scoped voice intents create actions. Plans are constructed from records in code. There is no arbitrary tool JSON executor. Role, step schema, combined effects, target and active scope are checked before dispatch. Review instances bind the current SID, plan, version, content fingerprint, scope and expiry. Approval is consumed once. Revocation, denial, cancellation and restart discard authority.

WorkQueue permits one active item and eight waiting items. Stop uses a dedicated Win32 message thread and a short admission lock. Epoch invalidation prevents old tickets from resuming after rearm. An already admitted operation can finish. The interface reports cancellation, partial work and uncertain outcomes. Stop does not undo work.

The settings view and grant controls handle local settings directly. Ordinary commands and routines use Assistant and Registry. Operational history records only a registered tool ID, status and time. UI Automation, file excerpts, relationship snapshots and learned phrases are data. Correction suggestions populate the editable command field and require a new deliberate submission.

## Persistence and recovery

LocalStore binds parameters on a serialized Windows SQLite connection. Schema v1 holds preferences. Version 2 adds reminders, move journal and events. Integrity and version checks precede migration. A separate SQLite snapshot precedes the transactional v1 upgrade. Settings, study selection, persona, nickname, voice, pronunciation, corrections, reminder bodies and journal entries use current-user DPAPI.

Reminder claims commit before notification. A crash between the two can suppress a popup. The reminder remains visible in Today. Intent is journaled before each no-overwrite rename. Only verified entries can produce undo proposals. An unresolved intent or undoing entry requires manual inspection. Restart performs no automatic file reconciliation or replay.

## Rendering and voice

Dashboard and orb are small WPF transparent windows with separately tinted surfaces. Opacity is independent of content. There is no desktop readback or full-screen effect. The only optional animation is activity feedback when motion is allowed.

Darling.Voice is a separately packaged command-line child. No open network listener or shared server. The parent launches a fixed executable with redirected anonymous pipes. A bounded JSON request arrives on stdin, 24 kHz mono 16-bit PCM returns in length-prefixed phrases. No audio files. The worker uses CPU-only ONNX Runtime with telemetry disabled, eSpeak NG for phonemes and formant audio, and three inference threads. It exits after each request. Mute or Stop interrupts the pipe and playback and ends only that owned child after a short grace interval. The Windows SAPI fallback is in-process. The speech-output worker has no microphone access or training path.

Current limitations include in-process OS APIs that can block, file checks followed by path-based renames and verification of visible app windows rather than application readiness. See STATUS for open validation items.

## Microphone and chat

Talk submits a single mic.once ticket with a fresh grant. WinMM uses five 50 ms blocks. A pause of about 650 ms, eight seconds of initial silence, twelve seconds total, Done or cancellation ends capture. The recorder releases the input before Whisper.

Talk and hands-free share an explicit voice router. A 16 kHz mono WAV goes to Whisper over stdin. Chat, greetings, time, guides and allowed launches proceed without another submission. General model replies never enter command dispatch.

The chat worker runs llama-completion in offline CPU mode with the Qwen3 non-thinking template and a 2,048-token context. A one-use Windows named pipe restricted to the current user supplies the prompt. The parent checks the client process ID. Conversation text is excluded from arguments and files. Responses stream into a text control and never enter the router. The last two model exchanges can supply follow-up context within the size limit. No database migration is required. Both native workers exit per request, share the bounded queue and are cancelled by Stop.

Hands-free creates a fresh, expiring mic.wake grant. A one-thread sherpa-onnx recognizer monitors 50 ms buffers outside the task queue. A two-second rolling PCM buffer preserves commands overlapping keyword detection. Combined turns require a recognized leading wake phrase. The app closes input before playback. Follow-up audio uses the single-worker queue and ends after a 650 ms pause, eight seconds without voice or twelve seconds total. Whisper uses a bounded audio context. The Voice package pre-renders three fixed, checksum-verified cues for the default English profile. Other profiles prepare their own cues on demand. The app discards the cues on exit from the session. Windows Zira synthesizes on demand.

The voice router handles sleep, stop, mic checks, time, guidance, app search, website approvals, desktop control and chat. The app searches the Windows Applications shell folder by registered name on an STA thread. Only the matching entry's default verb can run. Website proposals contain one exact HTTPS hostname. No model text is used as executable input.

A five-minute LiveWindow grant binds a process start time, window handle and random ID. Shared UI Automation values stay outside model history. Calculator clicks require the independent keys grant. Notepad insertion requires a one-use plan bound to a user, empty control, grant and expiring review. Only the approved draft can reach the typed action. A verification failure never retries. See [Desktop guidance](DESKTOP-GUIDE.md).

General app sharing binds a foreground process instance and a five-minute grant. UI Automation inspects bounded visible labels. A named action or insertion uses a one-time approval with a runtime control ID. The optional [Chrome adapter](CHROME.md) binds one active document to an expiring current-user named pipe. The extension checks draft and link previews locally.

See the [local model guide](LOCAL-AI.md) for measurements and pack setup.
