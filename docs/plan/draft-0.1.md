# LocalSwim solution and development plan, draft 0.1

For committee review. Facts are in evidence.md.

## Verdict
Doable, with a narrower promise than Skydive. A private assistant that reliably does short everyday tasks on a good home PC is realistic. Matching Skydive's speed or its long multi-app tasks on local models is not, in 2026.

## Product promise
1. LocalSwim itself sends nothing off the computer after setup (apps it operates, such as a browser, still use the network).
2. One installer, no account, no config files, no model shopping.
3. It finishes the tasks on its published list, says when it can't, and never claims success it did not check.
4. The user can stop it instantly; risky actions need a click.

Non-goals for v1: long autonomous jobs, always-on wake word, Mac/Linux, games/drawing, CPU-only PCs, admin windows, payments and passwords.

## Assumptions (answers pending)
Windows 11 first (the test PC is Windows). Minimum 8 GB VRAM + 16 GB RAM; recommended 24 GB VRAM. NVIDIA and AMD should both work.

## Solution
Loop: hear or read request -> read window through Windows UI Automation (accessibility tree) -> small local model picks from a numbered list of allowed actions (constrained output) -> safety policy in code -> do it -> re-read the screen and verify -> next step or stop.
- Simple commands (open app, scroll, volume) use no model.
- Vision model only when the accessibility tree lacks the control (canvas apps, some Electron).
- Inference: bundled llama.cpp server on loopback, pinned model files with checksums. Not Ollama, because it auto-updates and has cloud features.
- Voice: push-to-talk, local speech to text. No wake word, so audio from calls can't command it.
- Safety: screen text is data. Confirm list enforced in code. Physical mouse/keyboard input pauses it. Esc twice stops. Local action log.
- Privacy proof: automated test that runs the task suite with a network monitor and fails on any non-loopback connection by LocalSwim processes.

## Build or extend
Recommendation: bake-off before deciding. Run localdive, Opensky and DeskDive on the test PC against the same 12 tasks. Extend the winner if it gets at least 8 of 12 on 3 runs each; otherwise build a thin core and reuse parts. Leading guess: localdive (local by design, picks from labelled actions). MIT for our code stands; Apache files keep their license.

## Phases
| Phase | Result | Gate |
| 0 Bake-off | 12-task scorecard, results for 3 projects, base chosen | The partners pick base |
| 1 Reliable single steps | text input, 10 one-step tasks, verify loop, stop | 95% over 20 runs each |
| 2 Short tasks and voice | 12 tasks of 2-8 steps, push-to-talk, confirmations | 80% over 10 runs each, zero unsafe actions |
| 3 Installer and private beta | signed installer, 5-10 testers | clean PC to first task in 10 min |
| 4 Public v0.1 | release notes, public scorecard | committee sign-off |

## Effort (AI-led)
| Phase | AI working time | Partners' time | Calendar |
| 0 | 1 day | 3 h | 1 week |
| 1 | 3 days | 5 h | 2 weeks |
| 2 | 5 days | 8 h | 3 weeks |
| 3 | 3 days | 8 h | 2-3 weeks |
| 4 | 1 day | 4 h | 1 week |
Total about 9-10 weeks at a part-time pace, ~28 h of people's time.

## Testing
Layers: unit tests; scripted fake desktop app tests in CI on hosted Windows runners; replay tests of recorded screens; real-model scorecard on the test PC (self-hosted, manual trigger) before each release. Hardware tiers A 8 GB, B 16 GB, C 24 GB VRAM. Metrics: success rate, false success, unsafe actions, median time per step, stop time.

## CI and transparency
Per PR: lint, types, unit, fake-desktop, dependency and secret scan, license check, no-network test. Every PR states what the AI did and how it was checked. Release notes in plain language with the scorecard and known failures. Decision log in docs/decisions.

## Risks
Small models misfire; 254 rivals and upstream churn; Skydive improving; AI-written code nobody understands; prompt injection from web pages; hardware variety; name conflicts.
