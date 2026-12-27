# Third-party notices

What LocalSwim and its prototype use from other projects. No model is included in this repository or its builds. The Windows installer includes llama.cpp's model server.

| Item | Version | License | How it is used |
| --- | --- | --- | --- |
| [FlaUI](https://github.com/FlaUI/FlaUI) | 5.0.0 | MIT, Copyright (c) 2016-2024 | Library in the app and the prototype |
| [Interop.UIAutomationClient](https://www.nuget.org/packages/Interop.UIAutomationClient) | 10.19041.0 | MIT, Copyright (c) 2019 Roman | Library that FlaUI depends on |
| [.NET](https://github.com/dotnet/runtime) and ASP.NET Core | 10.0 | MIT, Copyright (c) .NET Foundation and Contributors | Runtime in the app and the prototype |
| [Avalonia](https://github.com/AvaloniaUI/Avalonia) | 12.2.2 | MIT, Copyright 2013-2026 The AvaloniaUI Project | The app window |
| [MicroCom](https://github.com/kekekeks/MicroCom) | 0.11.7 | MIT, Copyright 2021 Nikita Tsukanov | Library that Avalonia depends on |
| [SkiaSharp and HarfBuzzSharp](https://github.com/mono/SkiaSharp) | 3.119.4 and 8.3.1.3 | MIT, Copyright (c) 2015-2016 Xamarin, Inc., Copyright (c) 2017-2018 Microsoft Corporation | Drawing and text in the app window |
| [Skia](https://skia.org) and [ANGLE](https://chromium.googlesource.com/angle/angle) | as packaged | BSD-3-Clause | Inside SkiaSharp and Avalonia |
| [HarfBuzz](https://github.com/harfbuzz/harfbuzz) | as packaged | Old MIT | Inside HarfBuzzSharp |
| [Barlow Semi Condensed](https://github.com/jpt/barlow) | Google Fonts v16 | [SIL Open Font License 1.1](src/LocalSwim.App/Assets/BarlowSemiCondensed-OFL.txt), Copyright 2017 The Barlow Project Authors | The app window's font |
| [xUnit.net](https://github.com/xunit/xunit) | 2.9.3 | Apache-2.0 | Tests only |
| [llama.cpp](https://github.com/ggml-org/llama.cpp) | latest at download for the trial, b13723 in the installer | MIT, Copyright (c) 2023-2026 The ggml authors | Downloaded by the trial script, and included in the Windows installer |
| Microsoft Visual C++ runtime | as in Visual Studio 2022 or later | [Microsoft's terms for redistributable files](https://learn.microsoft.com/visualstudio/releases/2022/redistribution) | Files that llama.cpp needs, included in the Windows installer |
| [Inno Setup](https://jrsoftware.org/isinfo.php) | 7.1.0 | Inno Setup License | Makes the Windows installer, and its setup and uninstall programs are part of it |
| [Qwen3-VL 2B and 4B Instruct GGUF](https://huggingface.co/Qwen/Qwen3-VL-4B-Instruct-GGUF) | Q4_K_M | Apache-2.0 | Downloaded by the trial script and by the app's downloader |

The MIT items above are covered by the same permission text as [our own license](LICENSE), under their own copyright lines. An installer has to include the full BSD, HarfBuzz and font license texts as well.
