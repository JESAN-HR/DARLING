# Privacy, scope and recovery

## Local boundary

DARLING has no cloud inference, runtime HTTP client, telemetry service, keyboard logger, continuous capture, startup registration or account connection. Only the separate opt-in setup scripts download model assets. Typing needs neither network nor microphone access. Talk needs Windows desktop microphone permission and a deliberate click for each request. No firewall changes are made. To independently deny runtime outbound connections, review full paths of the published Darling.Desktop.exe and Voice\Darling.Voice.exe. If desired, the owner can use Windows Defender Firewall with Advanced Security to create a separate outbound Program block rule for each exact file. Record the two names, verify paths, then disable or delete only those rules to reverse. Never block Chrome, dotnet.exe or a shared Windows service globally. External apps can use their own network access.

Data is stored under %LOCALAPPDATA%\Darling. Keep application data and exports on private local storage. Files saved to a synced folder can be uploaded by its existing sync provider. Windows [current-user protection](https://learn.microsoft.com/en-us/windows/win32/api/dpapi/nf-dpapi-cryptprotectdata) protects personal payloads, not the whole database. Times, state, identifiers and preference keys can remain visible. Other same-user processes may access data or alter the application, DLLs and checksum lists. Digests detect accidental corruption. The portable build has no signing certificate.

Events are capped at 60. No raw prompts, clipboard history, document bodies, browser cookies, screenshots, audio or keystrokes are logged. Private mode hides history and reminders, blocks new saved commands, cancels grants and suspends notification claims. It is not a separate Windows identity. Existing configuration still applies. Intentional exports are readable JSON. Notifications use generic text and can be suppressed by Windows.

## Conversation boundary

Local model packs are optional. No microphone opens at startup. Talk grants one foreground capture of up to 12 seconds. Mute, Cancel, Stop, Focus, losing focus, hiding the window or a lock notification can interrupt the request. Check the draft before pressing Enter. Desktop microphone permission is a Windows setting separate from DARLING’s one-use request. No background wake detection is present.

Audio stays in memory and pipes. Chat text and drafts are visible to someone who can see your screen. They are excluded from the app database, operational events and model arguments. Windows paging, crash dumps and other same-user processes remain outside this boundary. Generated text may be wrong, including claims about actions. A model reply cannot submit a command or confirm a review. Chat read-aloud is a separate session opt-in. A spoken reply can be heard by others.

Clear chat removes visible turns and the in-memory context. Stop and a change to private mode also clear them. Private mode blocks microphone capture and uses no retained chat history. The transfer cache and installed model folders contain binaries and model weights. Keep them out of synced folders if desired. For independent network blocking, include Chat\llama-completion.exe and Hearing\whisper-cli.exe in any per-program rules you choose to create.

## Grants

- Sample 1 and 2 are dedicated, disposable slots. First use seeds eight blank PDFs and course directories. Access lasts 15 minutes. Review lasts at most two minutes. The allowed names map only within the same fixed local drive. File size, times and SHA-256 are rechecked. Links, ambiguity, stale previews and overwrites are refused. Keep demos away from untrusted concurrent writers. Path checks cannot completely prevent a malicious same-user race.
- Study mode opens approved local apps and a temporary folder for 15 minutes. It never grants document reading. Text search requires a separate ten-minute opt-in, no recursion and no persistent index. Select folders that contain no secrets. Revoke clears excerpts.
- Calculator button inspection is a 45-second one-use grant for a button label. The reader checks window identity, process, foreground and control type. Password fields and unrelated windows are out of scope. No screenshots, mouse clicks or typed input.
- Stop invalidates queue tickets and reviews. It cannot retract already committed effects. If a file's outcome is uncertain, inspect both locations before taking any new action. Keep an independent backup.

## Restore and uninstall

Exit via the tray before backups or restore. Copy the data directory privately. Preserve a broken directory separately, then restore a known good offline copy for the same user and machine. A .v1-*.bak pre-migration snapshot can be copied as darling.db into a fresh data directory. A stale snapshot may reintroduce reminders or invalidate journal history. Check actual files before approving any work.

Memory → Clear records removes preferences, reminders, undo metadata and events after confirmation. It leaves demo files, exports and migration backups. Resolve outstanding undo needs first. For uninstall exit via tray, remove the portable application folder, then decide separately whether to keep %LOCALAPPDATA%\Darling, any exported files and the development voice and model caches. No service, registry startup entry or browser extension requires cleanup. Do not remove shared Windows components or disable system protections.
