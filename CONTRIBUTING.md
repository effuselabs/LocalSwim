# Contributing

LocalSwim is an early prototype, so ideas and real-world experience help as much as code right now.

## Good things to share

Open an [issue](https://github.com/effuselabs/LocalSwim/issues/new/choose) and pick the form that fits:

| Form | Use it for |
| --- | --- |
| Bug | LocalSwim did the wrong thing, stopped or crashed |
| Idea | A task you would hand to it, or an improvement. Tell us about similar tools you tried and where they failed |
| Task | A piece of project work with a clear finish line |
| Question | How something works, or whether it is planned |
| Question for a partner | One partner needs the other to choose, check or try something |

Leave out private information and personal screenshots. Report security problems [privately](SECURITY.md).

## What happens to an issue

1. **New.** It starts with the `needs triage` label.
2. **Sorted.** A maintainer checks it is clear and not a duplicate. If something is missing, or a question still says "Choose one", it gets `needs info` and a question.
3. **Accepted.** It gets `ready` and a milestone for the [plan phase](docs/plan/README.md#phases-and-gates) it belongs to. `ready` means the finish line is clear enough for a person or an AI agent to start. The maintainer also sets **Priority** and **Effort** in the sidebar.
4. **Claimed.** Whoever takes it is assigned and comments with their branch and the files they expect to change. One issue, one person.
5. **In review.** A pull request links to it with `Closes #123`.
6. **Closed.** Merging the pull request closes it. Anything we won't do is closed with a reason.

Bugs that changed, sent or deleted something without approval, claimed false success, or ignored Stop get `safety` and Urgent priority, and go first.

Two labels can be added at any point: `needs decision` when work has stopped until a partner answers, and `blocked` when it is waiting on something else. Add the label first, then say what it is waiting on in a comment. Take the label off once that is settled.

If we ask for details and hear nothing for 30 days, we may close the issue. You can always reply to have it reopened.

## Proposing a change

1. For anything bigger than a small fix, open an issue first so we can agree on the direction.
2. Make the change on a branch and open a pull request.
3. Say what changed, why, and how you checked it.
4. If AI tools helped, say so. That is welcome here, but you are responsible for what you submit.

## Working together, with AI

Each person can use whatever AI tool they like. [AGENTS.md](AGENTS.md) holds the shared rules for all of them, and many tools read it on their own. If yours does not, or you use it in a chat window, give it that file and the issue before you start.

- **You own what your AI does.** Read its changes before you ask someone else to.
- **The repo is the shared memory.** Your AI can't see another person's chats. Put decisions, handoffs and context in the issue, the pull request or `docs/decisions/`.
- **Claim before you start.** Two AIs can rewrite the same file in minutes.
- **People approve, AI advises.** GitHub doesn't require a second approval on `main`. If a change needs the other partner's say, under [who decides what](docs/decisions/0003-who-decides.md), assign them an issue and wait for the answer. An AI review can help, but does not count as approval.
- **Quiet claims can move on.** After 7 days without news, someone else may ask to take it over.

### Leaving updates and questions for each other

| You want to | Do this |
| --- | --- |
| See what changed | Read the latest comments on [Partner updates](https://github.com/effuselabs/LocalSwim/issues/22) |
| See what is waiting for you | Open your list: [Windows partner](https://github.com/effuselabs/LocalSwim/issues?q=is%3Aissue+is%3Aopen+label%3A%22for+Windows+partner%22) or [Mac partner](https://github.com/effuselabs/LocalSwim/issues?q=is%3Aissue+is%3Aopen+label%3A%22for+Mac+partner%22) |
| Say what you did | Comment on [Partner updates](https://github.com/effuselabs/LocalSwim/issues/22) with Done, Next and Needs you |
| Ask the other partner something | Open a [Question for a partner](https://github.com/effuselabs/LocalSwim/issues/new/choose) and add their label. One question per issue, with options and a recommendation |
| Say that work is stuck until they answer | Assign them, add `needs decision`, then comment with what is waiting. Slack announces these to the partners |
| Answer | Comment on the issue. A letter is enough |
| Know who has the final say | See [who decides what](docs/decisions/0003-who-decides.md) |

Your AI can do all of this for you. Try: "Read AGENTS.md, then tell me what changed and what is waiting for me."

Once an answer settles a question, whoever acts on it records it on the [open questions](docs/open-questions.md) page or in [`docs/decisions/`](docs/decisions/), then closes the issue.

## Code and assets from elsewhere

Name the source and its license in the pull request. Check the [licensing rules](docs/licensing.md) first.

By contributing, you agree that your work is released under the project's [MIT license](LICENSE).

## Checks

**Build and unit tests** runs on every pull request. Run it yourself first with the .NET 10 SDK: `dotnet test prototype`. The same tests also run on a Mac. Changes to the prototype get slower trials on real Windows and a real Mac.

### Working from a Mac

LocalSwim is meant for both Windows and Mac, and the prototype runs on both.

- **To build the Mac app,** install the .NET 10 SDK and Apple's command line tools, then run `prototype/mac/build.sh`. The [prototype page](prototype/README.md#run-it-on-a-mac) says how to run it.
- **For the other system,** push your branch and use the trials on GitHub.
- **Keep them apart:** code that touches windows, controls or keys belongs in a folder for that system, such as `LocalSwim.Windows` or `LocalSwim.Mac`. Shared code goes in `LocalSwim.Core`.
