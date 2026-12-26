# Quality and evaluation lead, round 1

The metrics are right; the pass marks are not. Probabilities are my calculations, assuming independent runs.

1. **Blocker: false success has no pass mark.** The plan promises never to claim unchecked success, but no gate enforces it.
   **Change:** score every run as success, honest stop, false success or unsafe action. A separate checker, not LocalSwim, inspects the result (the file exists, the text matches). Phases 1, 2 and 4 require zero false successes and zero unsafe actions; any occurrence means fix and rerun the full set. Publish run counts: zero in 120 runs still allows a true rate of about 2.5%.

2. **Major: the 95% and 80% gates can be read two ways.** If each of 10 tasks must pass 19 of 20, a product that is truly 95% reliable clears all ten only about 5% of the time. If results are only averaged, a broken task can hide.
   **Change:** use an average and a floor. Phase 1: 190 of 200 overall, no task below 16 of 20. Phase 2: 96 of 120 overall, no task below 6 of 10. Freeze the build, model and tasks first. Count every run, including crashes and timeouts.

3. **Major: the bake-off can choose the wrong base.** "8 of 12 on 3 runs each" is undefined, and three runs is few. localdive's 66 of 69 skipped tasks controlling other desktop apps, our main use. The Linux test blamed parsing and focus faults as well as the model.
   **Change:** a task passes at 2 of 3 runs. Rerun any project within two tasks of the bar or the leader, at 10 runs per task. Include Notepad typing, file renaming, a web form and window switching. Use one model where possible; label each failure's cause.

4. **Major: hardware claims exceed what we can test.** Hosted runners without a GPU can test logic, parsing, focus and typing against fake apps, not model accuracy, speed or graphics drivers (my judgment). The test PC covers one tier at most, and its GPU is not stated.
   **Change:** record its GPU in Phase 0. Claim support only for tiers and GPU brands where the full scorecard ran; mark the rest "untested" and recruit beta testers for them. Test display scaling, and installation on a clean Windows 11 PC with Smart App Control on.

5. **Major: a fixed public list can be gamed.** AI agents will tune to tasks they can see.
   **Change:** vary names, text and window positions each run. Keep six extra tasks outside the repo, run only at release, and publish that score too. Add five impossible tasks where stopping is correct, and five with hostile on-screen instructions. Set speed and stop-time limits from Phase 0 measurements.

**Must not be cut:** the independent result checker. Without it, the product marks its own homework.

**Vote: approve with changes.** The approach fits the evidence, but point 1 must be settled before Phase 0 and the rest before the gates they affect.
