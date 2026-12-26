# Voice and interaction designer, round 2

## Round 1 points

1. Waiting: **partly**. The status panel is in, but not its states, the 5-second explanation or a gate.
2. Stopping: **partly**. No test with assistive input.
3. Voice: **mostly resolved**. Handling of unclear speech is missing.
4. Confirmations and errors: **partly**. Confirmations are good; failure messages are undefined.
5. First run: **resolved**.

## Remaining changes

**1. Major: two approval rules conflict.** Voice "can never approve a risky action", yet a request that names an action counts as approval, even if spoken and misheard. Add after that rule:
> "This applies to typed requests, or spoken ones whose transcript the user has confirmed by keyboard, mouse or assistive input. Speech alone never approves."

**2. Major: stop rules conflict with approval and phasing.** Moving the mouse stops the task, so reaching for "Yes" could cancel it. Spoken stop is promised, but voice arrives in Phase 2 and may miss v0.1. Add to Stop:
> "While LocalSwim waits for an answer, mouse movement does not cancel the task. Spoken stop ships with voice; the key and button must meet the target without it. Phase 1 tests stopping with On-Screen Keyboard and Voice Access."

**3. Major: waits and failures lack a pass mark.** Add to the Phase 1 gate:
> "The panel acknowledges every request within 0.3 s and shows listening, thinking, acting, waiting for you, stopped, done or failed. After 5 s it says what it is waiting for. Every failure says what happened, what already changed and what to do next. All of it works by keyboard and screen reader."

## Cut

Tiers B and C from v0.1. One tested model setup is enough.

## Vote

**Approve with changes.** Phase 0 can start; fix these before Phase 1.
