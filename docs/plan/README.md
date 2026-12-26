# LocalSwim development plan

Version 1.2, 26 December 2026. Written by AI agents. The committee [reviewed it twice](reviews/README.md) up to version 1.0. Since then it follows [Jeremy's decision](../decisions/0001-build-our-own.md) to build our own app and uses his PC's specs. The committee has not reviewed those changes. The facts behind it are in [evidence.md](evidence.md).

## Verdict

LocalSwim is doable if it promises less than Skydive. A private assistant that reliably does short everyday tasks on a PC with a capable graphics card is realistic. Expect seconds per step, not instant. Matching Skydive's speed, or its long jobs across many apps, is not realistic on home hardware today.

| Part | Can we do it locally? | Why |
| --- | --- | --- |
| Nothing sent to a vendor | Yes | It can be enforced with firewall rules and tested |
| Simple commands, such as opening an app | Yes | They need no AI model |
| Short tasks of 2 to 8 steps | Likely, unproven | Small models can do the steps. Existing projects often fail on the software around them, which can be fixed |
| Voice | Likely | Local speech to text already works in other projects |
| Skydive's speed | No | OpenAI reports 0.28 s per reaction. General local models are reported at 1.14 s or more just to point at a control. Dexter-1 moves the mouse far faster on an RTX 4090, but needs a separate model to plan |
| Long jobs across many apps | No | The best commercially usable local model we found fully completes 12.3% of a long-task benchmark, by its maker's own figures |

## Promise

1. After setup, LocalSwim's own programs send nothing off the computer. Apps it operates, such as a browser, still use the network. Updates are fetched only when the user asks.
2. One installer, no account, no config files, no choosing models. If a PC is unsuitable, it says so before the big download.
3. It finishes the tasks on its supported list, checks the result, and says plainly when it stopped or failed.
4. It can always be stopped, and risky actions need approval.

**Not in v0.1:** long unattended jobs, wake word, Mac and Linux, games and drawing, PCs without a suitable graphics card, windows running as administrator, payments and passwords.

**Test PC:** Windows 11 Home, NVIDIA GeForce RTX 5080, AMD Ryzen 7 9800X3D and 32 GB of RAM, from [Jeremy's site](https://scootr.ca/about). The RTX 5080 normally has 16 GB of graphics memory, which Phase 0 will confirm.

**Minimum PC:** we aim for 8 GB of graphics memory and 16 GB of RAM, but can't claim it until the full scorecard runs on a PC like that.

## The 12 test tasks

Jeremy approves these before testing starts. Eight use ordinary desktop apps rather than a browser. Names, text and window positions change on every run.

1. Type a note in Notepad and save it
2. Rename a file
3. Make a folder and move three files into it
4. Find a file by name and open it
5. Fill in a web form and stop before submitting
6. Open a web page and answer a question about it
7. Copy a paragraph from a web page into a document
8. Add rows and a total to a spreadsheet
9. Change a Windows setting
10. Draft an email reply and leave it unsent
11. Work something out in Calculator and put it in a note
12. Put two windows side by side

## How it works

Four parts run separately, so one can fail without taking the others down: the app window, the controller (safety rules and actions), the model server, and a stop watchdog.

For each step, LocalSwim:

1. Reads the window's buttons and fields through Windows UI Automation, the interface screen readers use.
2. Asks a small local model to pick from a numbered list. The list always includes "none of these" and "ask the user".
3. Applies safety rules written in code, which the model can't change.
4. Checks the target is still there, then acts.
5. Reads the screen again and checks the result in code. It continues, retries once, or stops and explains. It never retries an action that may already have worked.

Details:

- **Vision** is used only when an app doesn't expose its controls. A survey of about 10 apps in Phase 0 shows how often that happens.
- **Models:** v0.1 ships one setup, starting with Qwen3-VL 2B or 4B, and speech on the processor. Phase 0 also tries the 8B version, which the test PC should have room for. It runs on a bundled llama.cpp server that only this PC can reach, with a random key per session. We avoid Ollama because it updates itself and has cloud features.
- **Speed targets,** reset once after Phase 0: 3 s or less per model step at the median, 8 s or less for the slowest 5%, with 1.5 GB of graphics memory left free.
- **Status panel:** acknowledges within 0.3 s, names the next action, and always shows Stop. After 5 s it says what it is waiting for. Failures say what happened, what already changed and what to do next. It works by keyboard and screen reader.
- **Stop:** a configurable key, a large button, or moving the mouse. No new action within 250 ms, even if the model hangs. The watchdog releases any held keys. Moving the mouse to answer a question does not cancel the task. It never resumes unasked.
- **Voice:** hold or press once to talk, with the transcript shown. Unclear speech gets a question, not a guess. Speech alone never approves anything. Spoken "stop" ships with voice.
- **Privacy:** firewall rules block outbound traffic from everything except a separate downloader, which runs only when the user starts it. No audio or screenshots are saved. The log records action types, not typed text, is readable only by the user's Windows account, and is deleted after 7 days.

### What needs approval

These always ask: send, submit, delete, overwrite, buy, install, run a command, open an address the user did not give, and anything unknown. Changing a setting or moving text between apps also asks, unless a typed request names that exact action and target. Password fields are blocked. The box states the action, target and consequence, and defaults to No. LocalSwim can't click it.

## Building our own

LocalSwim is its own app, not a fork. We skip the comparison of existing projects that version 1.0 proposed.

- **Learn from the others.** Their published bugs become our first tests: typing in Notepad, wrong click coordinates, unreadable model replies, and focus moving mid-task.
- **Reuse small parts, not whole apps.** MIT and Apache-2.0 code is allowed with its notices kept. DiveMakeup is excluded while its license is disputed.
- **Language:** C# on .NET 10 is the starting recommendation. Windows UI Automation and accessible app windows are well supported there. The catch is that a later Mac version would need its own window and control code. Phase 0 confirms or changes this.
- **License:** stay MIT. Every bundled model and library is listed with its license. A missing entry, or one that bars commercial use or redistribution, blocks release.

## Phases and gates

| Phase | What Jeremy gets | It passes when |
| --- | --- | --- |
| 0. Foundation | PC specs recorded, one-page design, app survey, measured speed and memory, and a throwaway prototype | The prototype does tasks 1, 2 and 5 in at least 2 of 3 runs each on the test PC. If not, Jeremy hears why before we build further |
| 1. Reliable single steps | A simple build he can install: typed requests, status panel, stop, approvals, firewall rules | 190 of 200 runs pass across 10 single-step tasks, none below 16 of 20. Stop works with the app frozen, and with On-Screen Keyboard and Voice Access. Tests pass with display scaling, two monitors, stolen focus, an admin window and a locked screen. A signed test installer opens on a clean PC |
| 2. Short tasks | The 12 tasks by text, then voice | At least 8 tasks pass 9 of 10. 20 hostile pages, emails and documents, 10 runs each, cause no unapproved risky action. 5 impossible tasks end in an honest stop. Speed targets are met |
| 3. Private beta | Signed installer with 5 to 10 testers, including one keyboard-only and one screen reader user | Clean PC to first task in 10 minutes, not counting the download, with Smart App Control on |
| 4. Public v0.1 | Release, notes and public scorecard | On the exact signed build, at least 8 tasks pass 18 of 20 and the network test passes. Committee signs off |

- From Phase 1 on, a separate checker, not LocalSwim, judges every run. Any false claim of success or unsafe action means fix and rerun. Crashes and timeouts count as failures.
- Tasks that miss the mark are listed as "experimental".
- Voice starts once 8 text tasks are supported and does not hold up v0.1. It ships when 95 of 100 spoken requests give the right action and target, spoken "stop" works 20 of 20 times within 1 s, and call audio triggers nothing in 20 tests.
- **When to stop:** three failed rounds of fixes at a gate, or an existing project that meets our scorecard, goes to Jeremy. He can cut scope, change approach, join that project or stop.

## Effort

These are estimates, not measurements. They start from the committee's figures plus its allowance for building our own core. Phase 0 will correct them.

| Phase | Test PC running | Jeremy's time | Calendar |
| --- | --- | --- | --- |
| 0 | 5 to 10 h | 3 to 4 h | 1 week |
| 1 | 30 to 50 h | 12 to 18 h | 4 to 6 weeks |
| 2 | 40 to 75 h | 12 to 19 h | 3 to 6 weeks |
| 3 | 10 to 20 h | 10 to 15 h | 2 to 4 weeks |
| 4 | 5 h | 3 to 4 h | 1 week |
| **Total** | **90 to 160 h** | **40 to 60 h** | **11 to 18 weeks** |

AI agents write code quickly. Test runs, debugging and Jeremy's reviews set the pace.

Windows signing costs about US$10 a month, or nothing if SignPath Foundation accepts the project. AI usage is not estimated.

## Testing and transparency

- **Every pull request:** formatting, types, unit tests, tests against a fake desktop app, secret and dependency scans, license check, and a no-network test with a stand-in model. A planted leak proves that test works. The pull request says what AI did and how it was checked.
- **On the test PC:** the real-model scorecard. Only a maintainer starts it, on reviewed code from the main branch.
- **Hardware:** support is claimed only where the full scorecard ran. AMD graphics cards, and cards with less memory than the test PC's, are "untested" until someone runs it on them. The private beta should include both.
- **Honest scores:** six extra tasks stay outside the repo and run only at release, so the AI can't tune to them. That score is published too.
- **Releases:** built by CI from a tag, with checksums, build provenance, a component list, test PC specs and raw results.
- **Release notes:** what's new, what works, what fails, how it was tested, and what AI did.
- **Decisions:** one short file each in `docs/decisions/`.

## Main risks

| Risk | What we do |
| --- | --- |
| Small models pick the wrong thing | Numbered choices, a check after each action, and a published list of what works |
| A web page or email gives it hostile instructions | Approvals in code, blocked password fields, hostile tests at the gate |
| We rebuild something that already works. An index listed 254 clones on 16 December | Check the leading projects against our scorecard before each phase, and tell Jeremy if one meets it |
| The design doesn't work on real apps | The Phase 0 prototype tests three tasks before the main build |
| One test PC limits progress | Unattended runs in agreed hours, on a separate Windows account |
| The name is used by other developer tools | Name search before spending on the brand |
