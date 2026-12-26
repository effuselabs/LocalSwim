# LocalSwim solution and development plan, draft 0.2

Revised after committee round 1. Facts are in evidence.md.

## Verdict
Doable, with a narrower promise than Skydive. Expect seconds per step, not instant, on a PC with a capable graphics card. A private assistant that reliably does short everyday tasks is realistic. Matching Skydive's speed or its long multi-app jobs on local models is not, today.

## Promise
1. After setup, LocalSwim's own programs send nothing off the computer. Apps it operates, such as a browser, still use the network. Updates are checked only when the user clicks.
2. One installer, no account, no config files, no model shopping. Unsuitable PCs are told so before the model download.
3. It finishes the tasks on its supported list, checks the result, and says plainly when it stopped or failed.
4. It can always be stopped, and risky actions need approval.

Not in v0.1: long unattended jobs, wake word, Mac and Linux, games and drawing, CPU-only PCs, admin windows, payments, passwords.

## Assumptions, until confirmed
Windows 11 first, on the test PC. Provisional minimum 8 GB graphics memory and 16 GB RAM. Graphics card brand unknown.

## The 12 tasks (the partners approve before Phase 0 testing)
1 Type a note in Notepad and save it. 2 Rename a file. 3 Make a folder and move three files into it. 4 Find a file by name and open it. 5 Fill in a web form and stop before submitting. 6 Open a web page and answer a question about it. 7 Copy a paragraph from a web page into a document. 8 Add rows and a total to a spreadsheet. 9 Change a Windows setting. 10 Draft an email reply and leave it unsent. 11 Work something out in Calculator and put it in a note. 12 Put two windows side by side.
Eight are ordinary desktop apps, not a browser. Names, text and window positions vary each run.

## Solution
Four separate parts: app window, controller (safety rules and actions), model server, and an independent stop watchdog that works even if the others hang.
Loop: request -> read the window's controls through Windows UI Automation -> small model picks from a numbered list that always includes "none of these" and "ask the user" -> safety rules in code -> recheck the target is still there -> act -> re-read and check in code -> continue, retry once, or stop and explain. Never auto-retry an action that may have taken effect. Steps per task are capped.
- Simple commands use no model.
- Vision is used only when a control is not exposed. An app survey in Phase 0 decides how early it is needed.
- Bundled llama.cpp server on loopback with a random per-session key; pinned model files with checksums.
- Tier A (8 GB): one Qwen3-VL 2B or 4B for choosing and seeing, speech on the processor, 1.5 GB kept free. Tier B (16 GB) and C (24 GB): larger models only if they beat tier A on the scorecard. Provisional speed: median 3 s or less per model step, slowest 5% 8 s or less.
- Status panel: acknowledges within 0.3 s, names the next action and target, always shows Stop.
- Stop: configurable key, large button, spoken "stop" during a task, or moving the mouse. No new action within 250 ms (spoken: 1 s). Never resumes unasked.
- Voice: hold or press-once to talk, local speech to text, transcript shown. Voice can never approve a risky action. Everything also works by text and keyboard.
- Confirm list in code: send, submit, delete, overwrite, buy, install, run a command, change settings, move text between apps or sites, open an address the user did not give, and anything unknown. The box states action, target and consequence and defaults to No. LocalSwim cannot click it. If the user's request itself plainly names the action (for example "change the setting", "copy this paragraph"), it counts as approval for that one action, except send, submit, delete, buy, install and commands, which always ask.
- Privacy enforced: firewall rules block outbound traffic from every part except the setup downloader. Tests watch idle, crash and update, and include a planted leak. No audio or screenshots saved. Log holds action types, not typed text, deleted after 7 days.

## Build, extend or join
No favourite until tested. Phase 0 runs localdive, Opensky and DeskDive in a separate Windows account with dummy files, cloud modes off and outbound traffic blocked. Each runs with its default model and one shared model where possible, 3 runs per task, pass = 2 of 3; close results rerun at 10. Failures are labelled model, reading, input, focus or crash. A code check asks if we can swap the model layer, enforce safety in one place, remove cloud code and package it. The best one gets two days of fixes and a rerun.
Outcomes: use or join an existing project; extend it; build a thin core; stop. Build only if failures come from the design. A one-page "why LocalSwim" must name something upstream won't accept.
License: stay MIT for now. If we extend localdive (Apache-2.0), move the whole project to Apache-2.0. DiveMakeup is excluded while its license is disputed. Every bundled model and library is listed with its license; a missing entry blocks release.

## Phases and gates
| Phase | Result | Gate |
| 0 Prove it | PC specs, test account, 12 tasks approved, bake-off, app survey, automated reset and scoring, signing applied for, CI desktop test proven 20 times | The partners pick one of the four outcomes |
| 1 Reliable single steps | text input, 10 single-step tasks, status panel, stop, first-run sketch, simple installable build for the partners | 190 of 200 runs, no task below 16 of 20, stop target met, display scaling and focus tests pass |
| 2 Short tasks | the 12 tasks, confirmations, voice | at least 8 tasks pass 9 of 10 and are "supported", the rest "experimental"; 20 hostile tests x10 with zero unapproved risky actions; 5 impossible tasks end in an honest stop |
| 3 Private beta | signed installer, 5-10 testers incl. keyboard-only and screen reader | clean PC to first task in 10 min excluding download; Smart App Control on |
| 4 Public v0.1 | release notes, public scorecard incl. failures and 6 held-back tasks | committee sign-off on the exact signed build |
Every phase from 1: zero false successes and zero unsafe actions, judged by a separate checker. Any one means fix and rerun.
Voice does not hold v0.1: if it misses its tests, v0.1 ships with text and voice follows.
Stop rule: three failed fix rounds at a gate, or an existing project meeting our scorecard, goes to the partners: cut scope, change base, join upstream or stop.

## Effort (extend route)
| Phase | Test PC | Partners' time | Calendar |
| 0 | 10-15 h | 4-6 h | 1 week |
| 1 | 15-30 h | 5-8 h | 1-2 weeks |
| 2 | 30-60 h | 8-12 h | 2-4 weeks |
| 3 | 10-20 h | 10-15 h | 2-4 weeks |
| 4 | 5 h | 3-4 h | 1 week |
Total 70-130 test hours, 30-45 h of people's time, 7-12 weeks. Building our own core adds about 3-5 weeks and 10-15 h (judgment). AI writes the code in under a day per phase; testing and review set the pace. Re-estimate after Phase 0. Cash: signing about US$10 a month or free via SignPath; AI usage not estimated.

## Testing and CI
Every pull request: lint, types, unit, fake-desktop tests, secret and dependency scan, license check, no-network test with a stub model. Real-model scorecard on the test PC, maintainer-started, main branch only. Support is claimed only for hardware where the full scorecard ran.
Releases are built in CI from a tag, with checksums, provenance, component list, test PC specs and raw results. Release notes: what's new, what works, what fails, how it was tested, what AI did. Decisions logged in docs/decisions.

## Risks
Small models misfire; hostile screens; test PC availability; 254 rivals and upstream churn (pin a version, review every two weeks, offer fixes back); AMD unproven (experimental until tested); name already used by other developer tools.
