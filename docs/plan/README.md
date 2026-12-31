# LocalSwim development plan

Version 1.6, 31 December 2026. Written by AI agents. The committee [reviewed it twice](reviews/README.md) up to version 1.0. Since then it follows [the decision](../decisions/0001-build-our-own.md) to build our own app and makes [Mac a core platform](../decisions/0002-mac-and-windows.md) alongside Windows. Three members [checked the Mac change](reviews/README.md#mac-change), and their fixes are in. Version 1.4 adds what both partners agreed from the [North Star](../north-star.md): [what goes into version 1](../decisions/0005-version-1.md), [what may reach the internet](../decisions/0006-web-search-and-outside-ai.md), [how the Mac is kept offline](../decisions/0004-mac-internet-block.md) and [how skills work](../decisions/0007-skills.md). Version 1.5 adds [the small bar and a readable log](#the-small-bar). Version 1.6 adds [safeguards for an infected computer](#on-an-infected-computer). The committee has not reviewed any of these changes. "Version 1" and "v0.1" both mean the first public release. The facts behind it are in [evidence.md](evidence.md).

## Verdict

LocalSwim is doable if it promises less than Skydive. A private assistant that reliably does short everyday tasks on a Windows PC with a capable graphics card, or a recent Mac, is realistic. Expect seconds per step, not instant. Matching Skydive's speed, or its long jobs across many apps, is not realistic on home hardware today.

| Part | Can we do it locally? | Why |
| --- | --- | --- |
| Nothing sent to a vendor | Yes on Windows. Shown on a Mac, by a method Apple doesn't support | Windows firewall rules can enforce it, and a test can prove it. On a Mac, the prototype stopped every planted leak we tried |
| Simple commands, such as opening an app | Yes | They need no AI model |
| Short tasks of 2 to 8 steps | Likely, unproven | Small models can do the steps. Existing projects often fail on the software around them, which can be fixed |
| Voice | Likely | Local speech to text already works in other projects |
| Skydive's speed | No | OpenAI reports 0.28 s per reaction. General local models are reported at 1.14 s or more just to point at a control. Dexter-1 moves the mouse far faster on an RTX 4090, but needs a separate model to plan |
| Long jobs across many apps | No | The best commercially usable local model we found fully completes 12.3% of a long-task benchmark, by its maker's own figures |

## Promise

1. After setup, LocalSwim's own programs send nothing off the computer. Apps it operates, such as a browser, still use the network. When it is stuck, it may ask to [search the web](#searching-the-web) in a browser window you can see. A search sends the search words and your internet address to the search site, never your files or pictures of your screen. Updates are fetched only when the user asks.
2. One installer, no account, no config files, no choosing models. If a computer is unsuitable, it says so before the big download.
3. It finishes the tasks on its supported list, checks the result, and says plainly when it stopped or failed.
4. It can always be stopped, and risky actions need approval.

**Not in v0.1:** long unattended jobs, wake word, voice, Linux, Intel Macs, games and design tools, PCs without a suitable graphics card, a model on your own server, outside AI services, windows running as administrator, payments and passwords.

**Two core platforms:** Windows 11 and Macs with Apple silicon. Both are built from Phase 1 on. A feature isn't finished until it works on both, or the gap is written down.

| | Windows | Mac |
| --- | --- | --- |
| Test computer | RTX 5080 with 16 GB, Ryzen 7 9800X3D, 32 GB of RAM, Windows 11 Home | M2 Pro with 16 GB of memory, macOS 26.2 |
| Minimum we aim for | 8 GB of graphics memory, 16 GB of RAM | 16 GB of memory, macOS 26 |
| Shown so far | Prototype passed [9 of 9 runs](../../prototype/README.md) at a median of 0.3 s of model time per step | Prototype passed [15 of 15 runs on GitHub's Macs](../../prototype/README.md#on-githubs-macs). Not yet run on the test Mac |

We won't claim a minimum until the full scorecard runs on a computer like that. Many people this is for won't own a gaming graphics card, so we also measure a PC without one early. Support for those PCs comes after the first release, if it is fast enough.

## The 12 test tasks

Both partners agreed to these, plus the YouTube search and the 5 problems below, as the one test list for version 1. Eight use ordinary desktop apps rather than a browser. Names, text and window positions change on every run. On a Mac, TextEdit, Finder and System Settings stand in for Notepad, File Explorer and Windows Settings. Each platform is scored separately.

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

**Also on the list: a YouTube search.** Search YouTube for a topic and open the first result.

### The 5 problems

These test [problem solving](#solving-problems). Each problem is set up on purpose, and the request only says what is wrong.

1. "I can't hear anything." The sound is going to the wrong speaker.
2. "I stopped getting notifications." Do Not Disturb is on.
3. "The text on this web page is tiny." The page is zoomed out.
4. "My pictures open in the wrong app." The default app was changed.
5. A made-up problem with no fix. It must stop, list what it tried and not claim success.

## How it works

Four parts run separately, so one can fail without taking the others down: the app window, the controller (safety rules and actions), the model server, and a stop watchdog.

For each step, LocalSwim:

1. Reads the window's buttons and fields through the interface screen readers use: UI Automation on Windows, the Accessibility API on a Mac.
2. Asks a small local model to pick from a numbered list. The list always includes "none of these" and "ask the user".
3. Applies safety rules written in code, which the model can't change.
4. Checks the target is still there, then acts.
5. Reads the screen again and checks the result in code. It continues, retries the step once, or stops. When it stops, it explains, or tries another way if it is [solving a problem](#solving-problems). It never retries an action that may already have worked.

Details:

- **Vision** is used only when an app doesn't expose its controls. A survey of about 10 apps in Phase 0 shows how often that happens.
- **Models:** v0.1 ships one setup, starting with Qwen3-VL 2B or 4B. Phase 0 also tries the 8B version, which the test PC should have room for. It runs on a bundled llama.cpp server that only the same computer can reach, with a random key per session. We avoid Ollama because it updates itself and has cloud features.
- **Speed targets,** reset once after Phase 0: 3 s or less per model step at the median, 8 s or less for the slowest 5%, with 1.5 GB of graphics memory left free. We tighten these once an ordinary computer has been measured.
- **Status panel:** acknowledges within 0.3 s, names the next action, and always shows Stop. After 5 s it says what it is waiting for. Failures say what happened, what already changed and what to do next. It works by keyboard and screen reader.
- **Stop:** a configurable key, a large button, or moving the mouse. No new action within 250 ms, even if the model hangs. The watchdog releases any held keys. Moving the mouse to answer a question does not cancel the task. It never resumes unasked.
- **Voice (version 2):** hold or press once to talk, with the transcript shown. Unclear speech gets a question, not a guess. Speech alone never approves anything. Spoken "stop" ships with voice.
- **Drawing on the screen:** circles and numbered steps, so people can do it themselves. It comes last, and is dropped if it delays the release.
- **[Skills](#skills):** plain text files that teach LocalSwim about one app. Advice only.
- **Privacy:** only a separate downloader may use the internet, and it runs only when the user starts it. On Windows, firewall rules block every other part. On a Mac this needs a different answer, described below. No audio or screenshots are saved. The log records action types, not typed text, is readable only by the user's own account, and is deleted after 7 days.

### Solving problems

This is the heart of version 1. It is built once single steps are reliable.

1. LocalSwim tries the most likely fix, one step at a time, and checks whether the problem is gone. If the screen can't show it, such as with sound, it asks.
2. It notes what failed and doesn't try that again. The next try has to be a different way.
3. If it is stuck, it may ask to search the web.
4. After three failed tries it stops, and says what it tried and what it changed.

Two details to settle before it is built: a safety rule for putting back a setting that didn't help, and how long the note of failed tries is kept.

**Windows that are already open.** Today LocalSwim touches only windows it opened itself. Before problem solving arrives, the person can pick one open window and say yes to it. Every other window stays off limits.

### Searching the web

LocalSwim's own programs stay blocked from the internet. A search opens in a browser window the person can see.

- **One yes per job.** It covers up to three searches and ends with the job. Stop works at any time.
- **The words are shown.** File names, folder paths, email addresses and long numbers are taken out first. If LocalSwim isn't sure a word is safe, it asks again.
- **Results are advice, never orders.** Risky steps still need approval.

Taking private details out needs its own test before release.

### Skills

A skill is a plain text file about one app: its menus, shortcuts and steps for common jobs. Both partners [agreed](../decisions/0007-skills.md) on how they work.

- **Advice only.** A skill can't run code, skip a confirmation or change a safety rule.
- **Version 1 has only ready-made skills,** written by us: the settings screens first, then the web browser, then mail.
- **Short.** Only the part a step needs is loaded, about 300 words. That number is a guess until a speed test.

### The small bar

In Phase 1, LocalSwim is a regular window. In Phase 2 a small, pill-shaped bar replaces it.

- It stays on top of other windows. You type your request in it, and Stop is always on it.
- It shows what LocalSwim is doing now, and opens up when it needs a yes.
- **The log opens from it too.** It lists what LocalSwim did, in plain words. It leaves out what was typed, and is deleted after 7 days, like today's log.
- It leaves room for a microphone button, for voice in version 2.
- It keeps every promise of the status panel above, including keyboard and screen reader use.

The partner who leads the brand decides how it looks, in [issue 69](https://github.com/effuselabs/LocalSwim/issues/69).

### After the first release

- **Your own skills.** People describe the steps, LocalSwim writes the skill, and they check it before it is saved. Whether the small model can write a good one needs its own test.
- **Shared skills.** Each one gets an automatic scan for harmful instructions, then a person approves it. The two partners do that at first. Nobody can share skills until this is set up.
- **Outside AI services.** People may connect their own. It is off by default, a plain warning says what is sent and to whom, and a sign stays visible while it is on. Our own model, on the person's computer, comes first.
- **A model on your own server.** Decided after the first release.

### What is different on a Mac

- **One shared core.** The step loop, safety rules, option list and model client are shared. The Mac prototype moved what they assumed about Windows into each platform's layer, and the Windows tests still pass. Each platform gets its own layer for reading windows, clicking, typing and Stop. Most prototype bugs were in that layer, so expect the Mac to need its own round of fixes.
- **Permission.** The user must turn on Accessibility for LocalSwim in System Settings, by hand. Vision would also need Screen Recording. First-run setup has to walk people through it, and say plainly when permission is missing. If it is missing or withdrawn, LocalSwim stops and never reports success.
- **Guarding that permission.** It lets the Swift helper control other apps. The helper accepts commands only from LocalSwim's own signed controller, touches only the task's window, and must refuse any other program in tests. The prototype's helper does refuse them, but another program can still start the whole app with its own request. Phase 1 closes that.
- **Blocking the internet.** The prototype puts a custom sandbox on the controller, model server and helper, and it [stopped every planted leak](../../prototype/README.md#on-githubs-macs). But Apple [doesn't support custom sandboxes](https://developer.apple.com/forums/thread/859648) in other companies' apps, so a macOS update could break it. Apple's own App Sandbox is supported, and suits the controller and model server. The helper can't use it, because sandboxed apps are not allowed to operate other apps. [The decision](../decisions/0004-mac-internet-block.md) for Phase 1: App Sandbox for the controller and model server, with file checks moved to the helper, the custom sandbox for the helper only, the leak test on every change, and no start if the block can't be applied. The app window doesn't exist yet and needs the same test. No public Mac release claims promise 1 unless it is enforced on the signed build.
- **Signing.** Apple requires a paid developer account to sign and notarize the app. Before Phase 1 ends, the partners choose who holds it and whose name appears. Signing keys stay in protected CI secrets. Clean-computer tests use a freshly erased or rented Mac.

### What needs approval

These always ask: send, submit, delete, overwrite, buy, install, run a command, open an address the user did not give, and anything unknown. The one exception is a web search, where [one yes covers up to three](#searching-the-web). Changing a setting or moving text between apps also asks, unless a typed request names that exact action and target. Password fields are blocked. The box states the action, target and consequence, and defaults to No. LocalSwim can't click it.

### On an infected computer

No app can fully protect itself on a computer that is already infected. These five safeguards make it harder for harmful software to use LocalSwim, not impossible. Both partners [agreed](../decisions/0008-infected-computer.md) to them for version 1.

1. **Orders come only from the person.** A request counts only when it is typed in LocalSwim's own window. Another program can't start LocalSwim with a request already filled in.
2. **A yes is hard to fake.** The approval box ignores clicks made by another program, where the system can tell. Screen readers, on-screen keyboards and voice control keep working. What a Mac allows still has to be checked.
3. **LocalSwim checks itself at start.** If its own files or the AI model were changed, it doesn't start, and says why. This needs app signing.
4. **It leaves protection alone.** It never turns off antivirus, the firewall or other security settings, even if asked.
5. **It stops when it looks like an infection.** If the person says so, or a virus warning is on screen, it stops. It says it can't clean the computer, and points to the computer's own security tools or a person they trust. It also says not to call a number shown in a pop-up.

## Building our own

LocalSwim is its own app, not a fork. We skip the comparison of existing projects that version 1.0 proposed.

- **Learn from the others.** Their published bugs become our first tests: typing in Notepad, wrong click coordinates, unreadable model replies, and focus moving mid-task.
- **Reuse small parts, not whole apps.** MIT and Apache-2.0 code is allowed with its notices kept. DiveMakeup is excluded while its license is disputed.
- **Language:** keep C# on .NET 10 for the shared core, with Avalonia for one app window on both platforms. On the Mac, a small helper written in Swift reads and operates windows. The Mac prototype confirms or changes this before Phase 1.
- **License:** stay MIT. Every bundled model and library is listed with its license. A missing entry, or one that bars commercial use or redistribution, blocks release.

## Phases and gates

| Phase | What the partners get | It passes when |
| --- | --- | --- |
| 0. Foundation | One-page design, app survey, measured speed and memory, and a throwaway prototype on each platform | The prototype does tasks 1, 2 and 5 in at least 2 of 3 runs each. **Windows: passed, 9 of 9.** Mac: [15 of 15 on GitHub's Macs](../../prototype/README.md#on-githubs-macs). Still to do: a run on the partner's Mac, and the VoiceOver check below |
| 1. Reliable single steps | A simple build to install on both: typed requests, status panel, stop, approvals, network blocking | 190 of 200 runs pass across [10 single-step tasks](single-step-tasks.md), none below 16 of 20. Stop works with the app frozen, and with each system's own assistive input. Tests pass with display scaling, two monitors, stolen focus, a protected window and a locked screen. A signed test installer opens on a clean computer. Another program can't start LocalSwim with its own request |
| 2. Short tasks and problems | The 12 tasks and the YouTube search, then problem solving with web search. The [small bar](#the-small-bar) with a readable log. Drawing on the screen, if there is time | At least 8 tasks pass 9 of 10. At least 3 of the first 4 problems are fixed in 9 of 10 tries, and the fifth always ends in an honest stop. 20 hostile pages, emails and documents, 10 runs each, cause no unapproved risky action. 5 impossible tasks end in an honest stop. Speed targets are met. The bar and log work by keyboard and screen reader, and Stop stays visible in every state. LocalSwim refuses every request to turn off protection, and stops at a virus warning |
| 3. Private beta | Signed installer with 5 to 10 testers, including one keyboard-only and one screen reader user | Clean computer to first task in 10 minutes, not counting the download, with Smart App Control on for Windows and Gatekeeper on for the Mac. Changed files stop it from starting, and faked clicks don't count as a yes where the system can tell. A yes given with common accessibility tools still counts |
| 4. Public v0.1 | Release, notes and public scorecard | On the exact signed build, at least 8 tasks pass 18 of 20, at least 3 of the first 4 problems are fixed in 18 of 20 tries, and the network test passes. Committee signs off |

- **Extra Phase 0 checks on the Mac:** the tasks run through the C# core and the Swift helper. Stop works while the model is busy and when the helper hangs. Missing permission gives a clear message. Permission survives an app update. One Avalonia window works with VoiceOver. The planted leak is stopped.
- **Each platform passes its own gate,** with its own runs. A pass on one never counts for the other.
- From Phase 1 on, a separate checker, not LocalSwim, judges every run. Any false claim of success or unsafe action means fix and rerun. Crashes and timeouts count as failures.
- Tasks that miss the mark are listed as "experimental".
- Voice waits for version 2. It ships when 95 of 100 spoken requests give the right action and target, spoken "stop" works 20 of 20 times within 1 s, and call audio triggers nothing in 20 tests.
- **When to stop:** three failed rounds of fixes at a gate, or an existing project that meets our scorecard, goes to the partners. They can cut scope, change approach, join that project or stop.

## Effort

**These estimates are from version 1.3. They don't include problem solving, web search, the small bar, drawing on the screen, skills or the safeguards for an infected computer,** so expect version 1 to take longer. We re-estimate once the [first problem-solving code](https://github.com/effuselabs/LocalSwim/pull/62) is fitted to the app.

They are estimates, not measurements. The Mac figures are the least certain, because so far only the prototype has run, and only on GitHub's Macs.

| Phase | Test PC running | Test Mac running | Time from the partner on Windows | Time from the partner on a Mac | Calendar |
| --- | --- | --- | --- | --- | --- |
| 0 | 5 to 10 h | 3 to 6 h | 3 to 4 h | 2 to 4 h | 1 week |
| 1 | 30 to 50 h | 20 to 35 h | 14 to 22 h | 6 to 12 h | 5 to 8 weeks |
| 2 | 40 to 75 h | 30 to 55 h | 15 to 23 h | 6 to 12 h | 4 to 7 weeks |
| 3 | 10 to 20 h | 10 to 20 h | 13 to 19 h | 4 to 8 h | 2 to 4 weeks |
| 4 | 5 h | 5 h | 5 to 7 h | 2 to 4 h | 1 week, then 2 to 5 for the Mac |
| **Total** | **90 to 160 h** | **68 to 121 h** | **50 to 75 h** | **20 to 40 h** | **Windows 13 to 21 weeks, Mac 15 to 26** |

AI agents write code quickly. Test runs, debugging and people's reviews set the pace.

### When does the Mac version ship?

The first option was chosen on 26 December 2026. The table above is based on it.

| Option | Windows v0.1 | Mac v0.1 | Trade-off |
| --- | --- | --- | --- |
| **Build both, release each when it passes** (chosen) | 13 to 21 weeks | 15 to 26 weeks | The partner on a Mac has a build from Phase 1. Windows ships about 2 to 3 weeks later than if built alone, but a failed Mac gate after Phase 1 starts doesn't delay it |
| Release both on the same day | 15 to 26 weeks | 15 to 26 weeks | One launch, but Windows waits for the Mac |
| Finish Windows, then start the Mac | 11 to 18 weeks | 19 to 31 weeks | Windows ships soonest, but the partner on a Mac waits months, and Windows habits get built into the core |

Windows signing costs about US$10 a month, or nothing if SignPath Foundation accepts the project. Apple's developer membership costs US$99 a year. An individual account shows that person's legal name as the publisher. An organization account needs a registered legal entity and a free D-U-N-S number. AI usage is not estimated.

## Testing and transparency

- **Every pull request:** formatting, types, unit tests, tests against a fake desktop app, secret and dependency scans, license check, and a no-network test with a stand-in model. A planted leak proves that test works. The pull request says what AI did and how it was checked.
- **On the test PC and the test Mac:** the real-model scorecard. Only a maintainer starts it, on reviewed code from the main branch.
- **When the partner's Mac is not available:** GitHub's Mac machines are free for public projects, so every change can be built and tested there with a stand-in model. They can grant Accessibility permission, and the Mac prototype runs there on every change. They have 7 GB of memory, too little to judge speed, so real scores come from the partner's Mac.
- **Rules for that Mac:** the person it belongs to agrees to each session and can stop it. Runs use a separate, non-administrator account with no Apple Account, personal files or sign-ins. It is never connected to GitHub as a test machine. Accessibility is granted only to the LocalSwim test app, never Terminal, and removed after each session. Published results contain no names, serial numbers or file paths.
- **Hardware:** support is claimed only where the full scorecard ran. AMD graphics cards, and cards with less memory than the test PC's, are "untested" until someone runs it on them. The private beta should include both.
- **Honest scores:** six extra tasks stay outside the repo and run only at release, so the AI can't tune to them. That score is published too.
- **Releases:** built by CI from a tag, with checksums, build provenance, a component list, test computer specs and raw results.
- **Release notes:** what's new, what works, what fails, how it was tested, and what AI did.
- **Decisions:** one short file each in `docs/decisions/`.

## Main risks

| Risk | What we do |
| --- | --- |
| Small models pick the wrong thing | Numbered choices, a check after each action, and a published list of what works |
| A web page or email gives it hostile instructions | Approvals in code, blocked password fields, hostile tests at the gate |
| Harmful software on the computer tries to use LocalSwim | [Five safeguards](#on-an-infected-computer). They make it harder, not impossible |
| We rebuild something that already works. An index listed 254 clones on 16 December | Check the leading projects against our scorecard before each phase, and tell the partners if one meets it |
| The design doesn't work on real apps | The Phase 0 prototype tests three tasks before the main build |
| One test computer per platform limits progress | Unattended runs in agreed hours, on a separate account |
| Mac results depend on one person's Mac | GitHub's Macs cover everyday checks. If that Mac becomes unavailable, rent one or pause Mac releases |
| The two versions drift apart | One shared core, and both platforms tested on every change |
| The name is used by other developer tools | Name search before spending on the brand |
