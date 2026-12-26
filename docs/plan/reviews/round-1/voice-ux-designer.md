# Voice and interaction designer, round 1

## Points

**1. Blocker: the plan does not say what the user sees during a wait.**
Fact: reported local times range from 1.14 to 4.94 s to point at one control, with a median of 6.8 s for localdive's short checks. My judgment: unexplained, that feels broken.
Change: add a Phase 1 deliverable, a small always-visible status panel that:
- acknowledges a request within 0.3 s (a proposed target);
- names the next action before doing it, such as "Clicking Save in Notepad", and outlines the target;
- shows listening, thinking, acting, waiting for you, paused, done or failed;
- after 5 s, says what it is waiting for and keeps Stop visible.

Gate Phase 1 on it.

**2. Blocker: stopping and pausing can exclude disabled users.**
"Esc twice" needs a repeated key press, and apps use Esc themselves. "Physical input pauses it" may miss on-screen keyboards, eye trackers and voice control, because Windows can report their input as software-generated (my judgment; test it).
Change: offer three equal ways to stop: one configurable key, a large on-screen button and a spoken "stop" while a task runs. Stop must work even while the model is busy. Test pausing with On-Screen Keyboard and Voice Access. Set a proposed target of 0.5 s from stop to no further actions. After a pause, never resume without the user asking, and re-read the screen first.

**3. Major: voice arrives late, and its failures are undefined.**
Holding a key excludes some people; voice-only use excludes others.
Change:
- keep text equal to voice for every function, including confirmations;
- offer press-once-to-start and press-once-to-stop as well as hold-to-talk;
- show the transcript, editable, before anything risky;
- on unclear speech, ask instead of guessing;
- listen for "stop" only during a task, show that the microphone is on, and accept no other command that way.

**4. Major: confirmations and errors have no design.**
"Risky actions need a click" excludes keyboard users, and a vague prompt trains people to approve blindly.
Change: each confirmation states the action, target and consequence, such as "Send this email to Sam Lee?". It works by mouse, keyboard and screen reader, and defaults to No. Every failure says what happened, what was already changed and what to do next.

**5. Major: first run is tested too late.**
"Clean PC to first task in 10 min" appears only in Phase 3 and hides a multi-gigabyte download.
Change: sketch first run in Phase 1: hardware check in plain words, download size and progress with resume, microphone test (skippable), then one guided safe task that includes practising Stop. If the PC is unsuitable, say so before downloading. Include at least one keyboard-only and one screen-reader tester in the beta.

## Must not be cut

An always-available stop that works without precise hand movement or speech.

## Vote

**Approve with changes.** The direction is sound, but points 1 and 2 must be in the plan before Phase 1 begins.
