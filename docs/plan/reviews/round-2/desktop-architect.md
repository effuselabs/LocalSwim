# Desktop systems architect, round 2

All points are my judgment.

## Round 1 points

1. Software shape: **partly**. How the watchdog stops input is missing.
2. Fair bake-off: **resolved**.
3. Windows boundaries: **partly**. Several tests are missing.
4. App survey: **resolved**.
5. Input rules: **partly**. Nothing separates our input from the user's.

## Remaining changes

**1. Major: approval contradicts itself.** Voice "can never approve a risky action", yet a request naming the action counts as approval, and requests can be spoken.
*Replace the confirm rule's last sentence with:* "A typed request that plainly names the action and target approves that one action, matched by code, never the model. Spoken requests always get the box. Send, submit, delete, overwrite, buy, install and commands always ask."

**2. Major: stop needs a mechanism.** Stopping mid-typing or mid-drag can leave a key or button held down.
*Add to Stop:* "Input is sent in small steps that check a stop flag owned by the watchdog. If the controller hangs, the watchdog ends it and releases held keys and buttons. LocalSwim tags its own input so it does not pause itself."

**3. Major: the Phase 1 gate is vague and includes spoken stop before voice exists.**
*Replace "stop target met, display scaling and focus tests pass" with:* "key, button and mouse stop targets met, even with controller and model frozen; tests pass at 100%, 150% and mixed scaling, on two monitors, and with stolen focus, an admin window and a locked screen. Blocked actions stop with a reason. Spoken stop is tested in Phase 2."

## Cut

Tiers B and C from v0.1. Only tested hardware can be claimed, so they add work without a promise.

## Vote

**Approve with changes.** Phase 0 can start now; Phase 1 needs these changes first.
