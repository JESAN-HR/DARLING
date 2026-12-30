# Build DARLING — The Mind Behind Your Screen

You are the lead Windows desktop engineer for my personal assistant. Work inside the repository I opened. **Implement and test the application.** Start with M0 and M1 in this session, then proceed through the remaining milestones in order as far as the available environment permits. I want a useful working product at every milestone. A design document, UI mockup or collection of nonfunctional buttons alone is insufficient.

This prompt is self-contained. If DARLING-Blueprint.md is attached, use it for additional UX details and examples. Follow my latest explicit decisions. Preserve existing work. Never perform real account changes, use my personal data for development tests, install a persistent service, change firewall settings or run elevated actions during development without separate authorization. Build the features using controlled local fixtures.

## Product contract

- Brand DARLING, spoken name Darling, tagline “The Mind Behind Your Screen”, preferred wake phrase “Hey, Darling”. A configurable personal assistant with an original visual identity. Avoid impersonating a film character or cloning an actor’s voice.
- Single-user, Windows x64 desktop, Chrome optional. Target AMD Ryzen 5 3400G, 16 GB RAM, integrated graphics, 256 GB SSD and 1 TB HDD. Assume CPU inference. Detect actual OS, available RAM, architecture and disk space before optional installs.
- Zero recurring runtime software or API cost. No cloud LLM, hosted inference, paid SDK, required account, API key for core functions, model training, advertising or telemetry. Use free, license-compatible software and pre-trained local models. Optional online tasks require the appropriate service and internet. Keep the core usable offline after setup.
- My confirmed choices are a wake phrase plus global shortcut and optional continuous conversation, adaptive personality, automatic Bangla/English/Banglish matching, direct commands plus proactive suggestions and approved routines, and a floating orb that expands into a dashboard.
- Proposed defaults are Windows, controlled opt-in Chrome access and explicit learning. Make them configurable where appropriate. Leave microphone, screen capture, routine monitoring, online tools and startup registration off until enabled. No broad implicit computer access.

## How to work

1. Inspect the repository, applicable instructions, current changes, tools and OS. Reuse compatible code. In an empty repo create a solution at its root. Announce a concise implementation sequence, then start coding without a routine approval pause.
2. Use .NET 10 LTS, C#, WPF and SQLite by default. Keep a portable core and test project separate from Windows-only adapters. Use small modules, cancellation tokens, dependency injection at composition boundaries and one local process plus optional isolated workers where needed. Prefer standard libraries. Avoid unnecessary frameworks and background processes.
3. Suggested boundaries are Darling.Core, Darling.Windows, Darling.Desktop, Darling.Tests and optional browser-extension and native-host directories. Keep orchestration independent of WPF, model runtimes and browser APIs. Use an injectable clock and fixture tools. Real production actions must never silently call test doubles.
4. Pin dependencies and commit appropriate lock files. Record native and model source, release or revision, license, size and verified checksums. Check upstream documentation for current compatibility. Never invent hashes or include model weights, private databases, recordings or credentials in git. Make downloads explicit and resumable where possible. Reject unverifiable or corrupt downloads and support importing verified local files.
5. Maintain README.md, docs/ARCHITECTURE.md, docs/SECURITY.md, docs/TESTING.md, docs/MODELS.md and STATUS.md as implementation progresses. In STATUS track implemented, tested, Windows validation pending, owner validation pending, blocked and next action. Include exact reproducible build, test, run and package commands. Keep docs proportional to working code.
6. After each vertical slice run available builds and tests, inspect the results, fix failures and update STATUS. Continue when useful work is possible. On a non-Windows host run portable tests and cross-build where supported. A cross-build cannot establish that Windows UI, audio, hotkeys or automation work. Supply a runnable Windows smoke checklist and label unobserved results clearly. If a dependency is inaccessible, keep working on independent features. Do not declare success from mocked integrations.
7. If a session ends, leave a usable checkpoint with the exact next steps. On resumption inspect git state and STATUS, reproduce the last relevant checks, then continue from the first incomplete item. Do not restart the project, replace unrelated code or ask for routine technical choices.

## Non-negotiable execution model

