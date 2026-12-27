# Design

One page on how LocalSwim is put together. It covers v0.1 on Windows 11 and Apple silicon Macs. The details below describe Windows. [On a Mac](#on-a-mac) lists what changes there. The [prototype](../prototype/README.md) tries the risky parts of it.

## Four programs

They run separately, so one can fail without taking the others down.

| Program | What it does | If it fails |
| --- | --- | --- |
| **App window** | Takes the request, shows the next action, asks for approval, always shows Stop | The controller stops at the next step |
| **Controller** | Reads the target window, applies the safety rules, acts, checks the result | The watchdog releases keys, and the app window says what had already changed |
| **Model server** | llama.cpp. Picks one option from a numbered list | The controller stops and says so |
| **Stop watchdog** | Watches the stop key and the mouse. Ends the controller if it does not stop in time | The controller refuses to act without it |

The app window starts the controller, and the controller starts the watchdog. They talk over private pipes that only those programs hold, so no other program can join in. The model server listens on `127.0.0.1` only, with a new random key each session. A fifth program, the downloader, runs only when the user starts it, and is the only one the firewall lets out. It fetches one file and keeps it only if its checksum matches.

**The firewall rules on Windows** block each LocalSwim program in both directions. A small setup program adds them, which needs an administrator. The window and the controller both check them, and LocalSwim won't start a task without them. Two things a rule for one program can't stop:

- **Name lookups,** because Windows itself sends them. LocalSwim's own code never looks up a name. A tampered part could hide a few words in one.
- **Programs that LocalSwim starts,** such as Edge, because they are not LocalSwim. The model server can't start any program.

## On a Mac

The [Mac prototype](../prototype/README.md#on-githubs-macs) has been tried only on GitHub's Macs. The controller, rules and step loop are the same code as on Windows. Around them:

- **A helper, written in Swift,** reads and operates windows through the Accessibility API. It takes orders only over a private pipe from the program that started it. If it fails or hangs, the controller stops.
- **A small launcher** starts the controller and the helper, opens the apps they ask for, and watches for a stop. It is the only part not blocked from the network.
- **The network block** is applied by each part to itself before it does anything, and can't be undone. If it can't be applied, LocalSwim doesn't start.
- **The model server has no network address.** The controller reaches it through a file that only the user can open.
- **Permission is checked before every action,** by a freshly started program. One that is already running keeps being told it has permission after losing it.

## Before the first step

People don't put every name in quotes, so LocalSwim finds the values first:

1. **The model points** at words in the request that name a file or folder, or that have to be typed. Nothing on screen has been read yet, so no page or file can influence it.
2. **Code checks** that those words are really in the request, and drops the rest. The person's own quotes always win.
3. **Code works out the details:** the full path of "my Documents", a missing `.txt`, and which of two names is the file that exists. If something could mean two things, it stops and asks.
4. **The person confirms** anything they did not put in quotes, with full paths shown.

The steps below then work from the request with every value written out in quotes.

## One step

1. **Read** the window through Windows UI Automation. Only the window LocalSwim opened, and its own dialogs, are ever read or touched.
2. **List** what can be done as numbered options, always including "ask the user" and "none of these fits". Password fields are never listed.
3. **Pick.** The model answers with one number. If the action needs text, a second question asks which of the values the user put in quotes belongs there, or none. Code copies the value, so the model can't mistype a name or path. A used value leaves the list. If the pick is a button or choice that the request doesn't name, a third question asks whether the request asks for it. On a No, LocalSwim leaves it alone and says so at the end. On a Yes, the rules below still apply.
4. **Check the rules**, in code. The model's reasoning is never an input. Result: allow, ask the user, or block.
5. **Check the target** is still there, then act. Keys are sent one at a time, each pressed and released together, so a stop never leaves one held.
6. **Read again** and confirm the effect: the field holds the text, the file is on disk. If nothing happened, try once more. If it may have worked, don't repeat it.

"Finished" is only accepted when every quoted value was used, every named file exists, and the file holds what was typed.

## Choices

| Choice | Why | Cost |
| --- | --- | --- |
| C# on .NET 10 | Direct access to UI Automation and accessible windows, and one self-contained download | The Mac needs its own window control code, in Swift. The rules and step loop are shared |
| FlaUI for UI Automation | MIT, and saves writing the Windows interface code ourselves | One dependency to watch |
| Numbered options, not free-form commands | Other projects lost many steps to replies they could not read | The model can only do what the list offers |
| Edge with its own empty profile | None of the user's sign-ins are exposed to a mistake | Tasks that need a signed-in site don't work yet |
| Separate checker | LocalSwim can't mark its own work | Each new task needs its own check |

## Not settled

- **Apps that don't expose their controls.** In the [survey on the test PC](../prototype/README.md#app-survey), 8 of 11 apps named nearly all their controls, so vision stays the fallback. Some apps show their controls only after being asked twice, so ask again before giving up on one.
- **Requests that only imply a step.** Asked to "sign me up" on a page, the 4B model filled in the name and said it was finished, without pressing the button that sends it.
- **Blocking the internet on a Mac.** The prototype's block works, but Apple doesn't support it in other companies' apps. See [the options](plan/README.md#what-is-different-on-a-mac).
- **Speed.** Measured on the test PC only: a median of [0.3 s of model time per step](../prototype/README.md#results). Smaller PCs and Macs are not measured yet.
