# 4. How LocalSwim is kept offline on a Mac

**Decided:** 29 December 2026, in [issue 23](https://github.com/effuselabs/LocalSwim/issues/23)

**Decision:** use Apple's App Sandbox for the controller and the AI model, and our own sandbox for the helper only.

**Why:** Apple supports App Sandbox, but an app inside it can't operate other apps, and the helper has to. This keeps every part blocked and uses the supported way wherever it works.

**What follows**

- The leak test runs on every change.
- LocalSwim refuses to start if the block can't be applied.
- A macOS update could still break the helper's block. A supported way for the helper is worth looking for later.
- The main Mac build (Phase 1) can start.

**Options we passed on:** our own sandbox for every part, no block on the helper, and looking for another way before starting.