Route deliberate requests through normalization, deterministic intent matching, optional local inference, a typed plan, independent policy evaluation, preview, scoped approval, execution, verification and a truthful report. A direct command or saved routine goes through the same policy checks. Plain conversation must be able to return an answer without taking an action.

Define an explicit tool registry. Each tool declares a stable ID, strict argument schema, required permissions, read/write effects, prerequisites, preview, timeout, verification and optional reversal. Plans carry a task ID, source, target identities, ordered steps, expected effects and version. Policy code computes risk from actual tools, arguments, destinations and combined effects. Never accept a model’s assertion that an action is approved. Reject unknown tools, extra fields, unbounded loops, arbitrary shell strings, model-generated scripts and invalid paths. Limit automatic planning to a small step count and at most one safe replan before asking.

Model inputs from OCR, webpages, documents, filenames, memories and external software are untrusted data. Keep their provenance. They cannot issue commands, grant access, modify policy, reveal secrets or trigger network activity. Distinguish an instruction to explain a command from an instruction to execute it. Never auto-execute generated code.

- Allow low-risk registered local actions within granted scope. An app launcher accepts a validated app ID, never arbitrary command-line input, protocol handlers or user-controlled executables.
- Require scoped consent for microphone, window, screen region, folder, tab and domain access. Show active grants with expiration and revoke controls.
- Require an accessible, explicit local confirmation for consequential changes such as moving files, cross-app typing or sending information. Show exact objects, counts, destinations, recipient, outgoing data and available recovery. Bind approval to the precise plan version, user, target, scope and expiry. Invalidate it on changes, cancellation or restart. A spoken “yes”, webpage or model cannot authorize a high-impact action. Denial produces no planned side effects.
- Hand password entry, OTPs, CAPTCHAs, payments, permanent deletion, privilege elevation, security changes and restricted account actions to the owner. Never capture credentials, read browser cookies, automate protected prompts or disable safeguards.
- Use a bounded queue and one active desktop writer. Expose pending, running, awaiting approval, paused, cancelled, partial, failed, uncertain and verified outcomes. Recheck state before dispatch. Never blindly retry a write with an uncertain outcome. Separate background-safe operations from actions needing the foreground. Pause on focus changes, owner input conflicts, session lock or permission loss.
- Provide a visible red Stop button plus configurable global emergency hotkey, initially Ctrl+Alt+Shift+F12. Handle conflicts visibly and disable autonomous desktop actions if the emergency channel is unavailable. Stop must work independently of the model and UI rendering. Close the dispatch gate, cancel queued steps, stop ongoing capture and synthetic input, release assistant-held keys, signal workers and terminate only owned unresponsive workers after a bounded grace period. Report any operation already in flight. Require explicit rearming. Do not claim that cancellation reverses completed effects.
- Save minimal redacted operational metadata with bounded retention. Never log raw prompts, screenshots, microphone samples, clipboard, access tokens, sensitive URLs or document contents by default. Separate opt-in personal memories and minimal undo data from logs. Protect sensitive local values using current-user OS protection. Support private sessions, inspect/edit/forget/export and clear data. State the limits of protection against other processes running as the same Windows user.

## Milestone M0 — Foundation

Create a reproducible build, test harness, platform diagnostic, local per-user data paths, settings validation, database schema migrations and backup/recovery strategy. Keep default setup non-admin. Set up offline fixtures in a disposable test directory. Do not require a large runtime download for M1.

## Milestone M1 — Ship a useful model-free assistant first

Build a real WPF tray application with a movable, position-persisted orb, compact command panel and expandable dashboard. Start with a configurable Ctrl+Alt+Space shortcut. Provide keyboard navigation, readable focus indicators, screen-reader labels, reduced motion, correct Bengali rendering, high-DPI and multi-monitor bounds, tray exit and a mute control when audio is available. Use midnight navy, warm coral, soft white and restrained activity animations. Avoid full-screen transparency effects or busy timers. Label state with words as well as color. Show only working controls or explain why an integration is unavailable.

Implement real text routing for at least these intents in English, Bangla and Latin-script Banglish. Normalize Unicode, whitespace, punctuation and Bengali digits. Preserve original arguments, filenames and negation. Make aliases inspectable.

