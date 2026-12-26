# Local AI engineer, round 2

## Round 1 points

1. **Models and memory: partly.** Model, processor-based speech and 1.5 GB free are in. No phase measures them.
2. **App versus model: resolved.**
3. **Speed: partly.** Targets exist, but no gate uses them.
4. **Wrong choices: resolved.**
5. **AMD: resolved.**

## Remaining changes

**1. Major: memory and speed can miss their targets and still pass.**
- Add to the Phase 0 result: "tier A memory and speed measured on the test PC, with speech running; targets reset from results".
- Add to the Phase 1 and 2 gates: "tier A speed targets met with 1.5 GB of graphics memory free; if not, change the model or raise the minimum".

**2. Major: Phase 1 needs protections that arrive in Phase 2.** Phase 1 demands zero unsafe actions and gives the partners a build, but confirmations are a Phase 2 result.
- Add "confirm list and confirmation box" to the Phase 1 result.
- In Phase 2, replace "confirmations, voice" with "voice, and confirmations tested across multi-step tasks".

**3. Minor: spoken "stop" contradicts the voice schedule.** Phase 1 must meet the stop target, but voice comes in Phase 2 and may miss v0.1.
- Add to the Stop bullet: "Spoken stop arrives and is tested with voice. The key, button and mouse must meet the target in Phase 1 and never depend on voice."

## Cut

- **Tiers B and C from v0.1.** Replace with: "v0.1 ships one model setup, tier A. Larger models come later." Each tier needs its own full scorecard.
- **The 20-run CI desktop test from Phase 0.** Move it to Phase 1.

## Vote

**Approve with changes.** Phase 0 can start once its measurement line is added; changes 2 and 3 are needed before Phase 1.
