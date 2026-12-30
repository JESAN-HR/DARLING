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

Darling.Voice is a separately packaged command-line child. No open network listener or shared server. The parent launches a fixed executable with redirected anonymous pipes. A bounded JSON request arrives on stdin, 24 kHz mono 16-bit PCM returns in length-prefixed phrases. No audio files. The worker uses CPU-only ONNX Runtime with telemetry disabled, eSpeak NG for phonemes and formant audio, and three inference threads. It exits after each request. Mute or Stop interrupts the pipe and playback and ends only that owned child after a short grace interval. The Windows SAPI fallback is in-process. No microphones or training data.

Current limitations include in-process OS APIs that can block, file checks followed by path-based renames and verification of visible app windows rather than application readiness. See STATUS for open validation items.
