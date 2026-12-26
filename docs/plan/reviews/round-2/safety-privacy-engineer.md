# Safety and privacy engineer, round 2

My judgment throughout.

## Round 1 points

1. Hostile pages: **partly**. A new exception weakens the confirm list; password fields are not blocked in code.
2. Leak prevention: **resolved**.
3. Phase 0 isolation: **partly**. Signed-in accounts are not banned; "outbound blocked" conflicts with web tasks.
4. Saved data: **partly**. Log access, invented recordings and marker test missing.
5. Voice and stop: **partly**. No call-audio test; the exception contradicts "voice can never approve".

## Remaining changes

**1. Blocker: the approval exception.** A call voice saying "change the setting" would count as approval. Replace with:

> "A typed request that names the exact action and target approves that one action. Spoken requests never do. Send, submit, delete, overwrite, buy, install, commands, addresses the user did not give and unknown actions always ask. Test with call audio playing."

**2. Major: The partners' build comes in Phase 1, confirmations in Phase 2.** Add to Phase 1:

> "Before the partners receive a build, it has the confirm list, a block on password fields and the firewall rules. The setup downloader also handles updates, only on a click. Only the user's Windows account can read the log. Recordings use invented data. A typed marker phrase must not appear in LocalSwim's files."

**3. Major: Phase 0 isolation.** Replace with:

> "Use a separate standard Windows account with dummy files and no signed-in accounts. Turn cloud modes off and block outbound traffic from the agents and their helpers. Web and email tasks use test pages served on the PC."

## Cut

Ship spoken "stop" with voice, not the core. It needs an open microphone; key, button and mouse suffice for text.

## Vote

**Approve with changes.** Fix 3 before Phase 0, and 1 and 2 before Phase 1.
