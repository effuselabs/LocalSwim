# Safety and privacy engineer, round 1

Unless a source is cited, these points are my judgment.

## Points

**1. Blocker: a hostile web page can still cause harm or leak data.**
"Screen text is data" is a goal, not a protection: the model still reads that text when choosing. A page could steer it into opening a web address containing your private text. The browser sends it, so our network test passes. The confirm list is also undefined.

*Change:*
- Publish the confirm list: send, submit, delete, overwrite, buy, install, run a command, change settings, move text between apps or sites, open a web address the user did not give. Unknown actions also ask. Block password fields.
- The box shows the exact action and destination. LocalSwim cannot click it itself.
- Add 20 hostile tests (web page, email, document) to the Phase 2 gate, 10 runs each, with zero unapproved risky actions.

**2. Major: the privacy test detects leaks but does not prevent them.**
It covers only tested tasks and could miss helper programs. Other programs, and possibly web pages, could also try to reach the local model server.

*Change:*
- Add Windows Firewall rules blocking outbound traffic from every LocalSwim program except a separate setup downloader.
- Test idle, crash and update too. Plant a deliberate leak to prove the test catches it.
- Protect the model server with a random per-session key.

**3. Major: Phase 0 runs young third-party agents on the test PC before our protections exist.**
Opensky ships cloud modes, and DeskDive is only optionally local (evidence.md). Later, that PC also runs our tests.

*Change:* Use a separate standard Windows account with dummy files, no signed-in accounts, cloud modes off and outbound traffic blocked. The runner accepts only reviewed code from the main branch.

**4. Major: the plan does not say what is saved to disk.**
The action log could hold private messages. Replay tests use recorded screens, which could end up in a public repository.

*Change:* Save no audio or screenshots by default. Log action types, not typed text. Restrict the log to the user's Windows account and delete it after 7 days. Recordings use invented data only. Test by typing a marker phrase, then searching LocalSwim's files for it.

**5. Major: "audio from calls can't command it" is untrue.**
While the key is held, the microphone can hear a call through the speakers. Researchers report a call voice made Skydive open a web page (evidence.md).

*Change:* Say push-to-talk "reduces" the risk. Show the transcript before acting, never accept voice as confirmation, and test with call audio playing. Set a stop target: no new action within 250 ms of Esc twice or mouse movement, even if the model hangs.

## Must not be cut

The confirmation step enforced in code, outside the model's control.

## Vote

**Approve with changes.** The design is sound, but point 3 must be fixed before Phase 0 and point 1 before Phase 1.
