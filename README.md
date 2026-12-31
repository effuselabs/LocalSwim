<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/brand/logo-dark.svg">
  <img src="docs/brand/logo-light.svg" alt="LocalSwim" width="360">
</picture>

**Talk to your computer. Only your computer.**

LocalSwim is a planned desktop agent for Windows and Mac that you control by typing, and later by voice. You ask, and it clicks, types and moves between your apps. The goal is to run all of it on your own machine, with nothing sent to an AI vendor.

> [!NOTE]
> **Status: early prototype.** There is nothing to install yet, only a [throwaway trial](prototype/README.md) for Windows and Mac. The Mac version has run only on GitHub's Macs so far. This page describes what we intend to build, and it will change as decisions are made.

## Why

OpenAI's Skydive showed how useful it is to hand your computer a task out loud. It also works by sending what is on your screen to a company's servers. LocalSwim aims for the same simplicity without that trade.

## What we are aiming for

- **Local by default.** Screen reading and decisions happen on your computer, and speech will too. No account and no telemetry.
- **Simple.** Install it, tell it what you want, and it works. No model shopping or config files to get started.
- **Robust.** It should finish everyday tasks reliably, and tell you plainly when it can't.
- **You stay in charge.** You can stop it at any moment, and it asks before anything hard to undo, such as sending a message or deleting a file.
- **Honest about its limits.** It can't clean an infected computer, and no app can fully protect itself on one. [What we do about that](docs/plan/README.md#on-an-infected-computer).

These are goals, not finished features.

## Not decided yet

- What hardware each system needs
- Which AI models it will use

## How it is being built

LocalSwim is being built from scratch, not on top of an existing project.

LocalSwim is a joint project by Jeremy of [Effuse Labs](https://effuse.io) and Denny Muljadi, with AI agents doing much of the planning, writing and code. Changes go through pull requests, so the history is open for anyone to read.

## Documents

| Document | What it covers |
| --- | --- |
| [North Star](docs/north-star.md) | Where we want to end up. A living draft |
| [Design](docs/design.md) | How the app is put together, on one page |
| [Prototype](prototype/README.md) | The Phase 0 trial, and how to run it |
| [Open questions](docs/open-questions.md) | What is still undecided, and who can answer it |
| [Contributing](CONTRIBUTING.md) | How to share ideas and propose changes |
| [Partner updates](https://github.com/effuselabs/LocalSwim/issues/22) | What changed lately, and what is waiting for whom |
| [Instructions for AI agents](AGENTS.md) | Shared rules for any AI tool working on the project |
| [Security](SECURITY.md) | How to report a security problem |
| [Licensing](docs/licensing.md) | What the license allows, and the rules for reusing other code and models |
| [Brand starter](docs/brand/README.md) | Logo, colours, type and voice |

## License

[MIT](LICENSE). Copyright (c) 2026 Jeremy Shields of [Effuse Labs](https://effuse.io) and Denny Muljadi.

LocalSwim is an independent project. It is not affiliated with or endorsed by OpenAI. OpenAI and Skydive are names belonging to their owner and are used here only to describe what inspired this project.
