# DARLING — Why we paused

**Project paused · Experimental Windows prototype · 2 January 2027**

We wanted to say **“Hey Darling”** and have a conversation with someone who could see what we were working on and help us finish it. We built a local assistant that can answer questions, launch registered apps and inspect a shared window. **We paused because those abilities still fail to work together reliably in everyday use.**

This is a snapshot of the last development build. [STATUS.md](STATUS.md) records the tests and earlier failures. The [blueprint](DARLING-Blueprint.md) describes the intended product.

## What we imagined

> “Hey Darling, open YouTube, find a beginner Python tutorial and tell me which one you'd pick.”
>
> “Why that one? Show me where to click. Actually, find a shorter one.”

One wake phrase would start the conversation. DARLING would understand English, Bangla or Banglish, remember the goal, inspect the results, point to a relevant choice and adapt when interrupted. She would ask before consequential actions and verify what happened. The goal was a warm, natural voice and a private, CPU-first assistant without subscriptions, running within a 5 GB portable folder.

**Where the example breaks today:** DARLING can request an approved YouTube homepage. A page interaction needs a separate share. She cannot reliably search, compare the videos, explain a choice using current page evidence and carry “a shorter one” through to a verified result. Opening the browser is only the first step.

## What we built and where it falls short

| Area | Working parts in the last build | Remaining limits |
| --- | --- | --- |
| Desktop | Windows x64 WPF dashboard, floating heart, tray, adjustable glass, shortcuts, Mute and emergency Stop | Windows only. Physical shortcuts, lock recovery, accessibility and mixed-DPI behavior need wider testing. Closing the dashboard can leave the tray app running. |
| Hearing | Local wake detector, Whisper Base, one-shot Talk and automatic submission after a pause | Opt-in hands-free sessions expire after 30 minutes. The mic closes while thinking or speaking. You cannot interrupt by voice then. Real-room wake accuracy, accents, noise and mixed-language speech remain unverified. TinyASR was researched only. |
| Conversation | Local Qwen3 models, two recent exchanges for context, direct greetings and status replies | The model can misunderstand, repeat or invent answers. Spoken chat normally reads only the opening sentence or up to 160 characters. No durable conversational understanding or automatic recall of past sessions. |
| Voice and personality | Two Kokoro English voice mixes, adjustable speech settings, nicknames, pronunciation rules and five personality modes | Bengali and synthetic whisper use eSpeak NG and can sound robotic. Banglish pronunciation relies on limited rules. Tone comes from templates and prompts. Natural emotion, neural Bengali and owner acceptance remain open. |
| App launching | Searches registered Windows apps on each request. Synthetic tests brought Chrome and Brave to the foreground. | Newly registered apps can appear without code changes. Portable programs, ambiguous names, unsupported shortcuts and restricted tools can fail. Windows accepting a launch request does not prove the correct window opened. |
| Screen | Refreshes accessibility labels in one shared foreground window. Optional pointer OCR reads English and Bengali. SmolVLM answers an English question about one image. | Five-minute window grant. Visual questions require separate permission and a fresh request. No continuous video understanding or visual memory across turns. Small text, overlays, editors, complex interfaces and focus changes can defeat capture. |
| Control | Can highlight selected controls, scroll, invoke supported controls and prepare reviewed drafts in empty fields | Depends on accessible, uniquely identifiable targets. No general mouse or keyboard control across arbitrary software. Real cross-process clicking and typing need more testing. A highlight does not move the mouse. |
| Browser | Approved HTTPS homepages and an optional Chrome extension for one explicitly shared public document | No general browsing agent. Sharing can end on navigation or focus changes. Links and search drafts require review. No arbitrary buttons, automatic submission or verified completion across sites. Live page operations remain partially tested. |
| Memory and routines | Local settings, reminders, study selections, corrections, quiet hours, scoped search, demo file moves with review and limited undo | No general long-term personal memory, Teach Me recording, project history, duplicate finder or broad proactive assistance. File organization remains limited to a demo workspace. Relationship comparisons use supplied JSON and cannot change accounts. |

## Why it still feels unreliable

1. **Hearing the words and completing the request are separate problems.** In actual use, the “Heard” line sometimes showed the right words, yet DARLING answered “I'm here” or repeated the request. A correct transcript can still miss a command pattern, lack permission or fail to resolve a target. App launches later improved. The exact cause of each earlier failure is unknown because raw conversations were not logged.
2. **The conversation model cannot coordinate the desktop.** A rule-based router selects supported actions. Qwen replies cannot invoke tools. Screen observations stay separate from normal chat. There is no general loop that remembers a goal, observes the current state, proposes the next permitted step, checks the outcome and recovers from a mistake.
3. **A fast reply can be wrong.** Quick answered that three apples remained after eating one of three. The larger models answered correctly in that trial. Longer requests and requests with digits now use the standard model. Short questions can still require substantial reasoning.
4. **The delay breaks conversation.** Recognition, model inference and speech generation add up. During that wait, a spoken correction can be missed. The echo filter removes exact leading repeats or asks for clarification. It cannot catch every paraphrase, and the original reported failure was never reproduced end to end.
5. **The tests were narrower than the promise.** A colored circle is much easier than a changing website. Synthetic English speech omits room acoustics and the owner's pronunciation. Passing these tests establishes individual capabilities, with everyday reliability still unresolved.

