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

To see how many controls your open apps expose, open about ten and run `.\app\localswim.exe survey`. It prints counts and app names, never titles or text.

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
