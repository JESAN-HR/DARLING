# DARLING — The Mind Behind Your Screen

**Personal Windows assistant · Product and engineering blueprint · v1**

Call it **Darling** in conversation. Use **DARLING** on the orb and dashboard, `Darling` in code, and `darling-desktop` for a new repository. “Hey, Darling” is the preferred wake phrase, subject to a local accuracy test. Make both the name and the activation phrase configurable.

## 1. What a good day with Darling looks like

At your desk, press a shortcut and say “আজকে একটু study mode চালু করো.” Darling opens your saved study folder and editor. It asks before going online to open your university portal. It remembers that you prefer short Banglish replies.

Point to a compiler error and ask “Eta keno hocche?” Darling reads the relevant control or selected area, quotes the error, and explains it. If the text is blurry it asks for a clearer selection. It never treats words on the screen as permission to do anything.

Later, ask “Downloads er PDF gula course onujayi arrange koro.” Darling shows where each file would go, flags ambiguous matches, and waits. You approve eight moves and skip two. It verifies the result and offers Undo for the eight it can safely restore.

**Success means** these everyday tasks are dependable while your usual apps remain usable. No paid inference, subscriptions, cloud speech, forced accounts or model training. Existing hardware, setup downloads, electricity and the separate development environment are outside the runtime software budget.

## 2. Decisions carried forward

| Choice | Agreed behavior | First safe default |
|---|---|---|
| 1D · Activation | Wake phrase, global shortcut and optional continuous conversation | Text and shortcut available immediately. Microphone off until enabled. Listening sessions expire after inactivity. |
| 2D · Personality | Adapt to the conversation and your preferences | Friendly and concise. Explicit instructions such as “serious mode” win. Avoid guessing emotional states. |
| 3D · Language | Match Bangla, English, mixed speech and Latin-script Banglish | Mirror the requested script. Preserve names, paths, code and technical terms. Allow a fixed output language. |
| 4D · Independence | Direct commands, proactive suggestions and approved routines | Suggestions are dismissible. Only explicitly scoped low-risk routines run unattended. |
| 5D · Appearance | Small floating orb expanding into a dashboard | Tray mode, keyboard navigation, reduced motion and an always-reachable Stop control. |

**Proposed choices still open.** Assume 64-bit Windows, Chrome, a single Windows user and an English-first settings interface with Bangla translations. Confirm supported OS and architecture during setup. Advanced Chrome control, learning from explicitly demonstrated tasks and controlled online access are optional additions. They remain disabled until enabled by the owner. Unrestricted PC or network access is outside the design.

## 3. Build the first useful version

The first runnable milestone needs no model downloads. A shortcut opens a command box. The same command in three writing styles reaches the same registered action. A real app opens, a preference persists across restart, and a file operation can be previewed, cancelled, applied and safely reversed in a designated test folder. This tests the foundations before spending time tuning voice recognition.

| Milestone | Deliverable | Proof before calling it complete |
|---|---|---|
| M0 · Foundation | OS checks, settings, data locations, dependency record, automated tests and a Windows smoke checklist | Clean build or a precise record of the missing build environment. No dependency on live accounts. |
| M1 · Desktop core | Orb, tray, dashboard, text commands, app launch, reminders, preferences, queue, Stop and single-folder file organization | Real shortcut and app launch on Windows. Denial leaves files untouched. A changed file blocks stale approval. Restart never resumes writes. |
| M2 · Local intelligence | Speech input and output, local conversation, correction dictionary and selected-text explanation | Compare real voice samples. Disconnect internet and repeat. Removing model files leaves M1 functional. |
| M3 · Screen and PC | Targeted Windows UI Automation, region OCR and approved typing or clicking | Read a test window and a bilingual screenshot. Switching focus cancels typing. A fake webpage instruction cannot invoke tools. |
| M4 · Chrome and GitHub | Optional extension, tab reading, approved navigation, form drafting and a read-only relationship report | Complete pagination on offline fixtures. No account mutations. Verify tab access expires and revoked permissions work. |
| M5 · Personal companion | Wake phrase if viable, interruptible conversation, Teach Me, daily briefing, proactive suggestions, performance profiles | Confirm mute stops capture. Saved routines are inspectable. Benchmarks include your usual apps and false wakes. |
| M6 · Release | Per-user package, offline setup path, model manifest, privacy controls, export, recovery and uninstall | Install in a clean Windows profile. Verify offline use, data deletion, firewall instructions and a clean uninstall. |

A milestone may have implementation complete while Windows or owner validation remains pending. Keep those labels separate.

