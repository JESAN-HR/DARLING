# Visual questions and pointer text

## Ask about a shared window

1. Install the optional Vision pack with `.\local\Install.ps1 -Download -Vision -Speech None` after publishing. Omit `-Download` to use the verified cache. The two model files total 546 MB, plus the CPU runtime. Exit DARLING before changing packs.
2. For voice, start **Hands-free** in Today. Under **Desktop** select **Allow visual questions** and **Pick another app · 4s**. Switch to a non-sensitive app, confirm its name and return to it. Keep the floating bar and other windows away from the area. Use a smaller window if necessary.
3. Say **“Hey Darling, describe my screen”** or **“Hey Darling, look at my screen, what color is the circle?”** To inspect a smaller area, point and say **“Look near my pointer, what is this?”** For typed questions, submit the same request without the greeting and switch back within four seconds. Let the app stay in front until the reply.
4. Use **Disconnect all** to revoke access. The window share expires after five minutes. Each question takes a new image. **Read my screen** continues to use accessibility labels.

Vision reads the selected client area (up to 4,096 pixels per side and 9 million pixels total) or a crop of up to 512 × 512 near the pointer. It fits the image into a square up to 512 pixels wide. A short-lived local SmolVLM worker receives only that image and the question. Expect English answers and occasional mistakes. Text, charts, icons, animations and unusual rendering can confuse the model. Use OCR for exact words. Visual responses have no access to tools or chat history. There is no background video stream.

Use a simple, visible, non-sensitive app. Overlays, sensitive labels, editors, large control trees, browsers and changes in focus can block the request. Filters are imperfect. Anyone within earshot can hear an answer or ask a question while hands-free is on.

## Read text near the pointer

DARLING normally uses Windows accessibility labels, refreshed about every 750 ms during an approved window share. Pointer OCR is a second, optional way to read **text drawn into pixels**. It runs once for each request.

## Use it

1. Start **Hands-free** on Today if you want voice control. On Desktop, check **Allow text recognition near my pointer on request**.
2. Choose **Pick another app · 4s**. Switch to a regular, non-sensitive Windows app within four seconds. Confirm the app name and pointer permission. The grant lasts up to five minutes.
3. Bring that window to the front and point at a label. Say **“Hey Darling, read near my pointer.”** During a conversation just say **“Read near my pointer.”** For keyboard use, choose **Read near pointer · 4s** with listening off, then switch back to the target and point.
4. Check the **Pointer OCR** result in Desktop. For an explanation, mute listening, check the recognized text and choose **Explain locally**. The button sends only that excerpt to local Qwen in a separate prompt. The result is displayed as text. It has no authority to run commands and does not enter normal chat history.
5. **Disconnect all** clears the result and ends the grant. **Stop** also halts task dispatch.

## Boundaries

Each request reads up to 640 × 160 physical pixels, clipped to the chosen window's client area. Move the floating bar away from the text. Foreground, process, window and occlusion checks are repeated. Browsers, password controls and sensitive windows are restricted. Avoid forms, private material and login screens. These checks and OCR confidence scores can miss sensitive content or misread words. A nearby person can trigger a read or hear spoken results during an active voice session.

A short-lived OCR worker receives grayscale pixels through a private input stream. DARLING does not save image files. It filters the text and displays up to 220 characters. Recognized words cannot trigger clicks. Some GPU surfaces, small text and complex windows will be unreadable. Use the [Chrome adapter](CHROME.md) for supported public web pages.

## Optional installation

Publish first. Run in PowerShell 7 from the repository root on Windows x64.

```powershell
.\local\Install-Ocr.ps1 -Download
```

Omit `-Download` to reuse the verified inputs under `artifacts/ocr-inputs`. The installer extracts only the x64 OCR libraries and the two language files to `artifacts/Darling/Ocr`. Exit the application before replacing the pack. The installer checks source hashes and the worker checks each installed component before use. There are no runtime downloads.

| Input | Source and terms |
| --- | --- |
| x64 Tesseract and Leptonica | [Tesseract NuGet package 5.2.0](https://www.nuget.org/packages/Tesseract/5.2.0), [Tesseract Apache 2.0](https://github.com/tesseract-ocr/tesseract/blob/main/LICENSE), [Leptonica license](https://github.com/DanBloomberg/leptonica/blob/master/leptonica-license.txt) |
| English and Bengali trained data | [tessdata_fast 4.1.0](https://github.com/tesseract-ocr/tessdata_fast/tree/4.1.0), [Apache 2.0](https://github.com/tesseract-ocr/tessdata_fast/blob/main/LICENSE) |

Check third-party notices and redistribution terms before distributing a binary bundle. The installed pack is about 12 MB. Installation caches are separate from the portable folder.

## Fixture test

After publishing and installing the OCR and standard Chat packs, run `dotnet run --project Darling.WindowsTests -c Release --no-build -- --ui --ocr`. This uses an isolated foreground WPF window, a known point in that window and the published OCR worker. It does not move your mouse. Keep other windows away from the fixture. A foreground failure should block capture.
