# Architecture

Darling.Core targets net10.0. It contains the exact multilingual router, typed plans, effect registry, policy, bounded single-writer queue, demo workflow, search, relationship comparison, tone and speech preparation. TimeProvider controls time-dependent decisions. Darling.Windows handles SQLite, Windows DPAPI, shortcut messages, registered application launch, window checks and local audio. Darling.Desktop is the WPF and tray composition root. Darling.Tests and Darling.WindowsTests are independent executable harnesses.

## Commands and approval

Only deliberate typed aliases and explicit UI events create actions. Plans are constructed from records in code. There is no arbitrary tool JSON executor. Role, step schema, combined effects, target and active scope are checked before dispatch. Review instances bind the current SID, plan, version, content fingerprint, scope and expiry. Approval is consumed once. Revocation, denial, cancellation and restart discard authority.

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

Talk submits a single mic.once ticket with a fresh grant. The desktop thread shows a listening indicator. WinMM captures five rotating 50 ms buffers on the queue thread. Input ends after 12 seconds, 5 seconds without speech, a pause of about 1.1 seconds, Done or cancellation. The recorder resets the device, releases returned buffers and closes the handle before launching Whisper. The microphone is never part of the synthesis loop.

The app passes 16 kHz mono WAV bytes to whisper-cli over stdin and reads a text draft from stdout. The result has no dispatch authority. The owner must submit it from the editable input. Exact commands keep their existing routing. Greetings and microphone checks use local wording. Other messages can enter chat.reply, a separate tool with no desktop capabilities.

The chat worker runs llama-completion in offline CPU mode with the Qwen3 non-thinking template and a 2,048-token context. A one-use Windows named pipe restricted to the current user supplies the prompt. The parent checks the client process ID. Conversation text is excluded from arguments and files. Responses stream into a text control and never enter the router. The last two model exchanges can supply follow-up context within the size limit. No database migration is required. Both native workers exit per request, share the bounded queue and are cancelled by Stop.

See the [local model guide](LOCAL-AI.md) for measurements and pack setup.
