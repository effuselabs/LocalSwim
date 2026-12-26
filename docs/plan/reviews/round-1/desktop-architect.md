# Desktop systems architect, round 1

The core loop is right: read the window's controls, let the model pick from a numbered list, act, then check. Uncited points are my judgment.

## Points

**1. Blocker for Phase 1, not Phase 0: the software's shape is missing.** The draft names no language or framework, and does not say which parts run separately. If the stop control shares a process with the model or the window, a freeze disables it. Adding that later means a rewrite.
*Change:* add a one-page design with four parts: app window, controller (safety rules and actions), model server, and an independent stop watchdog. It must work even when the others hang. Decide the language when the base is chosen.

**2. Major: the bake-off measures the wrong thing for "extend".** A pass count mixes model quality with code quality, and the candidates span Python, Electron and Rust. The best score in the independent test was 2 of 4, so 8 of 12 may leave no winner.
*Change:* where possible, run every project with the same local model. Count a task only if it passes all 3 runs. Label each failure as model, control reading, input or crash. Add a short code check: can we replace its model layer, enforce our safety rules in one place, remove cloud code and package it? Extend only if both pass.

**3. Major: Windows' hard boundaries are not designed for.** One coordinate fix took an agent from 6 to 20 of 24 runs, and a focus check paused Opensky every time (evidence.md). Admin windows are a non-goal, but Windows can silently ignore input sent to them, so the app may think it acted.
*Change:* add Phase 1 tests for 100%, 150% and mixed scaling, two monitors, a window stealing focus, an admin window and a locked screen. Before every action, recheck that the target window and control are still there. If blocked, stop and say why.

**4. Major: we don't know how many real apps expose usable controls.** The vision fallback could become the main path, and it is slower: 1.14 to 4.94 s per pointing step on an M3 Max (evidence.md).
*Change:* in Phase 0, survey about 10 apps the partners use. Record whether the needed controls appear and how long reading takes. Use this to choose the 12 tasks and place vision in Phase 1 or 2.

**5. Minor: input rules need detail.** The app must tell its own mouse and keyboard activity from the person's, or it will pause itself. Esc twice also sends Esc to the open app, which may close a dialog.
*Change:* tag our own input, prefer direct control commands over simulated clicks, and use a dedicated stop shortcut plus an always-visible Stop button.

## Must not be cut

Re-reading the screen and checking after every action.

## Vote

**Approve with changes.** The approach is sound. Phase 0 can start once points 2 and 4 are added; Phase 1 should wait for point 1.
