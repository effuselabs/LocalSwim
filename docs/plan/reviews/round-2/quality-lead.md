# Quality and evaluation lead, round 2

## Round 1 points

1. False success: **resolved.**
2. Pass marks: **partly.** Average and floor added; counting rules missing.
3. Bake-off: **mostly resolved.** "Close" is undefined; use "within two tasks of the leader".
4. Hardware claims: **resolved.**
5. Gaming: **partly.** The held-back tasks must stay outside the repo.

## Remaining changes

Probabilities are my calculations, assuming independent runs. New marks are my judgment.

**1. Major: approval rules contradict.** Voice "can never approve", yet a spoken request naming an action counts as approval.
*Wording:* "Only a typed request can pre-approve a change of setting, overwrite, text move or address. A spoken one still gets the box. Unknown actions always ask."

**2. Major: "supported" is too easy to earn.** A task that truly works 80% of the time passes 9 of 10 about 38% of the time, and retries raise that. Phase 4 has no pass mark.
*Wording, Phase 4 gate:* "On the frozen, signed build, each supported task passes 18 of 20 fresh runs, or becomes experimental. At least 8 must remain. Crashes and timeouts count as failures; no run is dropped." This cuts the 80% task's chance to about 21%.

**3. Major: speed and voice are never gated.**
*Wording, Phase 2 gate:* "Speed targets, reset once after Phase 0, are met. Voice ships only if 95 of 100 spoken requests give the right action and target, spoken stop works 20 of 20 times within 1 s, and call audio triggers no action in 20 tests."

## Cut

Tiers B and C from v0.1. Test only the tier the test PC fits.

## Vote

**Approve with changes.** Phase 0 can start now; settle change 1 before Phase 1, and changes 2 and 3 before Phase 2.
