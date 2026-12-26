# Open source analyst and skeptic, round 2

## My round 1 points

1. Option not to build: **resolved.** I read an empty "why LocalSwim" page as "join upstream".
2. Bake-off bias: **partly.** Fixes, reruns and failure causes are in; recording exact versions is not.
3. Weak evidence for a favourite: **resolved.** I count eight ordinary desktop tasks.
4. Licenses: **partly.** A missing entry blocks release, but a bad license does not.
5. Churn and stop rule: **resolved.**

## Remaining changes

1. **Major, contradiction: voice approval.** Voice "can never approve a risky action", yet a request naming the action counts as approval, and requests can be spoken. Call audio could change a setting.
   **Wording:** "Only a typed request can count as approval. A spoken request for anything on the confirm list always shows the box, answered by mouse, keyboard or screen reader."

2. **Major, contradiction: Phase 0 network.** Outbound traffic is blocked, but tasks 5 to 7 need web pages.
   **Wording:** "Web tasks use test pages served from the same PC, so outbound traffic stays blocked. Record each project's exact version, model and settings."

3. **Major: license rule.**
   **Wording:** "A missing entry, or a license that bars commercial use or redistribution, blocks release."

## Cut or move

- Cut tiers B and C from v0.1. Support is claimed only for tested hardware, and the test PC's card is unknown.
- Move the signing application and the 20-run CI proof to the start of Phase 1. Neither helps decide whether LocalSwim should exist, and "join" or "stop" would waste them.

## Vote

**Approve with changes.** Phase 0 is a cheap, fair test of whether to build at all. Change 2 is needed before it starts, change 1 before Phase 2, and change 3 before anything is released.
