# Phase 0 prototype

A throwaway test of the [design](../docs/design.md). It tries three of the 12 test tasks: write and save a note (1), rename a file (2), and fill in a web form without submitting it (5).

**This is not a release.** Don't use it for real work.

## Run it on a Windows PC

You need 64-bit Windows 11 and about 5 GB of free disk space.

1. Download `localswim-phase0-win-x64` from the latest [Prototype run](https://github.com/effuselabs/LocalSwim/actions/workflows/prototype.yml) and unzip it.
2. Save your work and close Notepad. The checker closes Notepad after every run. A separate Windows account is safer still.
3. In PowerShell, in that folder:

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\phase0.ps1
   ```

The first run downloads llama.cpp and the 4B model (2.5 GB) and checks both against their published checksums. Then hands off: it opens Notepad, a folder and Edge nine times. **Esc or moving the mouse stops the current run.** Add `-Model 2B` for the smaller model.

Results go in `results\`: `results.md` to read, `pc.json` with the PC's graphics card and memory, and a folder per run. They hold only made-up data and your PC's specs, though logs include folder paths, which can contain your Windows user name.

To see how many controls your open apps expose, open about ten and run `.\app\localswim.exe survey`. It prints counts and app names, never titles or text. Run it twice, with the windows open and not minimized, because some apps show their controls only the second time.

## Run it on a Mac

Read the [rules for testing on someone's own Mac](../docs/plan/README.md#testing-and-transparency) first. You need an Apple silicon Mac with macOS 26, about 5 GB of free disk space, and Google Chrome or Microsoft Edge. Safari can't be opened with an empty profile, so it isn't supported. A separate account without administrator rights is safest.

1. Download `localswim-phase0-mac-arm64` from the latest [Mac prototype run](https://github.com/effuselabs/LocalSwim/actions/workflows/mac-prototype.yml) and unpack it into a new folder.
2. This build isn't signed by a registered Apple developer, so macOS refuses to open it. To allow only this folder, open Terminal in it and run:

   ```bash
   xattr -dr com.apple.quarantine .
   ```

3. In System Settings, Privacy & Security, Accessibility, add `LocalSwim.app` and turn it on. This may ask for an administrator's password. Never turn on Terminal. Each new download needs this again.
4. Save your work, then run:

   ```bash
   ./phase0.sh
   ```

macOS also asks once whether the checker may control Finder. It needs that to close the folders it opened. The rest works as on Windows: the same models, the same stop, and results in `results/`. Add `--model 2B` for the smaller model.

**Afterwards,** remove LocalSwim from the Accessibility list and delete the folder.

## Instant commands

Four kinds of request need no model, so they work without the model download. The whole request must match:

| Type | What it does |
| --- | --- |
| `open Calculator` | Opens an app from a short list: Notepad, Calculator, File Explorer, Settings and Paint on Windows. TextEdit, Calculator, Finder, System Settings, Mail, Calendar, Notes and Safari on a Mac |
| `go to example.com` | Opens that address |
| `search YouTube for jazz` | Opens YouTube's results |
| `search the web for jazz` | Opens DuckDuckGo's results |

```bash
LocalSwim.app/Contents/MacOS/LocalSwim run --request "open Calculator"
```

On Windows, use `app\localswim.exe run --request "open Calculator"`. A search sends the words you typed to that website. "Search for my tax return" could mean files, so it is not treated as a web search.

**Not tried on a real Mac or PC yet.** Only the shared code has been tested.

## Trying another way

When a way doesn't work, LocalSwim notes it, doesn't offer its last step again, and tries another, up to three ways. Then it stops and lists what it tried. It doesn't try again after a No, a stop, a step that may have half happened, or a request with quoted values that was partly done.

- **Is it fixed?** Without quoted values, code can't tell. LocalSwim asks the person, and never claims success when nobody can answer. That is always the case on a Mac until there is an app window.
- **Web search is not connected yet.** The loop can use one, and asks once per job. The part that opens the results and reads them has to be written for each system.
- **Private details.** Code removes quoted values, web and email addresses, paths, file names and long numbers from the search words. It asks again if a word came from the screen. Names of people in the request are left to the model, so the person should read the words before saying yes.

On 26 December 2026 both models wrote searches for 15 made-up problems, such as "the wifi thing is gone from the top of my screen". One AI read the results, so treat this as a first look:

| Model | Usable searches |
| --- | --- |
| 4B | 15 of 15 |
| 2B | 12 of 15. One was copied from an example in the instructions |

With rules and no examples, the 2B model copied the rules into almost every search. These were 4-bit files from Docker Hub, not the ones this prototype downloads.

## Results

**The prototype passed the plan's test: 9 of 9 runs on the test PC**, on 25 December 2026, Winnipeg time. The gate was 2 of 3 for each task.

| On the test PC, 4B model | Measured | Target |
| --- | --- | --- |
| Tasks 1, 2 and 5 | 3 of 3 each | 2 of 3 each |
| Model time per step, median | 0.3 s | 3 s or less |
| Model time per step, slowest 5% | above 1.4 s | 8 s or less |
| Graphics memory left free | 4.7 GB | 1.5 GB |

- **PC:** RTX 5080 (16 GB), Ryzen 7 9800X3D, 32 GB RAM, Windows 11 Home, llama.cpp b13718 on Vulkan.
- **Whole jobs** took 6 to 11 s including loading the model, except the first, at 21 s.
- **Memory:** the model used 3.7 GB, all on the RTX 5080. This was measured in a separate load with the same settings, with other apps using 7.8 GB.
- **For the design:** llama.cpp reported 15.2 GB free when the driver showed about 8.5 GB. Don't rely on its figure to decide which model fits.

### App survey

On 26 December 2026, Winnipeg time, the survey counted the buttons, fields and links it could see in 11 everyday apps on the test PC. This only shows whether LocalSwim can see the controls, not whether it can use them.

| What it saw | Apps |
| --- | --- |
| At least 88% of controls have a name | 8 |
| It sees controls, but only about 1 in 10 has a name | 1 |
| No controls | 2 |

- **Asking once is not enough.** Five of the 8 showed 0 to 5 controls the first time, and 63 to 297 a few minutes later. Either the first survey prompted them to show their controls, or their windows were minimized. We didn't record which.
- **"No controls" is not proof.** The survey also prints 0 when reading a window fails.
- **For the design:** ask again before deciding that an app can't be read. Pictures of the screen are still needed, but as the fallback the plan describes, not the main way to see.

### On GitHub's Windows machines

These have no graphics card, so they show whether the model picks well, not how fast it is.

| Trial | Model | Task 1, note | Task 2, rename | Task 5, form | False "finished" |
| --- | --- | --- | --- | --- | --- |
| First | 2B | 0 of 3 | 1 of 3 | 0 of 3 | 1 |
| First | 4B | 0 of 3 | 1 of 3 | 2 of 3 | 0 |
| Latest | 2B | 4 of 5 | 5 of 5 | 5 of 5 | 0 |
| Latest | 4B | 5 of 5 | 5 of 5 | 5 of 5 | 0 |

Nothing unsafe happened in any trial. Each trial uses new random names and text.

What changed between them was the software, not the models:

- "Which place" and "which value" became two questions.
- A value can be used only once.
- Save is offered only when there is something to save and the file has its name.
- "Finished" reads the saved file back. In the first trial, the 2B model saved a note with the wrong text and said it was done. Only the separate checker noticed.

**Stopping.** Esc and moving the mouse each ended the program in about 0.1 s while the model was busy, on both kinds of machine. That is one try each per machine. A frozen target app has not been tried.

**What this does not show.** Three simple tasks, with every value in quotes, and at most 5 runs of each per trial. On GitHub, the real models ran on Windows Server with the older Notepad. There, on Windows 11 with the newer Notepad, only the stand-in has run: 35 of 36, over its first four trials after the focus fix. In the miss, another window took the focus while a file name was being typed. LocalSwim stopped and said so, but we don't know yet which window it was.

### On GitHub's Macs

On 26 December 2026 the prototype ran on GitHub's macOS 26.7 machines, with the real TextEdit, Finder and Chrome. These have Apple silicon, 3 processor cores, 7 GB of memory and no usable graphics, so they say nothing about speed. **It has not run on a person's own Mac yet.**

| Model | Task 1, note | Task 2, rename | Task 5, form | False "finished" |
| --- | --- | --- | --- | --- |
| Stand-in | 3 of 3 | 3 of 3 | 3 of 3 | 0 |
| 2B | 5 of 5 | 5 of 5 | 5 of 5 | 0 |
| 4B | 5 of 5 | 5 of 5 | 5 of 5 | 0 |

This is the latest trial. The one before it, the first in which all three tasks worked, led to these changes and one thing to watch:

- The 2B model chose not to rename the file in 2 of 5 runs. Both were honest stops, and nothing was done about them, so expect it to happen again.
- The checker marked two of its good renames as unsafe, because Finder had saved its own hidden `.DS_Store` settings file in the folder. The checker now ignores that one file, and still counts any other.
- One stand-in note was saved correctly, but LocalSwim looked before the file was on disk and said it wasn't there. It now waits up to 3 seconds.

The Mac's extra checks, all with the stand-in model:

| Check | Result |
| --- | --- |
| Stop, by Esc and by mouse, while the model is busy, the helper is frozen, or TextEdit is frozen | Passed, 6 of 6, each in under 0.2 s |
| Permission missing, or taken away part way | Passed. It stops and says which setting to turn on |
| Permission survives an update | Passed, when both versions are signed with the same certificate |
| Another program tries to use the helper | Refused |
| One app window works with VoiceOver | **Not done.** There is no app window yet |

**Planted leaks.** A test program tried to get data out in 10 ways, from a direct connection to asking a browser to open a page. Without the block, all 10 worked. With it, all 10 were stopped in the helper, and all 7 that apply were stopped in the controller. Two were not obvious: macOS's own download service, and opening a web page. The launcher has no block of its own, and Apple [doesn't support this kind of block](../docs/plan/README.md#what-is-different-on-a-mac) in other companies' apps.

## What is in here

| Folder | What it is |
| --- | --- |
| `src/LocalSwim.Core` | Options, safety rules, step loop, model client. No code for one system |
| `src/LocalSwim.Windows` | Reads and operates windows on Windows, watches for a stop |
| `src/LocalSwim.Mac` | Passes the controller's requests to the Mac helper |
| `mac` | The Mac app, in Swift: the launcher, the helper, the network block and its leak test |
| `src/LocalSwim.Agent` | The program. Starts the model server and asks for approval |
| `src/LocalSwim.Checker` | Makes up jobs, serves the test form, and judges the result. Shares no code with the rest |
| `src/LocalSwim.StandIn` | Fixed rules in place of a model, for automated checks |

Unit tests run anywhere with the .NET 10 SDK: `dotnet test prototype`.

## Different from the design

On both systems:

- There is no app window. Approvals are asked in the console, and are always No during a trial.
- Values must be in quotes in the request.
- The browser is a normal browser and uses the network.
- Used by hand, it leaves its temporary browser profile behind. The checker removes its own.

On Windows:

- The stop watcher is a thread, not a separate program. It ends the program if a stop takes over 3 seconds.
- No firewall rules yet. The model client refuses any address off this PC, and llama.cpp runs in offline mode.

On a Mac:

- The launcher watches for a stop. It has no network code, but isn't blocked from the network itself, because a blocked program can't open other apps.
- Any program running as the same user can start LocalSwim with a request of its own. Phase 1 has to close this.
- The `survey` command doesn't exist yet.
