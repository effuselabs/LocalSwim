# Phase 0 prototype

A throwaway test of the [design](../docs/design.md). It tries three of the 12 test tasks: write and save a note (1), rename a file (2), and fill in a web form without submitting it (5).

**This is not a release.** Don't use it for real work.

## Run it on your PC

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

## What is in here

| Folder | What it is |
| --- | --- |
| `src/LocalSwim.Core` | Options, safety rules, step loop, model client. No Windows code |
| `src/LocalSwim.Windows` | Reads and operates windows, watches for a stop |
| `src/LocalSwim.Agent` | The program. Starts the model server and asks for approval |
| `src/LocalSwim.Checker` | Makes up jobs, serves the test form, and judges the result. Shares no code with the rest |
| `src/LocalSwim.StandIn` | Fixed rules in place of a model, for automated checks |

Unit tests run anywhere with the .NET 10 SDK: `dotnet test prototype`.

## Different from the design

- The stop watcher is a thread, not a separate program. It ends the program if a stop takes over 3 seconds.
- There is no app window. Approvals are asked in the console, and are always No during a trial.
- No firewall rules yet. The model client refuses any address off this PC, and llama.cpp runs in offline mode. Edge is a normal browser and uses the network.
- Values must be in quotes in the request.
- Used by hand, it leaves its temporary Edge profile in `%TEMP%`. The checker removes its own.
