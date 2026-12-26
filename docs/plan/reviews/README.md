# Committee reviews

Eight AI agents with different priorities reviewed the plan twice. Their instructions are in [`.claude/agents/`](../../../.claude/agents), so the same committee can review designs and releases later. They are roles played by an AI model, not outside experts, and they share its blind spots. People's names in the reviews and drafts were later replaced with roles. The findings are unchanged.

| Role | Watches for | Round 1 | Round 2 |
| --- | --- | --- | --- |
| Product strategist | Simple, useful, small enough to finish | [review](round-1/product-strategist.md) | [review](round-2/product-strategist.md) |
| Desktop systems architect | Works across real Windows apps | [review](round-1/desktop-architect.md) | [review](round-2/desktop-architect.md) |
| Local AI engineer | Models, memory and speed | [review](round-1/local-ai-engineer.md) | [review](round-2/local-ai-engineer.md) |
| Safety and privacy engineer | Leaks, misfires and hostile screens | [review](round-1/safety-privacy-engineer.md) | [review](round-2/safety-privacy-engineer.md) |
| Quality and evaluation lead | Fair pass marks and honest scores | [review](round-1/quality-lead.md) | [review](round-2/quality-lead.md) |
| Voice and interaction designer | Clear feedback, stopping, accessibility | [review](round-1/voice-ux-designer.md) | [review](round-2/voice-ux-designer.md) |
| Delivery and release engineer | Honest estimates, CI and releases | [review](round-1/delivery-engineer.md) | [review](round-2/delivery-engineer.md) |
| Open source analyst and skeptic | Whether this should exist at all | [review](round-1/open-source-skeptic.md) | [review](round-2/open-source-skeptic.md) |

Every member voted "approve with changes" in both rounds. There was no third vote: the round 2 changes went into version 1.0 without going back to the committee.

## What round 1 changed ([draft 0.1](../draft-0.1.md) to [0.2](../draft-0.2.md))

- Named the 12 test tasks
- Added "join an existing project" and "stop" as real outcomes, and dropped the early favourite
- Made any false claim of success fail a gate
- Added an approval list in code, firewall rules and a stop watchdog
- Isolated the bake-off from the partners' own files and accounts
- Replaced "AI working time" with test PC hours and people's hours

## What round 2 changed (draft 0.2 to 1.0)

- Closed a hole where a spoken request could count as approval
- Moved approvals and privacy protections into Phase 1, before the partners get a build
- Raised the release mark to 18 of 20 on the exact signed build
- Cut the larger model setups from v0.1
- Gave Phase 0 two weeks instead of one

## After the reviews

The decision was to [build our own app](../../decisions/0001-build-our-own.md) instead of the committee's recommended test of existing projects. The [current plan](../README.md) reflects that. The committee has not reviewed the change.

## Mac change

After [Mac became a core platform](../../decisions/0002-mac-and-windows.md), three members checked version 1.3: the [architect](mac/desktop-architect.md), [safety and privacy](mac/safety-privacy-engineer.md) and [delivery](mac/delivery-engineer.md). All three approved with changes, and the changes went in without another vote. The main ones:

- A Mac release can't claim the privacy promise until it is enforced there
- The Mac prototype must prove Stop, permissions and the Swift helper, not only the three tasks
- Firm rules for testing on someone's personal Mac
- The Windows result needed published proof, which the [prototype page](../../../prototype/README.md) now holds

## Where members disagreed

| Question | Settled as |
| --- | --- |
| Voice in the core plan, or after v0.1? | Starts in Phase 2 once 8 text tasks work, and never holds up v0.1 |
| Should a bake-off task pass at 2 of 3 runs, or 3 of 3? | 2 of 3, with close projects rerun at 10 |
| Apply for signing in Phase 0 or 1? | Phase 1, because Phase 0 may end the project |