## What the measurements actually show

| Recorded test | Observed result | What it excludes |
| --- | --- | --- |
| Qwen3 0.6B / 1.7B / 4B | 1.95–2.28 s / 5.56–6.59 s / 9.26–21.54 s | Speech input and output. Only three prompts per model. |
| Hands-free geography question | 11.00 s to first generated audio in one run | Physical recording and speaker playback |
| SmolVLM foreground test | Red in 5.87 s, blue in 5.65 s, both correct | Transcription, speech generation and complex app navigation |
| Portable folder with installed packs | 4,944,757,172 bytes, about 55 MB below the decimal 5 GB limit | Source, setup caches, build tools and runtime installation |

The last Release build passed all 21 portable test groups, default Windows checks, published chat smoke test and synthetic hands-free, OCR and vision tests. Earlier live microphone checks timed out or missed the combined command. The visual test initially lost focus before a successful foreground run. Speech synthesis produced non-silent audio in memory. These results do not establish microphone reliability, voice quality or performance under normal multitasking.

The original target was a Ryzen 5 3400G, 16 GB RAM and integrated Vega 11. This is a design target. There is no certified minimum specification or final whole-process benchmark under sustained load.

## Boundaries worth keeping

- Wake words cannot identify the speaker. Anyone nearby can use active voice grants or overhear replies. Sensitive-content filters can miss private information. Avoid sharing confidential windows.
- Keep microphone, window, browser and action permissions separate. Retain review for consequential changes, explicit revocation and emergency Stop. A model or an instruction inside a webpage must never grant permission. Stop cannot undo an action already dispatched.
- Core models run locally after setup. Downloads and websites need a network. Other apps can sync drafts or send data. A fully disconnected clean-machine test is pending.

## What could make DARLING worth resuming

| Priority | Change | Evidence to require before moving on |
| --- | --- | --- |
| 1 | Trace each turn through wake detection, transcription, intent, permission, target lookup, execution and reply. Keep diagnostics opt-in and redact content. | Reproduce the original Chrome, Brave and echo failures or identify exactly which stage failed. Track correct actions, false actions and time to first audio. |
| 2 | Compare TinyASR Bengali with Whisper on the same owner-approved samples. Evaluate chat models separately. | Test 10 English, 10 Bangla and 10 mixed requests, including app names and negation. Score intent and arguments as well as transcription. |
| 3 | Connect approved screen observations to a short-lived conversation. Distinguish visible evidence from guesses and invalidate stale observations. | Answer “What is this?” and “What changed?” in a real non-sensitive app. Stop using its contents immediately after revocation. |
| 4 | Add bounded planning over the existing typed tools, with independent policy checks and result verification. | Complete the tutorial example on a controlled page, handle a changed goal and stop safely when the target disappears. Never retry an uncertain write blindly. |
| 5 | Reduce waiting and improve speech. Compare warm workers, shorter answers and alternative voice packs within the size and RAM budget. | Measure real microphone-to-speaker latency, interruption, voice preference, idle CPU and peak process-tree memory under load. Replace redundant packs before adding larger ones. |

**The first milestone on return should be one dependable everyday workflow.** Start with “Hey Darling, open Brave,” verify the right window, ask a question about that window, then change the request. Record where the interaction breaks before adding more features.

## Leaving the project paused

To end local use, select **Mute**, **Disconnect all** and **Exit** from the tray. The optional Chrome extension and per-user host remain installed until removed separately. See [Chrome removal](docs/CHROME.md#disconnect-and-uninstall) and [local data and recovery](docs/SECURITY.md#restore-and-uninstall). Pausing development does not erase local settings.

The Git repository excludes the published application, model weights and setup caches. A fresh checkout needs the [build and pack setup](README.md#09--getting-started). The Windows build is unsigned and requires .NET 10 Desktop x64. Clean installation, removal and distribution checks are pending. No project license has been declared. Review [third-party terms](docs/MODELS.md) before distributing binaries.

[Test procedures](docs/TESTING.md) · [Local models](docs/LOCAL-AI.md) · [Voice](docs/VOICE.md) · [Vision](docs/VISION.md) · [Desktop controls](docs/DESKTOP-GUIDE.md) · [Architecture](docs/ARCHITECTURE.md)