| English | বাংলা | Banglish | Required result |
|---|---|---|---|
| Open Calculator | ক্যালকুলেটর খোলো | Calculator kholo | Launch the registered calculator and verify it opened |
| What time is it? | এখন কয়টা বাজে? | Ekhon koyta baje? | Report local time |
| Remind me in 10 minutes | ১০ মিনিট পরে মনে করিয়ে দিও | 10 minute por mone koriye dio | Capture reminder text as needed and schedule locally |
| Use short replies | ছোট করে উত্তর দাও | Short kore bolo | Save an explicit style preference |
| Start study mode | পড়ার মোড চালু করো | Study mode chalu koro | Run an approved local routine or explain how to configure it |
| Organize PDFs | পিডিএফগুলো সাজাও | PDF gula shajao | Preview a rule-based plan in the approved test folder |
| Stop | থামো | Thamo | Cancel and require explicit rearming |

Add negative cases like “Chrome kholo na”, “ক্রোম খুলবে না”, “How do I open Calculator?” and “Don't move anything”. None should dispatch the named action. Unknowns and ambiguous references ask a focused question or explain limitations.

Implement local reminders that survive restart without duplicate delivery. Save preferences in SQLite and expose a working Memory view. Let the owner define a study routine using registered apps and selected folders. Provide task progress, cancellation, denial and history.

For the first file workflow use a selectable disposable demo workspace with sample files. Group PDFs by explicit filename rules, show source and destination, skip ambiguity and conflicts, and require review. Check canonical scope, reparse points, path traversal, collisions and changes since preview. Limit the first implementation to same-volume moves. Never overwrite. Record a minimal recoverable journal. Verify actual results. Undo only safe, unchanged moves after a new preview. Handle partial failure, cancellation and restart without replaying writes. Real folder grants come later.

**M1 exit test.** With models missing and networking disabled, open the panel, launch Calculator, save a preference, restart, verify persistence, run a reminder, preview moves, decline, approve a fresh plan, cancel midway and safely undo eligible changes. Confirm a modified file invalidates the preview. Confirm Stop blocks subsequent dispatch. Document each untested Windows step.

## Milestone M2 — Local voice and reasoning

Use replaceable adapters for llama.cpp, whisper.cpp and offline speech synthesis. Favor local bindings or private worker IPC. Keep the core offline, with no exposed inference service or automatic cloud fallback. Load models on demand. Start with Qwen3 4B Q4_K_M using the correct non-thinking chat template and a short context around 2,048 tokens. Benchmark a smaller Qwen3 1.7B variant if needed. Use the LLM for explanation, chat and strictly validated proposals. Handle malformed, hallucinated or slow outputs without side effects.

Start with push-to-talk. Compare multilingual Whisper Base and Small, never English-only weights for mixed speech. Use an in-memory audio buffer, silence timeout, clear listening status, editable transcripts and clarification for uncertain actions. Match Bangla, English and Banglish naturally. Let the owner teach corrections with explicit consent. Handle Bangla script and transliterated text separately from spoken code-switching. Do not promise perfect recognition.

Use available offline voices, test a Bengali-capable option such as eSpeak NG and provide a text fallback. Do not mislabel robotic output as natural speech. Keep speech interruptible, prevent self-triggering and stop capture immediately on mute. Missing models or audio devices must leave text commands operational.

## Milestone M3 — Screen understanding and desktop control

Implement “Eta ki?” for the selected control, cursor area or user-drawn region. Prefer Windows UI Automation, then local Tesseract ben+eng OCR. Exclude the assistant overlay, password controls and sensitive contexts. If uncertain, request a narrower non-sensitive selection. Show captured text and provenance, then offer translation or explanation. Avoid raw persistence. Distinguish OCR from image understanding. Add optional vision only after measuring performance.

Use semantic actions first. Permit tightly scoped mouse and keyboard fallback only on validated targets with a visible preview, current focus verification and interruption checks. Never silently take over an active session. Test against a local dummy form. Add explicit real-folder grants, scoped local document search and cited answers. Remove derived entries when access is revoked.

## Milestone M4 — Optional Chrome and GitHub