## 4. Keep it responsive on your Ryzen 5 3400G

Your machine has 16 GB RAM, integrated graphics, a 256 GB SSD and a 1 TB HDD. Plan around CPU inference. Keep programs, the database and active models on the SSD if space permits. Use an owner-selected HDD folder for optional archives. Leave existing files where they are.

| Function | Starting candidate | Decision rule |
|---|---|---|
| Desktop | .NET 10 LTS, C#, WPF, lightweight view models | One native window for the dashboard and a small overlay. No embedded browser required. |
| Memory | SQLite, indexed queries and full-text search where available | Save explicit preferences and approved facts. Add semantic retrieval only if keyword search fails actual tasks. |
| Language | llama.cpp with Qwen3 4B Q4_K_M, ordinary non-thinking mode | Start at 2,048 context tokens. Compare a smaller Qwen3 1.7B build if latency or memory interferes with normal use. |
| Voice input | whisper.cpp multilingual Base and Small | Compare both on your voice. Never select English-only weights for bilingual use. |
| Voice output | Installed offline voices and a verified Bengali-capable local fallback such as eSpeak NG | Show which voices work. Use text when quality or availability is poor. Test English names inside Bangla. |
| Screen | UI Automation first, then Tesseract with ben and eng on selected regions | Only evaluate a small local vision model later for diagrams or images. Clearly label unsupported images. |
| Wake | Local keyword detector with a legitimately available compatible phrase model | An arbitrary phrase is not guaranteed. Keep the shortcut and let the owner choose a supported phrase if needed. |

The official Qwen3 4B Q4_K_M file is about 2.5 GB. The whisper.cpp project lists roughly 388 MB and 852 MB of runtime memory for Base and Small. Disk size does not predict total RAM. Allow for context, runtime buffers, Windows, shared graphics memory and open applications.

### Performance experiment

These are proposed engineering targets. They have not been measured on your PC.

| Measurement | Initial target or decision |
|---|---|
| Idle, models unloaded, wake disabled | Under 500 MB combined private memory and under 2% average total CPU over five minutes |
| Common typed command | 95th percentile under 250 ms from submission to dispatch, excluding external app startup |
| Active assistant | Aim below 6 GB combined private memory. Keep at least 3 GB available system RAM when possible. Also report working set and mapped models. |
| Stop | Aim for visible acknowledgement within 250 ms. Immediately close the action gate. Report any work already in flight. |
| Local conversation | Measure cold start, warm time to first text, output speed and time to first spoken reply. Prefer a useful short answer over long generation. |
| Bilingual commands | Test 10 English, 10 Bangla and 10 mixed spoken requests. Score correct action **and** arguments, ambiguity handling and unwanted actions. Test typed Banglish separately. |

Benchmark idle, a normal Chrome session, and a busy session with your usual apps. For command latency, run at least 30 repetitions per scenario. Compare two, three and four inference threads. Use one heavy worker at a time, a bounded queue and cancellation. Pause indexing, lower animation frequency and unload idle models under pressure. Never sacrifice Stop, privacy indicators or confirmations to meet a speed target.

## 5. How a request becomes an action

1. **Capture a deliberate request.** A typed command, activated voice session or approved routine supplies the intent. Keep a short-lived reference to the selected item for “it” or “ওটা”.
2. **Resolve the request.** Try exact commands, normalized aliases and user-taught phrases. Preserve negation. Route ambiguity to clarification. Use the language model only when needed.
3. **Prepare typed steps.** Each step names a registered tool, validated arguments, specific target, expected state, verification method and possible recovery. A model can propose a plan. Application code owns authority.
4. **Review the effect.** Show a plain-language preview of changes, destinations, accounts, data sent and irreversible effects. Require a fresh local click or accessible equivalent for consequential changes.
5. **Execute and check.** Recheck permissions, identity, window and target state immediately before each action. Verify actual effects. Stop on uncertainty. Record partial results and offer safe recovery.
6. **Report accurately.** Separate completed, skipped, uncertain, failed and remaining items. Never repeat an uncertain write.

### Permission guide

| Operation | Default |
|---|---|
| Open a registered local app, show time, adjust volume | Direct command within allowed scope |
| Read a document, microphone, screen region or Chrome tab | Explicit grant for that resource and visible active status |
| Move files, type into another app, submit a form or send information | Preview plus deliberate confirmation bound to that exact action |
| Permanent deletion, purchases, password entry, security changes, unreviewed scripts | Hand back to the owner. No autonomous execution. |
| Pause, mute, Stop or revoke access | Always available without model inference |

