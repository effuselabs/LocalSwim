# Delivery and release engineer, round 1

**1. Major: "AI working time" hides the real cost.** Agents write code in minutes. Test runs, debugging and the partners' review set the pace. One pass of the gates is 108 runs (Phase 0), 200 (Phase 1) and 120 (Phase 2). At about a minute each, near NanoSkydive's reported 57.6 s median, that is 2 to 3.5 hours per pass, before failures and repeats.

*Change:* use this table. Figures are my judgment; correct them after Phase 0. Writing code is under a day in every phase.

| Phase | Test PC busy | Partners' time | Calendar |
| --- | --- | --- | --- |
| 0 | 10-15 h | 4-6 h | 1 week |
| 1 | 15-30 h | 5-8 h | 1-2 weeks |
| 2 | 30-60 h | 8-12 h | 2-4 weeks |
| 3 | 10-20 h | 10-15 h | 2-4 weeks |
| 4 | 5 h | 3-4 h | 1 week |
| Total | 70-130 h | 30-45 h | 7-12 weeks |

If a gate fails after three fix-and-retest rounds, the partners choose: cut scope, change base or stop.

**2. Major: The test PC is the critical path.** Its graphics card is not recorded, nobody can use it during runs, and it can't represent all three hardware tiers.

*Change:* before Phase 0, record its specs, agree unattended test hours, and set up a separate Windows account without personal files or sign-ins. Automate task reset and scoring. Name who supplies the other tiers, or list them as untested. Only a maintainer may start jobs there, never an outside pull request.

**3. Major: signing starts too late, and updates are missing.** Azure signing doesn't clear the SmartScreen warning at once, and Opensky reportedly crashes under Smart App Control. The plan never says how users get fixes.

*Change:* choose and apply for signing in Phase 0. Test a signed "hello" installer on a clean PC in Phase 1. In v0.1, updates happen only when the user clicks, and the privacy promise says so.

**4. Major: a stranger can't trace a release.** A scorecard doesn't show which build was tested.

*Change:* build releases only in CI from a tagged commit. Publish file and model checksums, build provenance, a component list, test PC specs, raw results including failures, and the approver.

**5. Minor: CI relies on an unproven assumption.** Hosted Windows runners may not drive a desktop reliably, and standard ones have no graphics card (my judgment).

*Change:* in Phase 0, prove one fake-desktop test passes there 20 times in a row. If not, move that layer to the test PC and add the hours. Repeat the no-network test with the real model before each release.

**Must not be cut:** the real-hardware scorecard, run on the exact signed installer before every release.

**Vote: approve with changes.** The sequence is sound, but the estimates and release path need these fixes before the partners commit their time.