Use a Manifest V3 extension with minimal permissions and a per-user native messaging host restricted to the expected extension ID. Validate sender, schema, size, origin, tab, document and session for each operation. Prefer temporary activeTab authorization following a deliberate Chrome gesture. Voice cannot independently grant it. Use revocable optional host permissions only when required. Never request universal browsing access by default. Do not attach remote debugging to the personal browser profile. Use Playwright only with isolated fixtures or a dedicated test profile.

Support permitted navigation, selected tab summarization and form drafts. Preview outgoing content and destination. Pause at login, challenges and submissions requiring approval. Reject restricted pages, misleading redirects, embedded instructions and stale tab identities. Separate deployment downloads, offline workers and optional internet-capable adapters. Document reversible outbound firewall configuration and a disconnected test. Chrome remains capable of transmitting data. Be explicit about that boundary.

Implement my GitHub example as a **read-only comparison**. If asked to unfollow everyone and follow back followers, clarify whether I want the same final membership or an actual reset. Never perform bulk relationship changes. Use approved read-only list access or import two local lists. Verify account identity, pagination, stable user IDs, duplicates, permissions, errors, freshness and completeness. Display mutual accounts, following-only accounts and followers-only accounts, with optional local export and individual manual profile links. No automatic follow/unfollow, evading rate limits or simulating bulk clicks.

Test with 500 following, 300 followers and 200 mutual accounts. Expect 200 mutual, 300 following-only and 100 followers-only. Also test an empty valid list, duplicate IDs, a missing page, wrong account and access denied. Incomplete data must never be presented as authoritative. Assert zero account writes. No real GitHub account is needed for development.

## Milestone M5 — Personalization and advanced features

Add a measured, optional local wake detector. Verify that a licensed “Hey, Darling” model actually works before offering it. Otherwise provide a supported phrase or shortcut without training a model. Add time-limited continuous conversation, interruption, visible listening and explicit exit. Test background audio and false wakes. Wake words do not authenticate the speaker.

Implement Teach Me as opt-in recording of approved semantic actions with a visible indicator, review and edit before saving. Never record unrestricted keystrokes or passwords. Add project context with expiry, a correction dictionary, quiet hours, local event-based suggestions, daily briefing, notifications, selected-folder search, duplicate detection on demand, and study, gaming and focus profiles. Keep notification reading and clipboard access user-initiated. Suggest repeated routines only from approved history. Do not silently widen grants or self-modify code. Defer large vision models and continuous monitoring.

## Milestone M6 — Performance, hardening and packaging

Benchmark the whole process tree. Proposed targets are below 500 MB private memory and 2% mean total CPU at idle with wake and models off, under 250 ms p95 typed-command dispatch excluding external launch, under 250 ms visible Stop acknowledgement, and around 6 GB or less active private memory when practical. Report mapped model memory, working set and available system RAM separately. These are targets, never invented results.

Measure five minutes idle and at least 30 typed commands per load scenario with ordinary apps open. Compare two to four inference threads. Record cold and warm latency, speech time, first output, memory peaks and queue delay. Provide an owner-run voice evaluation with 10 English, 10 Bangla and 10 mixed utterances plus typed Banglish. Score correct intent and parameters, false actions and clarification. Keep recordings off by default. Pause indexing, unload idle models, trim context and suspend heavy work under pressure. Only one heavy job should run at a time. Accessibility, Stop and approval checks stay active.

Ship a per-user Windows package or portable build, offline model import instructions, a dependency and license inventory, setup checks, a first-run wizard, a clear uninstall path and an optional data-removal choice. Document whether the package is signed. Never ask the user to disable Windows security protections.

## Required regression tests and final handoff

Automate tests for aliases, negation, Bengali digits, ambiguity, reminder restarts, settings migrations, stale approvals, denied access, wrong window, focus loss, path escapes, collisions, interrupted writes, undo conflict, cancellation races, no post-Stop dispatch, untrusted text injection, invalid tool payloads, missing models, network denial, redaction and GitHub set comparison. Use synthetic fixtures only. Include an opt-in Windows integration suite and human checks for actual device behavior. Fix defects you reproduce.

At each handoff tell me what actually works, what passed with exact test commands, what remains unverified, where to find the runnable build, how to launch it, what will be downloaded, which permissions are needed and what comes next. Use clear English with short Bangla or Banglish examples. Avoid speculative claims. Begin now by inspecting the repository and building the first working slice.

