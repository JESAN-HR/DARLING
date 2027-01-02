# Dependency inventory

## Core

- .NET SDK 10.0.404 and Windows Desktop 10.0.15 tested. Use current security patches. Windows Desktop and WPF are installed prerequisites under MIT with third-party notices. See [WPF](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/overview/) and [.NET servicing](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core). No external NuGet packages in the desktop solution.
- Windows x64 build 19045 or later is the compatibility gate. Prefer a supported, patched OS. Windows supplies DPAPI, SAPI, UI Automation and [system SQLite](https://learn.microsoft.com/en-us/windows/apps/develop/data-access/sqlite-data-access). SQLite upstream is public domain. These system components are not redistributed. On the test machine winsqlite3.dll reported 3.53.4, 1,181,512 bytes, SHA-256 A9148FBBBB59E40E0BE60B6F0F85D286AC55A4558A8A3B1E4CCDCAC41BFACFAB. The hash is an inventory observation for this Windows build.
- No cloud API, account or recording service. Chat, transcription and local wake detection are optional packs. A wake phrase preference does not activate listening.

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

## Optional chat and microphone packs

The [local model manifest](../local/manifest.json) records exact pinned URLs, byte counts and SHA-256 digests. [Setup and observed performance](LOCAL-AI.md) describe the Windows CPU builds.

| Component | Upstream and revision | Terms |
| --- | --- | --- |
| whisper.cpp | [b5907 Windows x64 CPU](https://github.com/ggml-org/whisper.cpp/releases/tag/b5907) | MIT |
| Whisper multilingual Base and Small Q5_1 | [ggerganov conversions](https://huggingface.co/ggerganov/whisper.cpp/tree/5359861c739e955e79d9a303bcbc70fb988958b1) | MIT |
| llama.cpp | [b13833 Windows x64 CPU](https://github.com/ggml-org/llama.cpp/releases/tag/b13833) | MIT, LLVM OpenMP notice included with the selected libraries |
| SmolVLM 500M Instruct Q8_0 | [GGUF and projector](https://huggingface.co/ggml-org/SmolVLM-500M-Instruct-GGUF/tree/72e986006ef53e37cdd3f6d4241c90b0f01df376) · 436,806,912 + 108,783,360 bytes | [Apache 2.0](https://huggingface.co/HuggingFaceTB/SmolVLM-500M-Instruct) |
| Qwen3 4B Q4_K_M | [Official Qwen GGUF](https://huggingface.co/Qwen/Qwen3-4B-GGUF/tree/bc640142c66e1fdd12af0bd68f40445458f3869b) | Apache 2.0 |
| Qwen3 0.6B Q4_K_M · optional Quick pack | [Unsloth GGUF](https://huggingface.co/unsloth/Qwen3-0.6B-GGUF/tree/50968a4468ef4233ed78cd7c3de230dd1d61a56b) · 396,705,472 bytes | Apache 2.0 |
| Qwen3 1.7B Q4_K_M | [Unsloth GGUF](https://huggingface.co/unsloth/Qwen3-1.7B-GGUF/tree/d7f544eead698dbd1f15126ef60b45a1e1933222) | Apache 2.0 |

The optional Wake pack uses the [sherpa-onnx v1.13.8 Windows CPU release](https://github.com/k2-fsa/sherpa-onnx/releases/tag/v1.13.8) with its bundled ONNX Runtime and the [English Zipformer GigaSpeech 3.3M keyword model](https://github.com/k2-fsa/sherpa-onnx/releases/tag/kws-models) dated 2024-01-01. The project and model use Apache 2.0. ONNX Runtime uses MIT plus third-party notices. See the extracted Wake/README.md and the [keyword documentation](https://k2-fsa.github.io/sherpa/onnx/kws/index.html). The app verifies pinned component digests before loading the native library. The fixed phrase is “Hey Darling”. No voice enrollment is involved.

The installer excludes model servers and RPC plugins. Neither downloads nor credentials are required at runtime. Audit all upstream and bundled component notices before any redistribution. No weights or native runtime binaries are tracked in git.
