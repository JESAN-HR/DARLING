# Darling’s voice

Open Voice to preview unsaved settings. Choose English, বাংলা or Banglish for the sample. **Test Darling's Voice** uses the draft controls, whereas **Read last reply** uses your saved personality. Use Save voice and Save personality independently. To exit Silent mode, save another personality. Auto-read is opt-in for supported local commands, greetings and microphone status replies. The Chat page has an independent switch for reading generated replies during this session. See [Talk and local chat](LOCAL-AI.md) for input and conversation. It excludes reminders' contents, file reviews, imported lists, document excerpts and errors. Mute interrupts the current utterance. Focus pauses speech and Stop closes the whole action gate. Select Text only or Silent to stay quiet.

**Quick chat** uses Qwen3 0.6B when available for short English and Latin-script Auto voice turns. It preserves your saved speech engine. Choose **Darling** or **Velvet** in Voice and save to hear neural English. Disable synthetic whisper for the neural voice. Talk submits after a pause.

**Hands-free** on Today speaks the greeting and follow-ups automatically during the granted session. Wait for “Mic on” before saying “Hey Darling, open Paint” with app launches enabled. You can also pause after “Hey Darling” and wait for the greeting. The microphone closes during playback. Use Mute to interrupt and end the session. Lightweight is faster than the neural voice on the test PC. See [setup and commands](LOCAL-AI.md).

## What you hear

- **Darling** and **Velvet** use two original mixes of generic female Kokoro styles. The Heart/Sarah ratios are 72/28 and 29/71. No recordings, voice imitation, speaker identification or training. The desired adult sound, warmth and emotional quality require listening tests.
- Neural English uses three CPU threads on demand. Startup can take several seconds and gaps between sentences are possible. If less than about 3.7 GiB is available, select Lightweight or text. During hands-free, the app can keep a neural worker between replies for up to 45 seconds while memory permits. Mute ends the session. Default voice cues can play directly from verified audio in the installed pack, including one-shot “Yes, I heard you.” Changed pronunciation or voice settings use synthesis.
- **Lightweight** uses eSpeak NG. Bengali script uses this synthetic fallback, including in mixed phrases. A small Banglish word list handles selected romanized words. Unrecognized Latin words retain English pronunciation. Add a spoken spelling such as “Shona” → “সোনা”. A rule changes speech only. Language corrections on the other page suggest editable commands.
- **Synthetic whisper** uses eSpeak NG’s whisperf variant in both languages. It is audible and robotic. It is unsuitable for secrets. No neural Bengali, neural whisper, emotion detection or trained style transfer is provided.
- **Zira** uses an installed Windows English voice if available. Windows rate and pitch are approximate. Expressiveness and whisper are unavailable. If the worker is absent, choose Zira or Text only. There is no online fallback.
- Pitch adjusts neural playback by resampling and compensating the synthesis speed. Expressiveness adjusts emphasis, question pitch and pauses. The formant voice changes pitch range. Volume affects only this app. Very long or highly fragmented replies remain text.
- **Professional** is concise, **Caring** adds warmth, **Playful** adds light teasing, **Romantic** uses affectionate wording and **Silent** leaves responses on screen. Direct replies use templates. For optional Qwen chat, the mode guides the prompt. There is no emotion detection. A nickname is optional. Safety and approval messages retain their literal wording.

## Observations on this Windows PC

Synthetic benchmarks used real CPU synthesis. No mic, saved recordings, network inference or owner samples. Results vary with application load. The latest three-thread worker test used “I'm here. Take a breath. We can start whenever you're ready.” and measured time from synthesis request to the first PCM phrase, excluding sound-device latency.

| Trial | First audio | Full synthesis | Generated | Private after trial | Peak working set so far |
|---|---:|---:|---:|---:|---:|
| Lightweight Bengali before model load | 154 ms | 172 ms | 0.72 s | 10 MiB | 32 MiB |
| Darling, first model load | 3,449 ms | 9,912 ms | 5.92 s | 331 MiB | 255 MiB |
| Darling, same worker, warm | 2,322 ms | 8,432 ms | 5.92 s | 331 MiB | 277 MiB |
| Velvet, shorter phrase | 2,856 ms | 5,592 ms | 3.48 s | 334 MiB | 280 MiB |
| Mixed script, Bengali first | 2 ms | 2,511 ms | 3.25 s | 339 MiB | 284 MiB |

A preliminary single-buffer run of the same English sentence took 9.66, 7.12 and 7.33 seconds cold on 2, 3 and 4 threads. Three consumed less CPU time than four in that trial. Phrase streaming now starts earlier. A separate pipe test including checksums and process startup took 740 ms for Bengali, 798 ms for whisper and 3,957 ms for the first neural phrase. Those are individual observations. They do not measure speaker latency, naturalness or performance under typical owner workloads.

Run ` .\artifacts\Darling\Voice\Darling.Voice.exe --benchmark --3` to remeasure. Substitute --4 or omit --3 for two threads. The benchmark discards the generated audio. Confirm the subjective result by listening to each sample at a comfortable app volume. Check names, language boundaries, pauses, Stop and mute.
