# Open questions

What we still need to find out or decide. This page is public, so leave out contact details and anything else personal.

**To answer one,** comment on its issue if it has one, or edit this page in a pull request. **To put one in front of a partner,** open a [Question for a partner](https://github.com/effuselabs/LocalSwim/issues/new/choose) and link it here. **When it is settled,** move it to "Answered" with the date and a link. Bigger choices also get a page in [`docs/decisions/`](decisions/).

## Needed soon

| Question | What it affects | Who can answer |
| --- | --- | --- |
| Which Mac will we test on? Chip (such as M2 or M4), memory and macOS version. [Issue 24](https://github.com/effuselabs/LocalSwim/issues/24) | Which AI model it can run, and the Mac speed targets | The partner testing on a Mac |
| Is the Mac prototype's way of blocking the internet acceptable? It works, but Apple doesn't support it in other companies' apps. [Issue 23](https://github.com/effuselabs/LocalSwim/issues/23) has the options | Whether Mac Phase 1 can start, and how firmly we can promise that nothing leaves a Mac | The partner testing on a Mac |
| Are the [12 test tasks](plan/README.md#the-12-test-tasks) the right ones, on Windows and on Mac? | What "it works" means | The partners |
| Where the [North Star](north-star.md) and the [development plan](plan/README.md) differ, which one do we follow? [Nine issues](north-star.md#where-this-doc-and-the-development-plan-differ), one per difference | What goes into version 1, and what we promise about privacy | Both partners |
| Which similar tools failed, and how? | Failures worth adding to our tests | Anyone who has tried them |
| Which everyday apps matter most? In the [app survey](../prototype/README.md#app-survey), 3 of 11 apps showed no controls or few names | Which apps we support first, and how early we need to read the screen from pictures | The partners |
| Who can read through the prototype's code? No person has reviewed it yet | How far we can trust its safety rules | A contributor who reads C# |
| Which window took the focus in the one failed Windows 11 run? [What we know](../prototype/README.md#on-githubs-windows-machines) | Whether typing can be interrupted on a real PC | Whoever works on the prototype |
| Is a larger model, such as 8B, worth the extra memory? The 4B model passed 9 of 9, and 8B has not been tried | The default model for PCs with more graphics memory | Whoever works on the prototype |

## Needed before the first build people can install

| Question | What it affects | Who can answer |
| --- | --- | --- |
| When does a change need a second person's approval? | The merge rule on `main`. Suggested: as soon as a second person can merge | The partners |
| Which AI tools will contributors use? | Whether [AGENTS.md](../AGENTS.md) reaches all of them, or needs a pointer file for one | Each contributor |
| Which older Macs do we support, and do Intel Macs count? Proposed in [the plan](plan/README.md): Apple silicon only, 16 GB of memory, macOS 26 or later | Which models we test, and who can use it | The partners |
| Is it fine that the web page tasks need Chrome or Edge on a Mac? Safari can't be opened with an empty profile | Whether people who only use Safari can use LocalSwim for web pages | The partners |
| Which apps get the first built-in skills, and how do people add their own later? [Issue 52](https://github.com/effuselabs/LocalSwim/issues/52) | What LocalSwim knows about each app, and how fast it stays | The partners |
| Who sets up app signing for Windows and Mac, and pays for it? | Whether people can open the app without security warnings | The partners |

## Needed before a public launch

| Question | What it affects | Who can answer |
| --- | --- | --- |
| Is the name safe to use? Other developer tools already use "localswim", and no trademark search has been done | Logo, website and store listings. Settle it before spending on branding | The partner testing on a Mac, who leads the name and branding |
| Does the logo need its own terms of use? | Whether others can reuse the logo under the MIT license | The partner testing on a Mac, who leads the name and branding |
| Who can test on a PC with an AMD graphics card, or one with 8 GB of graphics memory? | Which PCs we can say are supported | Beta testers |

## Answered

| Question | Answer | Date |
| --- | --- | --- |
| Do we build on an existing project? | No, [we build our own](decisions/0001-build-our-own.md) | 26 December 2026 |
| Who decides what? | One partner leads product and code, the other leads the name, brand and marketing. Safety, privacy and license need both ([decision](decisions/0003-who-decides.md)) | 28 December 2026 |
| Which license, and whose name is on it? | [MIT](../LICENSE), copyright Jeremy Shields of Effuse Labs and Denny Muljadi | 28 December 2026 |
| Windows only, or Mac too? | Both. Each has a [prototype](../prototype/README.md) | 26 December 2026 |
| Does Mac ship together with Windows, or after? | We build both together, and release each when it is ready ([decision](decisions/0002-mac-and-windows.md)) | 26 December 2026 |
| Can people connect their own outside AI service, when privacy is the point? | [Yes, but not in the first release, and off by default](https://github.com/effuselabs/LocalSwim/issues/50) | 29 December 2026 |
