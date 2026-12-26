# Evidence

What the plan rests on, checked 26 December 2026. "Reported" means the project or vendor published the number and we have not repeated it. Nothing here has been tested by us yet.

## What Skydive does

| Fact | Source |
| --- | --- |
| Reacts in 276 ms on average at Default speed and 178 ms at Fastest, in OpenAI's own click test | [AI Wiki](https://aiwiki.ai/wiki/skydive) |
| Finishes OSWorld 2.1 tasks in about 2 minutes on average. OpenAI calls accuracy "similar" to its older tool and gives no percentage | [OpenAI](https://openai.com/index/meet-skydive/) |
| Streams live video of the whole desktop, and voice, to OpenAI's model | [OpenAI](https://openai.com/index/meet-skydive/) |
| Yields when you move the mouse, and pauses before sending a message or permanently deleting a file | [OpenAI](https://openai.com/index/meet-skydive/) |
| Researchers report that a voice played over a call made it open a web page. The full paper is not out | [AI Wiki](https://aiwiki.ai/wiki/skydive) |

## What local models do today

| Fact | Source |
| --- | --- |
| Pointing at a control on an Apple M3 Max: Qwen3-VL 2B 1.14 s, 4B 2.33 s, 8B 4.94 s, each 7 of 7. Gemma 3 4B hit 1 of 7. Seven controls in one app, so a small test | [Opensky, reported](https://raw.githubusercontent.com/saadkamal/opensky/master/docs/latency.md) |
| localdive on Windows with a GTX 1080 (8 GB): 66 of 69 short checks passed with 2B models, median 6.8 s. Tasks that control other desktop apps were skipped | [localdive PR 264, reported](https://github.com/EschatiaLabs/localdive/pull/264) |
| CPU only, eight virtual cores: 39 s to plan one click | [localdive site, reported](https://localdive.info/) |
| Holo4-35B-A3B (Apache-2.0, 21.3 GB at Q4): 30.9% score and 12.3% full success on OSWorld 2.0, the long-task benchmark. 80.8% on the older OSWorld | [model card](https://huggingface.co/Hcompany/Holo4-35B-A3B-GGUF), [On The Wire](https://onthewire.ai/article/h-company-s-holo4-computer-use-models-27b-is-non-commercial-35b-a3b-is-apache-2-) |
| Holo4-27B is stronger (41.5% success on OSWorld 2.0) but its license is non-commercial | [On The Wire](https://onthewire.ai/article/h-company-s-holo4-computer-use-models-27b-is-non-commercial-35b-a3b-is-apache-2-) |
| Holo 3.1 35B on a DGX Spark: 3.3 s per step after optimization | [H Company, reported](https://hcompany.ai/blog/holo3.1) |
| Dexter-1 (0.8B, Apache-2.0) moves the mouse directly. About 25 to 41 ms a step and 3 GB of memory on an RTX 4090; over 700 ms on a Mac, where some gestures fail. Its published scores used a cloud planner | [KeiTy](https://note.com/keity717/n/na6831dc5941d?hl=en), [model card](https://huggingface.co/SteelmanLabs/Dexter-1-0.8B) |
| Deixis (0.8B and 4B, Apache-2.0) finds controls and can answer "not found". The 4B hits the click target 55.3% of the time on its own test and refuses absent targets 70.6% of the time | [Deixis](https://deixisai.com/) |

## Why the alternatives fail

| Finding | Source |
| --- | --- |
| Independent test on Linux with an RTX 5090 and a local 8B model, four simple tasks: DeskDive 2 of 4, Opensky 1 of 4, Freefall 0 of 4. None filled in a web form or renamed a file | [Tadadak Code](https://tadadakcode.com/posts/open-source-skydive-alternatives/) |
| The causes were often around the model, not only in it: about 15 of 48 replies were tool calls Ollama could not parse, and a focus check paused Opensky each time. The tester still blames most of the gap on the 8B model | [Tadadak Code](https://tadadakcode.com/posts/open-source-skydive-alternatives/) |
| One coordinate conversion fix took a local agent (NanoSkydive, Qwen3-VL 8B, Mac mini M4) from 6 of 24 runs to 20 of 24. Successful runs took a median of 57.6 s | [besk.tech](https://besk.tech/articles/openai-skydive-local-alternative) |
| Windows bugs open on 16 December: Opensky typing collapses in Notepad and crashes at startup under Smart App Control; localdive throws "Invalid class string"; Freefall's MSI is unsigned and crashes for some | [ergini.com](https://ergini.com/blog/chatgpt-skydive-windows) |

## Candidates to build on

| Project | License | Platforms | Fully local | Notes |
| --- | --- | --- | --- | --- |
| [localdive](https://github.com/EschatiaLabs/localdive) | Apache-2.0 | Windows, macOS, Linux | Yes, by design | Python. Reads the accessibility tree, then picks from a list of labelled actions, so there is no free-form tool call to misparse. First release 15 December |
| [Opensky](https://github.com/saadkamal/opensky) | MIT | Windows, macOS, Linux | Optional | Electron. Signed Mac and Windows installers. One-click local model (Qwen3-VL 2B, 1.9 GB). Also ships cloud modes |
| [DeskDive](https://github.com/lymvista/DeskDive) | MIT or Apache-2.0 | Windows, macOS, Linux | Optional | One Rust binary. Fast capture and stop. Windows build not signed |
| [Freefall](https://github.com/walidboulanouar/freefall) | MIT | macOS; Windows and Linux in preview | Optional | Largest following. Mac first |
| [DiveMakeup](https://github.com/web-casa/divemakeup) | Disputed | Windows, macOS, Linux | Optional | Apache-2.0 in a copy of the repo page from 17 December. [Apidog](https://apidog.com/blog/open-source-alternatives-to-openai-skydive/) reports "MIT + NO CLAUDE" from v0.7.8. We could not open the release page to confirm |

An [index of clones](https://github.com/manuelpaulo/awesome-skydive-alternatives) listed 254 on 16 December. All are days old. Star counts say little about reliability.

## Supporting facts

- Ollama can run cloud models and downloads its own updates on Windows and macOS. Cloud can be switched off with `OLLAMA_NO_CLOUD=1`. [Ollama FAQ](https://docs.ollama.com/faq)
- Windows code signing through Azure Artifact Signing is about US$9.99 a month and open to individuals and organizations in Canada. It does not remove the SmartScreen warning at once; reputation builds over releases. SignPath Foundation signs qualifying open source projects free. [Microsoft](https://learn.microsoft.com/windows/apps/package-and-deploy/code-signing-options)

## Mac

Checked 26 December 2026.

- A sandboxed app can't manage other apps' windows, even with Accessibility permission, according to an Apple engineer. Direct distribution with Developer ID signing is the suggested route. [Apple forums](https://developer.apple.com/forums/thread/854711)
- The Apple Developer Program costs US$99 a year. Organizations need a legal entity and a D-U-N-S number. [Apple](https://developer.apple.com/support/enrollment/)
- Avalonia, an app window toolkit for .NET, fully supports macOS 26 and gives best effort on 14 and 15. It lists full accessibility support on Windows and macOS. [Platforms](https://docs.avaloniaui.net/docs/supported-platforms), [accessibility](https://docs.avaloniaui.net/docs/app-development/accessibility)
- GitHub's standard Apple silicon machines have 3 processor cores and 7 GB of memory, and are free for public projects. [GitHub](https://docs.github.com/en/actions/reference/runners/github-hosted-runners)
- Another project grants Accessibility permission on those machines from its setup script. Without permission, reads come back empty and simulated input is dropped with no error, so results must be read back. [xa11y](https://xa11y.dev/guides/ci/)
- Prototype code on main: about 600 lines of shared core, which already builds and passes tests on Linux, and about 730 lines of Windows code that a Mac needs its own version of. This is our own count.
- Apple doesn't support custom sandbox profiles in other companies' apps, and its App Sandbox can't allow connections inside the computer only. [Apple forums](https://developer.apple.com/forums/thread/859648)
- Our own tests on GitHub's macOS 26 machines, December 2026:
  - Blocking network connections alone is not enough. Data still got out through macOS's background download service, and by asking a browser to open a page. Both had to be blocked too.
  - App Sandbox stopped the background download, but not opening a page. As Apple says, a sandboxed program could not operate other apps.
  - Accessibility permission survived an update when both builds were signed with the same certificate, and was lost when they weren't.
  - A running program is still told it has permission after the user takes it away. A freshly started one is told the truth.
- Not checked: Apple's Network Extension, another way to block an app's outgoing connections.
