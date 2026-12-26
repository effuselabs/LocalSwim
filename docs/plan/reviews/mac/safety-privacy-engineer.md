# Safety and privacy engineer, Mac change

The plan admits Mac blocking is unsolved, but no gate forces a solution. Evidence.md marks the firewall facts "not checked".

**1. Blocker: a Mac release could ship with promise 1 unenforced.** The verdict table also ignores the Mac gap.

- Table: "Yes on Windows, with firewall rules. Not yet proven on a Mac."
- Replace the last two sentences of "Blocking the internet" with: "Phase 0 must show a method that stops a planted leak from the controller, the Swift helper and the app window. Without one, Mac Phase 1 does not start unless Jeremy accepts a weaker, written promise. No public Mac release claims promise 1 unless blocking is enforced on the signed build."

**2. Major: the collaborator's personal Mac needs firm rules from the first run.** Add to "On the test PC and the test Mac":

"From the first prototype run, the collaborator agrees to each session and can stop it. Runs use a separate, non-administrator account with no Apple Account, personal files or sign-ins. The Mac is never a GitHub runner. Accessibility is granted only to the LocalSwim test app, never Terminal, and removed after each session. Published results contain no names, serial numbers or file paths."

**3. Major: Accessibility lets the helper control other apps, not just approved ones.** Another program could borrow that power (my judgment). Add to "Permission":

"The Swift helper accepts commands only from LocalSwim's own signed controller, and tests prove it refuses any other program. It touches only the task's window. If permission is missing or withdrawn, it stops and never reports success."

**Must not be cut:** the planted-leak test, run separately on each platform.

**Vote: approve with changes.** The privacy promise must be enforced or openly narrowed before release.