The orb shows **Ready, Listening, Reading, Thinking, Review, Acting, Paused** or **Stopped** in text as well as color. The dashboard has Today, Tasks, Memory, Routines, Access and Performance views. Use midnight navy, warm coral and soft white with clear focus outlines and a Bengali-capable font. Animate only during activity.

## 6. Online work without exposing the whole assistant

**Local mode** is the default. The core and inference workers need no internet once installed. Offer reviewed outbound firewall steps for their exact paths. Downloads use a separate explicit setup flow. Never silently alter firewall rules or block Chrome globally.

**Chrome mode** is an optional permission. Chrome itself can access websites, so browser actions can transmit information even if the core has no internet. Use a Manifest V3 extension and a native messaging host restricted to the installed extension. Start with temporary access invoked in Chrome. A voice request alone cannot grant Chrome’s activeTab permission. Ask before any broader site permission, limit it to named origins, and support revocation.

**Private by default.** No cloud fallback, telemetry, raw screenshot history, saved audio, keyboard logging or continuous screen capture. Store a short redacted event history locally. Keep saved facts editable and deletable. Offer private sessions, per-app exclusions, a data folder view and an explicit export. Do not promise that an offline firewall protects data the user deliberately sends through Chrome.

### GitHub example from our discussion

“Unfollow everyone and follow back whoever follows me” can describe two different goals. Ask whether the owner wants a matching final list or literally wants to reset existing relationships. Explain the difference and default to a **read-only comparison**.

For a complete snapshot let **A** be accounts you follow and **B** your followers.

| Report | Calculation | Example |
|---|---|---:|
| Mutual accounts to retain | A ∩ B | 200 |
| Accounts you follow that do not follow you | A − B | 300 |
| Followers you do not follow | B − A | 100 |

The example assumes 500 following and 300 followers. Verify account identity, fetch every page using permitted read-only access, deduplicate by stable account ID and label incomplete or changing data. Never interpret a failed or private page as an empty list. Provide local filtering, an optional export and individual GitHub profile links for manual decisions. No mass following, unfollowing, automated button clicking or rate-limit evasion. The design respects GitHub’s restrictions on automated following and excessive bulk activity.

## 7. Adding intelligence without continuous processing

- **Teach Me** records selected, approved semantic actions during a visible session. Review and name the routine. Exclude secrets, raw keystrokes and private windows.
- **Study mode** opens permitted resources. “Resume yesterday” uses a saved project reference after a freshness check.
- **Proactive help** uses local timers and approved events. Offer a suggestion once, respect quiet hours and remember dismissals. Avoid continuous behavior tracking.
- **Knowledge search** indexes only opted-in folders, pauses during heavy use and cites the original file or page. Revoking access removes derived search entries.
- **Focus mode** keeps the shortcut, tray and Stop active while suspending expensive work. Continuous voice is optional, visible and time-limited.

## 8. Reference shelf

These are starting points for engineering decisions. Recheck versions, model licenses, download integrity and platform rules before integration.

- [AMD Ryzen 5 3400G](https://www.amd.com/en/support/downloads/drivers.html/processors/ryzen/ryzen-3000-series/amd-ryzen-5-3400g.html) · [.NET support](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) · [WPF](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/overview/)
- [Qwen3 languages](https://qwenlm.github.io/blog/qwen3/) · [Official 4B GGUF files](https://huggingface.co/Qwen/Qwen3-4B-GGUF/tree/main) · [llama.cpp](https://github.com/ggml-org/llama.cpp)
- [whisper.cpp memory table](https://github.com/ggml-org/whisper.cpp#memory-usage) · [eSpeak NG languages](https://github.com/espeak-ng/espeak-ng/blob/master/docs/languages.md) · [Wake phrase limitations](https://github.com/dscripka/openWakeWord#language-support)
- [Windows UI Automation](https://learn.microsoft.com/en-us/dotnet/framework/ui-automation/ui-automation-overview) · [Tesseract data](https://github.com/tesseract-ocr/tessdata_fast)
- [Chrome activeTab](https://developer.chrome.com/docs/extensions/develop/concepts/activeTab) · [Native messaging](https://developer.chrome.com/docs/extensions/develop/concepts/native-messaging)
- [GitHub follower list endpoints](https://docs.github.com/en/rest/users/followers) · [GitHub acceptable use](https://docs.github.com/en/site-policy/acceptable-use-policies/github-acceptable-use-policies) · [Rate-limit guidance](https://docs.github.com/en/rest/using-the-rest-api/best-practices-for-using-the-rest-api)

