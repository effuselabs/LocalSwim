# 8. Safeguards for an infected computer

**Decided:** 31 December 2026, in [issue 68](https://github.com/effuselabs/LocalSwim/issues/68)

**Decision:** LocalSwim gets five safeguards, all in version 1.

| Safeguard | When |
| --- | --- |
| 1. It takes orders only from the person, typed in its own window | Phase 1 |
| 2. The approval box ignores clicks made by another program, where the system can tell | Can come later in version 1. Planned for Phase 3 |
| 3. It checks its own files and the AI model at start, and doesn't start if they were changed | Can come later in version 1. Planned for Phase 3 |
| 4. It never turns off antivirus, the firewall or other security settings, even if asked | Phase 2 |
| 5. It stops when it looks like an infection, says it can't clean the computer, and points to help that can | Phase 2 |

**Why:** harmful software shouldn't be able to use LocalSwim easily, and LocalSwim shouldn't pretend it can clean an infection.

**The limit:** no app can fully protect itself on an infected computer. This makes misuse harder, not impossible, and our docs say so.

**What follows**

- Safeguard 2 must be tested with screen readers, on-screen keyboards and voice control. What a Mac allows still has to be checked.
- Safeguard 3 needs app signing.
- [The plan](../plan/README.md#on-an-infected-computer) has the full wording.
