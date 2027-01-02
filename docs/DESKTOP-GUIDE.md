# Voice and desktop guidance

DARLING runs on the Windows desktop. [OpenAI's Skydive introduction](https://openai.com/index/meet-skydive/), [feature guide](https://learn.chatgpt.com/docs/features/skydive) and [help article](https://help.openai.com/en/articles/20001745-using-skydive-on-mac-and-windows) describe the reference experience. DARLING has its own local controls and models. It has no connection to the Skydive service.

## Floating controls

Drag the heart to reposition the floating bar. Click it for the dashboard, use the keyboard icon for compact input or use the microphone for a single Talk request. During active audio, the microphone becomes Mute. The red Stop button halts dispatch until you rearm. Glass opacity remains adjustable from the main panel.

## Start with voice

1. In **Today**, choose **Voice + apps**. For a conversation without app access use **Hands-free**. You can change the app permission during listening. Other voices nearby can issue commands.
2. At **Mic on**, say “Hey Darling, open Paint” in one breath. Alternatively say “Hey Darling”, wait for the greeting and then ask. Follow up after each answer. **Go to sleep** returns to wake monitoring. **Stop listening** ends the session during a listening turn.
3. For a single request, choose **Talk · 12s**. Pause to submit. Both modes automatically send questions. A Talk app grant lasts one turn. Hands-free lasts up to 30 minutes. The microphone closes during speech and inference.
4. **Mute** ends speech and listening. **Disconnect all** on Desktop ends sharing and website permissions. **Ctrl+Alt+Shift+F11** stops dispatch until Rearm by default.

For listed Chrome sites, edit the homepage list and choose **Voice + apps + Chrome** instead of **Voice + apps**. Try “Hey Darling, open Chrome and go to YouTube.” The session grants anyone nearby access to launch apps and open those sites. [Page interaction](CHROME.md) requires a separate share.

## Search and open

At **Mic on**, look for **App launches on** in Today. If it says listening only, enable **Allow app launches** for this session. Try “Hey Darling, open Brave browser.” If you hear “I'm here,” wait for **Listening** and say just “Open Brave.” The same applies if the panel asks you to repeat the request. Wait for **Listening** between turns. Speech during playback is not recorded.

**Heard** shows the words DARLING processed. If the name is wrong, set a short, distinct app nickname in Desktop. If the name is correct but Windows cannot match it, check **Refresh installed apps**. For desktop shortcuts that expose a target executable, DARLING checks whether the matching process came to the foreground. A handoff without confirmation means you should check the taskbar before repeating the request. Packaged apps may not expose a target path.

| Try saying or typing | What happens |
| --- | --- |
| “Open Chrome browser” or “Chrome kholo” | Requests Google Chrome through the Windows Applications folder. No profile contents are read. |
| “Launch Spotify” or “Start VS Code” | Searches Windows for the registered app name. Exact matches take priority. A unique whole-word match also works. If several match, repeat “open” with the full name. |
| “Go to YouTube” or “Visit example dot com” | Outside a listed Chrome session, shows the HTTPS home page in Desktop for approval. The exact host is allowed for ten minutes. The default browser handles network traffic and redirects. |
| “Show me voice settings” | Opens the page, scrolls to the relevant control and draws a pink pointer. “What does that do?” repeats the guidance. |

Windows must list the app. The catalog is searched on each request. Try “Open Chrome browser, then open Calculator” for two ordered requests. “Open GitHub app” selects app search even for a known site. Use **Desktop → Refresh installed apps**, select a name, enter an easy nickname and choose **Use nickname this session**. Say “Open blue bird” if you registered “blue bird”. Disconnect all clears this mapping. Use **Heard** in Today to check the transcript. Portable apps, unsupported punctuation, administrative tools and unregistered shortcuts may not resolve. DARLING sends no user-supplied arguments to executables. An activation request cannot guarantee the app opened. Websites must be explicit public-style ASCII domain names or a recognized site shortcut. Paths, queries, IP literals, non-HTTPS schemes and account operations are unsupported. DARLING cannot verify page load.

## Share one window

On **Desktop**, choose a non-sensitive window for five minutes. Use hands-free and put the shared window in front. Windows UI Automation samples the relevant control about every 750 ms. The panel shows the current excerpt while DARLING is alongside the foreground window. Switching away pauses reads. The live feed stays out of the chat model. With [pointer OCR](VISION.md) enabled, you can explicitly send a single reviewed label to local Qwen using **Explain locally**.

- **Calculator** · Use one Standard Calculator. Enable keys before sharing if desired. Try “What’s on my screen?”, “Show me the plus button”, “What does that do?” and “Click seven”. The pointer does not move the mouse. Button invocation uses accessible control IDs. A display that does not visibly change produces an uncertain result. Avoid repeating the operation blindly.
- **Notepad** · Use one non-sensitive document. Focus the editor and ask “Read my screen” for up to 180 characters. For insertion, use a new empty editor and say “Type hello world”. Review the exact text, approve it, then return focus to the same editor within ten seconds. DARLING checks emptiness, inserts once and reads back the result. It does not press Enter or save. Notepad can preserve unsaved tabs independently.
- **Other desktop apps** · Choose controls if desired, click **Pick another app · 4s**, and switch to the target within four seconds. Check the process name before choosing **Confirm window**. Return to the same app. Try “Read my screen”, “Point to Library”, “Scroll down” or “Click Library”. Use exact visible labels. Clicks and drafts require a one-time review and a return to the same window within ten seconds. Approval ends the voice session. An app can autosave or sync drafts.
- **Limits** · This uses a bounded accessibility tree. Unsupported, duplicate, hidden or protected controls may fail. For text drawn into pixels, try [Read near my pointer](VISION.md). No general object recognition, arbitrary mouse coordinates, system-wide keystrokes or speech interruption during playback. Use **Cancel** or **Stop** during a reply. Sensitive filtering is imperfect. Avoid private apps, elevated prompts and sensitive content. For supported website interactions see [Chrome setup](CHROME.md).

See [privacy and recovery](SECURITY.md), [pack setup](LOCAL-AI.md) and [validation limits](../STATUS.md).
