# Dependency inventory

## Core

- .NET SDK 10.0.404 and Windows Desktop 10.0.15 tested. Use current security patches. Windows Desktop and WPF are installed prerequisites under MIT with third-party notices. See [WPF](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/overview/) and [.NET servicing](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core). No external NuGet packages in the desktop solution.
- Windows x64 build 19045 or later is the compatibility gate. Prefer a supported, patched OS. Windows supplies DPAPI, SAPI, UI Automation and [system SQLite](https://learn.microsoft.com/en-us/windows/apps/develop/data-access/sqlite-data-access). SQLite upstream is public domain. These system components are not redistributed. On the test machine winsqlite3.dll reported 3.53.4, 1,181,512 bytes, SHA-256 A9148FBBBB59E40E0BE60B6F0F85D286AC55A4558A8A3B1E4CCDCAC41BFACFAB. The hash is an inventory observation for this Windows build.
- No cloud API, account, background detector, recording service, LLM or transcription model. A wake phrase preference does not activate listening.

## Optional isolated voice worker

The [manifest](../voice/manifest.json) records exact HTTPS sources, byte lengths and verified hashes. All use SHA-256 hex except managed.zip, which uses NuGet’s SHA-512 base64. PowerShell 7 and curl are needed only for developer setup. PyPI wheels serve as archives for Windows DLLs and data. Python is unnecessary. Package setup emits a per-file checksum inventory beside the worker.

| Asset | Revision and source | License information |
|---|---|---|
| Kokoro quantized ONNX, tokenizer, af_heart and af_sarah | [ONNX Community](https://huggingface.co/onnx-community/Kokoro-82M-v1.0-ONNX/tree/1939ad2a8e416c0acfeecc08a694d14ef25f2231) · [upstream model card](https://huggingface.co/hexgrad/Kokoro-82M) | Apache 2.0 model repository |
| ONNX Runtime CPU native and .NET bindings | [PyPI 1.22.1](https://pypi.org/project/onnxruntime/1.22.1/) and [NuGet 1.22.1](https://www.nuget.org/packages/Microsoft.ML.OnnxRuntime.Managed/1.22.1) | MIT with accompanying third-party notices |
| eSpeak NG Windows library, English/Bengali dictionaries and voices | [espeakng-loader 0.2.4](https://pypi.org/project/espeakng-loader/0.2.4/) · [library and source](https://github.com/espeak-ng/espeak-ng) | eSpeak NG GPL-3.0-or-later and accompanying data terms. Treat linked worker as GPL-covered for distribution. |
| Windows Zira desktop voice | [Windows SAPI](https://learn.microsoft.com/en-us/previous-versions/windows/desktop/ms723602(v=vs.85)) when installed | Windows component. No voice redistribution. |

This local build is for the owner's use. Before public redistribution, review component notices, include applicable license texts and corresponding source for GPL components and the linked worker, and audit any additional model terms. No redistribution or publication performed. No voice cloning, training or user speech samples.

The voice pack is optional. Close DARLING and move the entire Voice subfolder out of the portable directory for a model-free run. Restore only a verified pack to re-enable it. For a damaged pack rebuild into a clean output folder from verified cache files. No dynamic DLL path from user text and no unrestricted model imports.
