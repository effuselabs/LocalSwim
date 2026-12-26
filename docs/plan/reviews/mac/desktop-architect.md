# Desktop systems architect, Mac change

The shared C# core, Avalonia and a Swift helper are the right choice, in my judgment.

**1. Major: the core still assumes Windows.** `OptionBuilder`, `SafetyRules` and `StepLoop` name Notepad and Windows control types. The overwrite check expects a full path in the Save box. Mac Save boxes normally separate name and folder (my knowledge, untested). Replace the first two sentences of "One shared core" with:

> The shared core calls no Windows functions, but still assumes Notepad, Windows control names and Windows Save boxes. The Mac prototype moves those assumptions into each platform's layer, and the Windows tests must still pass.

**2. Major: the Mac gate misses the hard parts.** Add to the Phase 0 gate:

> On the Mac, the tasks run through the C# core and Swift helper. Stop works while the model is busy and when the helper hangs. Missing permission gives a clear message, never a false success. Permission survives an app update. One Avalonia window works with VoiceOver.

**3. Major: the documents disagree.** The Swift helper operates apps, not the controller. `design.md` still covers Windows only. Replace "The controller can't, because..." with:

> The Swift helper can't, because sandboxed apps are not allowed to operate other apps. Phase 0 tests whether the controller can be sandboxed.

Replace "It covers v0.1 on Windows 11." in `design.md` with:

> It covers v0.1 on Windows 11 and Apple silicon Macs. On a Mac, one more program, the Swift helper, reads and operates windows. If it fails, the controller stops.

**Must not be cut:** the Mac prototype before Phase 1.

**Vote: approve with changes.** The structure is sound, but the core is less portable than the plan says.
