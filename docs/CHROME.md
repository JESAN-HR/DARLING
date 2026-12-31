# Share one Chrome tab

To open a homepage by voice, review the domain list in **Today** and select **Voice + apps + Chrome**. Wait for **Mic on** and say “Hey Darling, open Chrome and go to YouTube.” This authorizes registered app launches and the listed HTTPS homepages for up to 30 minutes. Anyone within earshot can request them. Mute ends the voice session. Unlisted destinations need a separate decision. Opening homepages does not require the extension.

To read headings, point, scroll or review a link or search draft inside a page, use the optional Chrome adapter below. The extension still needs an explicit share for each document. A live public page connected in testing. Reviewed operations on live pages still need validation.

## Install for this Windows user

Use a trusted local build. From the repository root, after publishing the app, run these commands in PowerShell 7. The first checks the path and extension ID. The second registers a per-user native messaging host.

```powershell
.\browser\Setup.ps1
.\browser\Setup.ps1 -Mode Register
```

1. In Chrome, open `chrome://extensions`, turn on Developer mode and choose **Load unpacked**. Select the [browser/extension](../browser/extension) directory. Confirm the ID is `dmpoajpndcabmeaoanjmdkogmhpnjkod`. Pin DARLING.
2. In DARLING, start hands-free in Today. Choose **Desktop → Connect Chrome tab**. Open a public HTTPS page without sensitive information. Click the DARLING extension and choose **Share this tab**. The badge shows **ON**.
3. Keep Chrome in front. Ask “Read my screen”, “Scroll down” or “Point to Topics”. Use an exact visible link or heading. The extension sends up to 16 visible headings and links to DARLING about every 800 ms. The spoken summary is shorter.
4. “Click Topics” prepares a simple same-origin HTTPS link. “Type summer flowers” prepares text for a single empty search field. When the badge shows **?**, click the extension, verify the exact destination or draft and choose **Approve once** within 30 seconds. Use **Stop sharing** to decline. You control submission. Changes to an input can reach the site immediately. Check the page after approval.
5. Sharing ends after the reviewed operation, a tab or page change, disconnection or five minutes. Leaving Chrome can end access. To share again, repeat step 2. Use **Disconnect all** or the emergency shortcut to stop from DARLING.

The adapter uses [activeTab](https://developer.chrome.com/docs/extensions/develop/concepts/activeTab), [top-frame scripting](https://developer.chrome.com/docs/extensions/reference/api/scripting) and [native messaging](https://developer.chrome.com/docs/extensions/develop/concepts/native-messaging). The host accepts one extension origin and checks the same-user pipe peer executable. Tab, document, sequence, origin and session must match. No remote debugging, cookie permissions, persistent page permission or external server. The browser can still send network traffic.

Restricted pages, private windows, password forms, cross-origin links, query strings, URL fragments, arbitrary buttons and automatic submission are outside this feature. Sensitive-page detection is heuristic. Never share confidential pages, credentials, accounts, payments or challenges. A site can change content or redirect. Anyone able to modify the unpacked extension or published executable can change the behavior.

## Disconnect and uninstall

Select **Disconnect all** in DARLING, remove the extension in Chrome and run the following from PowerShell 7.

```powershell
.\browser\Setup.ps1 -Mode Unregister
```

Registration uses `HKCU\Software\Google\Chrome\NativeMessagingHosts\local.darling.tab` and `%LOCALAPPDATA%\Darling\ChromeHost\host.json`. If you move the build, register again with `-Desktop` pointing to the new executable. If the badge disappears, check the host registration and reconnect from Desktop on a non-sensitive public page.
