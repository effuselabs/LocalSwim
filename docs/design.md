# Design

One page on how LocalSwim is put together. It covers v0.1 on Windows 11 and Apple silicon Macs. The details below describe Windows, the only platform tried so far. On a Mac, one more program, a Swift helper, reads and operates windows. If it fails, the controller stops. See [what is different on a Mac](plan/README.md#what-is-different-on-a-mac). The [prototype](../prototype/README.md) tries the risky parts of it.

## Four programs

They run separately, so one can fail without taking the others down.

| Program | What it does | If it fails |
| --- | --- | --- |
| **App window** | Takes the request, shows the next action, asks for approval, always shows Stop | The controller stops at the next step |
| **Controller** | Reads the target window, applies the safety rules, acts, checks the result | The watchdog releases keys, and the app window says what had already changed |
| **Model server** | llama.cpp. Picks one option from a numbered list | The controller stops and says so |
| **Stop watchdog** | Watches the stop key and the mouse. Ends the controller if it does not stop in time | The controller refuses to act without it |

The app window and controller talk over a named pipe that only the same Windows user can open. The model server listens on `127.0.0.1` only, with a new random key each session. A fifth program, the downloader, runs only when the user starts it, and is the only one the firewall lets out.

## One step

1. **Read** the window through Windows UI Automation. Only the window LocalSwim opened, and its own dialogs, are ever read or touched.
2. **List** what can be done as numbered options, always including "ask the user" and "none of these fits". Password fields are never listed.
3. **Pick.** The model answers with one number. If the action needs text, a second question asks which of the values the user put in quotes belongs there, or none. Code copies the value, so the model can't mistype a name or path. A used value leaves the list.
4. **Check the rules**, in code. The model's reasoning is never an input. Result: allow, ask the user, or block.
5. **Check the target** is still there, then act. Keys are sent one at a time, each pressed and released together, so a stop never leaves one held.
6. **Read again** and confirm the effect: the field holds the text, the file is on disk. If nothing happened, try once more. If it may have worked, don't repeat it.

"Finished" is only accepted when every quoted value was used, every named file exists, and the file holds what was typed.

## Choices

| Choice | Why | Cost |
| --- | --- | --- |
| C# on .NET 10 | Direct access to UI Automation and accessible windows, and one self-contained download | The Mac needs its own window control code. The rules and step loop are shared, once their Windows assumptions move out |
| FlaUI for UI Automation | MIT, and saves writing the Windows interface code ourselves | One dependency to watch |
| Numbered options, not free-form commands | Other projects lost many steps to replies they could not read | The model can only do what the list offers |
| Edge with its own empty profile | None of the user's sign-ins are exposed to a mistake | Tasks that need a signed-in site don't work yet |
| Separate checker | LocalSwim can't mark its own work | Each new task needs its own check |

## Not settled

- **Requests without quotes.** The prototype's trials put each value in quotes. People won't. Phase 1 needs a step that finds the values in ordinary wording, and shows them to the user.
- **Apps that don't expose their controls.** In the [survey on the test PC](../prototype/README.md#app-survey), 8 of 11 apps named nearly all their controls, so vision stays the fallback. Some apps show their controls only after being asked twice, so ask again before giving up on one.
- **Speed.** Measured on the test PC only: a median of [0.3 s of model time per step](../prototype/README.md#results). Smaller PCs and Macs are not measured yet.
