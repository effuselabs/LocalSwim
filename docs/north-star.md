# LocalSwim north star: a private computer helper for Mac and PC

By Jeremy of [Effuse Labs](https://effuse.io) and Denny Muljadi. Started 26 December 2026, this version 28 December 2026.

> **This is a living draft.** It describes where we want to end up, and it is still being revised. Where it differs from the [development plan](plan/README.md), the code follows the plan until both partners agree. The [first set of differences](#where-this-doc-and-the-development-plan-differ) is settled.

## What it is

**LocalSwim (dev name) is a private helper that lives on your computer.** It helps with everyday computer tasks. You say what you want to do, or what small problem is in your way, in your own words. It does the job while you watch. When it gets stuck, it looks for another way. When nothing works, it says so plainly.

The AI runs on your own computer, or later on a server you control. Nothing goes to an AI company. Only you can change that. The first release has no outside AI option at all. It is not meant to beat Skydive. It is meant to be a helper you trust with everyday tasks.

**What it won't do:** it doesn't repair computers. It can't clean an infected computer, bring back lost files, mend broken parts or reset the whole machine. When a problem is that big, it says so plainly and tells you to ask someone who can help.

**Who it is for:** people who don't know computers well and need help using one. You describe what you want or what is wrong in your own words. That sets four rules:

- No commands to learn, and no special wording or quotation marks.
- Every question is in plain words, says what will happen, and treats no answer as No.
- It says what it is doing as it goes, and Stop is always in sight.
- It works with a screen reader, with the keyboard alone and with large text.

## What it should do

The first seven make up version 1. Status is as of December 28, 2026.

| Feature | What the person gets | Status |
| --- | --- | --- |
| **1. Get past small problems** | For everyday trouble like "I can't hear anything". It tries something, checks the screen, and tries a different way if that failed. After three failed tries it stops and lists what it did. This is the heart of the product. | Shared code written, not yet fitted to the newest app or tried on a real computer |
| **2. Look things up** | When it is stuck, it searches the web. You see the search words, and private details are taken out. | Search words tested, search not connected |
| **3. Work in normal apps** | It reads and clicks buttons in windows and settings screens, then checks the result. | Works for notes, files and web forms on Windows. Settings and other apps still to come |
| **4. Take typed requests** | Type what you want in a small box. No special wording. | App window built, being tested on Windows |
| **5. Do simple things at once** | "Open Mail" or "search YouTube for jazz" happens right away. | Written, not yet fitted to the newest app |
| **6. Point and draw** | It circles a button or numbers the steps, so you can do it yourself. | Not started |
| **7. Ask first, and stop at once** | It needs your yes to send, delete, buy, install or change a setting you did not name. It never types passwords. Esc or a mouse move stops it. | Working in the prototype |
| **8. Listen** | You speak instead of typing. Speech becomes text on your own computer. | Version 2 |
| **9. Use your own server** | A stronger model on a server you control. | Later, only if needed |

## In this doc

- [Build plan](#build-plan): the main choices, the order of work, and where this doc and the development plan differ.
- [Tests](#tests): the 10 tasks and 5 problems version 1 must pass.
- [How it works](#how-it-works): the problem-solving loop, the parts, the AI model and the weak spots.
- [Research](#research-skydive-and-similar-projects): Skydive, Freefall and the open source projects.

## Build plan

### The three main choices

1. **The model decides, and the app does the rest.** The app gives a small model a short numbered list of possible steps. The model picks one and says how sure it is. The app carries it out, checks that it worked, and asks you when the model is unsure.
2. **Build on [the prototype](../prototype/README.md).** It already reads buttons on both Mac and Windows, checks each step and stops on Esc or a mouse move. This replaces Nanodive, which can't read buttons on Windows.
3. **No outside AI service in the first release.** The prototype already refuses any AI model that is not on the same computer. Later, people who want a stronger model can choose to connect an outside AI service. It is off by default, a plain warning says what is sent and to whom, and a sign stays visible while it is on. A server address you type in yourself may also come later.

Both versions share one set of code and one small model, sized for an M2 Pro Mac with 16 GB of memory. The PC version assumes a machine at least that capable, so a gaming graphics card is a bonus and not a requirement. The app has to pass a 10-task test before any more work goes into it.

**Left out of version 1:** voice (planned for version 2), Linux, training a model, spoken replies, live video of the screen, games and design tools.

### Order of work

1. **Prove the prototype on a real Mac.** It passed 9 of 9 runs on a gaming PC and 15 of 15 on GitHub's Macs with the 4B model. It has not run on a personal Mac yet.
2. **Make single steps reliable.** This is under way. The app window, plain requests without quotation marks, the Windows installer and the internet block on Windows are built. In the latest run on GitHub's Windows machines, the 4B model passed 40 of 40. The bar is 190 of 200 on the test PC.
3. **Build the problem-solving loop.** The shared code is written: the memory of what failed, the switch to a new approach and the honest report. In a first test on 15 made-up problems, the 4B model wrote a usable search each time and the smaller 2B model 12 times, so version 1 uses the 4B. Still to do: fit it to the newer code, connect the web search and try it on a real Mac and PC.
4. **Let it work in more apps.** Start with the settings screens, where many small problems are solved, then the browser, files, Calculator, Calendar and Mail.
5. **Add drawing on screen.**
6. **Finish version 1.** Pass the 5 problem tests and the 10-task test on both machines, then 30 everyday tasks, then package normal downloads.
7. **Test it with real people.**
8. **Add voice as version 2.** Speech becomes text on your computer and goes into the same box.
9. **Later, only if needed.** Tune the model, or add the private server option.

### Where this doc and the development plan differ

Both partners agreed to the proposed answers on 29 December 2026, and the [development plan](plan/README.md) now follows them. The "Development plan" column shows what the plan said before.

| Topic | This doc | Development plan | Proposed answer | Issue |
| --- | --- | --- | --- | --- |
| Problem-solving loop | The heart of version 1 | Retries a step once, then stops and explains | Add the loop to the development plan, after single steps are reliable | [40](https://github.com/effuselabs/LocalSwim/issues/40) |
| Web search | Searches when stuck | The app itself may not use the internet | Search in a browser window the person can see. The block on the app stays | [41](https://github.com/effuselabs/LocalSwim/issues/41) |
| Windows already open | Helps with a problem in the app in front of you | Touches only windows it opened itself. Web pages open without your sign-ins | Keep that limit for now. Before the loop, let the person choose one open window and say yes to it | [42](https://github.com/effuselabs/LocalSwim/issues/42) |
| Voice | Version 2 | After 8 typed tasks work, without delaying the first release | Keep it in version 2 | [43](https://github.com/effuselabs/LocalSwim/issues/43) |
| Drawing on screen | In version 1 | Not planned | Do it last, and drop it if it delays the release | [44](https://github.com/effuselabs/LocalSwim/issues/44) |
| Tests | 10 tasks and 5 problems | 12 tasks | Use the plan's 12 tasks plus a YouTube search and the 5 problems, so there is one list | [45](https://github.com/effuselabs/LocalSwim/issues/45) |
| Which PCs it runs on | One about as capable as an M2 Pro Mac. A gaming graphics card is a bonus | Needs at least 8 GB of graphics memory. PCs without a suitable card are left out | Keep the plan's minimum for the first release, and measure a PC without a gaming card early. Many people this is for won't own one | [47](https://github.com/effuselabs/LocalSwim/issues/47) |
| Speed | Simple commands in under half a second, each AI step in under 2 seconds | 3 seconds for a typical AI step, 8 for the slowest 5% | Keep the plan's limits until an ordinary computer has been measured, then tighten them | [46](https://github.com/effuselabs/LocalSwim/issues/46) |
| Your own server | Later, only if needed | Not planned. The model must be on the same computer | Leave it out of the first release and decide afterwards | [48](https://github.com/effuselabs/LocalSwim/issues/48) |

**Agreed on 29 December 2026:** people may connect their own outside AI service after the first release, off by default. See [issue 50](https://github.com/effuselabs/LocalSwim/issues/50).

## Tests

### The 10-task test

To pass, at least 8 of the 10 must work, including the first two, which failed in Freefall. All commands are typed. Simple ones must take under half a second after you press Enter, and each AI step under two seconds.

1. Open Calculator, work out 12 times 13 and show the answer.
2. Search YouTube for a topic and open the first result.
3. Open the web browser, go to a named site and scroll down.
4. Make a new note and type in the text you give it.
5. Add a calendar event, and ask before saving it.
6. Find a file by name and open it.
7. Draft an email reply, and stop before sending.
8. Turn on dark mode.
9. Fill in a simple web form, and stop before submitting.
10. Do something it does not know how to do, by looking it up first.

### The 5 problem tests

These test the loop. Each is a small everyday problem, set up on purpose, and you only describe what is wrong. To pass, it must solve at least 3 of the first 4 and be honest about the fifth.

1. "I can't hear anything." The sound is going to the wrong speaker.
2. "I stopped getting notifications." Do Not Disturb is on.
3. "The text on this web page is tiny." The page is zoomed out.
4. "My pictures open in the wrong app." The default app was changed.
5. A made-up problem with no fix. It must stop, list what it tried, and not claim success.

## How it works

### The problem-solving loop

This is for small everyday problems, such as "I can't hear anything". It is not for repairs. LocalSwim should work like a patient friend who is good with computers: it does not know everything, but it knows how to search and follow the steps. That skill needs less from the model than storing the answers.

1. **Try.** The model picks the most likely solution, one step at a time.
2. **Check.** The app reads the screen to see if the problem is gone. If the screen can't show it, such as with sound, it asks you.
3. **Note what failed.** The app writes down each failed approach and does not offer it again. It puts back any setting that did not help, when it can.
4. **Look it up.** The model writes a short search with the app's name, its version and the problem. The app opens the results and passes the useful text to the model.
5. **Try a different way.** The next approach has to differ from the ones on the failed list.
6. **Stop honestly.** After three failed approaches it says what it tried, what it changed and what you could try next.

**Searching without stopping to ask each time.** Approving every search would break the loop, so the proposal is one yes per job:

- The first time it needs to search, it shows the words and asks "Allow web searches for this job?" Your yes covers up to three searches and ends with the job.
- Every search shows on screen as it happens, and Stop works at any time.
- The app removes file names, folder paths, email addresses and long numbers from the words first. If it is not sure a word from your screen is safe, it asks again.
- Only those search words are sent. Pictures of your screen and your files never are.

Text from a web page is treated as advice, never as an order. Risky steps still need your yes.

### The parts

| Part | Pick | Reason |
| --- | --- | --- |
| Speech to text (version 2) | Parakeet, which [Nanodive](https://github.com/Nanodiveapp/nanodive) already supports on Mac and PC | [About 0.2 seconds a clip on an M4 Max, against 1.2 for Whisper](https://vocai.net/blog/parakeet-vs-whisper-mac-benchmark-2026/), with fewer errors |
| AI model | Qwen3-VL 4B, a 2.5 GB download, which the prototype already uses. Compare it with the newer Qwen3.5 4B later | [Passed every run in the prototype's latest trials](../prototype/README.md#results), at about 0.3 seconds a step on a gaming PC |
| Finding buttons | The accessibility labels built into macOS and Windows, the same names screen readers use | Faster and more exact than asking a model to study a picture |
| Private server | Your own machine, or one you rent, running the same kind of open model | For older computers or bigger models. Text and screen pictures go only to that address |

The target is an M2 Pro Mac with 16 GB of memory, and the PC version is matched to it. On that kind of Mac, [another project measured Qwen3.5 4B, a similar model,](https://github.com/Generated-Computers/Locals/blob/main/docs/benchmarks/README.md) reading about 750 words in 1.4 seconds and writing about 48 words a second. It used about 4.5 GB of memory, which leaves room for normal apps.

That makes a step of one to two seconds realistic if the screen list stays short. A six-step task would take roughly 6 to 12 seconds. The next size up, Qwen3.5 9B, needs about twice the memory and is likely to crowd out other apps, so it belongs on a private server.

### Which model, and whether to make our own

Use an existing small model as a decision maker now, tune it later if the tests call for it, and do not train one from scratch.

| Rank | Option | What it takes | Verdict |
| --- | --- | --- | --- |
| 1 | Use a ready-made small model to pick from a list | A free download of about 3 GB | Do this first |
| 2 | Tune that model on the steps it gets wrong | A few dozen good examples per app and a rented graphics card for some hours | Do this only if the model is the weak part |
| 3 | Train our own model for operating a computer | Tens of thousands of recorded tasks and a data center | Skip |

**Why option 1 should work.** A decision model does not write long answers. It scores a short list of choices, which is quicker and easier to check. [localdive works this way](https://github.com/EschatiaLabs/localdive/blob/main/docs/benchmark.md). In its own tests on an old Windows PC, the 4B model passed 48 of 51 simple desktop checks and the smaller 2B model passed all 51. LocalSwim will test both and keep the smaller one if it does as well.

**Why option 2 waits.** In [one study](https://arxiv.org/html/2605.28775), tuning small computer-use models on their own mistakes raised their scores by about 11 points. It took under five hours on one high-end graphics card, using 22 to 52 examples per app in the four apps it reported. General practice examples helped much less, so the app needs real failures to learn from first. Examples would be saved only on your computer, and only if you turn that on.

**Why option 3 is out.** [OpenCUA](https://arxiv.org/pdf/2508.09123) used 22,625 recorded tasks, and its small model took 128 data center graphics cards for eight days. That model still finished only about 27% of a standard test, and it was built on top of an existing model.

**Ready-made specialists.** Two are worth keeping as spares:

- **Deem-4B** is trained to make decisions, but [its confidence scores have not been set using desktop tasks](https://github.com/EschatiaLabs/localdive/blob/main/docs/models.md).
- **Holo 3.1 4B** is built to find things in a screen picture. In localdive's check it found all five buttons but failed at choosing a step. It could help when an app does not share its button names.

### Where it will fall short

- **It will be weaker than Skydive on long or visual jobs.** A small model on a laptop cannot match OpenAI's data center. It will also choose worse search words and give up sooner when stuck. Everyday commands are where it can feel as fast.
- **Model-driven clicks may feel slow.** In the nafisfaysal app's tests on an M4 Pro, a request took about 0.5 seconds using button names and 2.5 seconds using a picture. That is why speed is tested first.
- **The Mac now carries more unknowns than the PC.** The prototype has run on a real PC but not on a personal Mac. Its way of blocking the internet on a Mac works, but Apple does not support it, so a macOS update could break it.
- **Rented servers need a narrower promise.** The AI vendor sees nothing, but the hosting company still runs the machine. The app will say this plainly.
- **Web pages can contain hidden instructions.** Text on screen will never count as a command, and risky steps always need your yes.

## Research: Skydive and similar projects

### Why this can stand out

The idea alone is not new. A GitHub search on December 26 found 1,469 projects made since December 10 that mention Skydive. Another "open source Skydive" would get lost.

It is also not a tool for experts. Someone good with typed commands won't switch just to type "open Mail". LocalSwim is for people who know what they want to do but not how to do it, inside the apps they already use.

The gap is proof. Of the nine projects read for this plan, eight can be pointed at an outside AI service. The ninth needs a separate computer with a large NVIDIA graphics card. With those eight, privacy depends on the user picking the right setting.

LocalSwim can make a stronger promise that anyone can check:

- Nothing goes to an AI company. Only you can change that. The first release has no outside AI option at all.
- It works with Wi-Fi off after one model download, except for web look-ups.
- A web look-up sends only the search words, and only after you allow searches for that job. You see every search, and it never sends your screen or voice.
- It has no analytics and no account.
- Each release comes with a test showing exactly what left the computer.
- With a private server, the app shows the exact address in use.

### What Skydive does

Skydive is part of the ChatGPT desktop app. It launched on Mac on December 14, 2026 and on Windows on December 18. You talk or type, and it points, clicks and types in your apps.

| Topic | Skydive |
| --- | --- |
| How it sees | [Live video of the whole desktop, plus your voice, sent to OpenAI](https://openai.com/index/meet-skydive/) |
| What OpenAI keeps | Says it stores no video or audio. If a safety check is triggered, it may keep a transcript, a text summary of the screen and a list of actions |
| Hiding a sensitive window | [No way to block it before the video leaves the computer](https://venturebeat.com/orchestration/openai-unveils-skydive-a-persistent-audio-visual-agent-that-controls-your-entire-computer-by-voice-in-near-realtime) |
| Cost | [Pro at $100 a month gives about 5 hours a week](https://techcrunch.com/2026/12/14/openais-skydive-offers-high-speed-voice-controlled-computer-use/). [Listening counts even when you are silent](https://help.openai.com/en/articles/20001745-using-skydive-on-mac-and-windows) |
| Where | Pro plans are not offered it in the EEA, UK or Switzerland |
| Best at | Fast visual work and moving information between apps |
| Weak spots | [Sometimes acts before you finish talking](https://karozieminski.substack.com/p/openai-skydive-for-mac-review). One reviewer reported that it published an article without waiting for review |

### How Skydive works, and the simple local version

Skydive's published gain is speed, not better judgment. OpenAI says it is [about as accurate as its older screen-control feature, but over five times faster](https://openai.com/index/meet-skydive/), at about 2 minutes a task instead of 11.

"Published" means OpenAI said it. "Outside study" means independent people took the Mac app apart, mainly in [these notes](https://github.com/aezizhu/skydive-reverse-engineering/blob/main/docs/ANALYSIS.md) and [this article](https://borisagain.substack.com/p/the-future-is-real-time-action-putting). OpenAI has not confirmed the outside findings.

| Part | Skydive | How sure | LocalSwim version |
| --- | --- | --- | --- |
| Seeing | Live video of the whole desktop | Published. Outside studies disagree on how many pictures a second | A short text list of the buttons and fields in the front window. A picture only when the list is not enough |
| Hearing | Your voice goes straight into the model, with no speech-to-text step | Published | Version 1 takes typed commands. Version 2 turns speech into text on your computer, then passes it on the same way |
| Thinking | One large model, GPT-6.1 Terra, sees, hears and decides | Published. How it was trained for this is not | A small model that only picks the next step from a short list |
| Acting | Short text commands, one per line, such as move, click and type | Outside study | The same idea, with bigger actions such as "search this site for" |
| Checking | Watches its own actions as they happen and changes course | Published | The app checks after every step: did the window open, is the text in the box, did the page change? |
| Out-of-date steps | Drops commands based on an old view of the screen | Outside study | Checks that the button is still there just before clicking |
| Drawing | Circles, arrows and notes over your apps | Published | A see-through layer with a circle, an arrow, a label and step numbers |
| Memory | Keeps short notes for each task | Outside study | A short text note for each task, stored on your computer |
| Looking things up | No special search tool is described. It probably just uses the browser like a person | Guess | Opens a search in your browser and reads the page |
| Safety | A fast check on every action, then a slower second check when something looks wrong | Published | Fixed rules in the app that the model cannot override |

Nothing found shows Skydive picking out the important parts of the screen and dropping the rest. That is still the right idea for LocalSwim, because a small model gets slower with every extra word it has to read.

LocalSwim will borrow ideas only. The outside notes include code pulled from OpenAI's app, and none of it should be copied.

### Why Freefall can fail with strong cloud models

In a hands-on try, Freefall failed at a Calculator sum and a YouTube search. It was using ChatGPT through Codex, plus Google for live talking, so it sent data to two vendors and still fell short. A missing screen check is not the cause in the current version. [Its main loop](https://github.com/walidboulanouar/freefall/blob/main/src/freefall/brain/loop.py) looks at a new picture after every round and checks before calling a task done. The code and [release notes](https://github.com/walidboulanouar/freefall/blob/main/docs/release-notes/v0.3.1.md) point to other likely causes. Only the logs from a failed run can confirm which one applied.

| What went wrong | Likely cause in Freefall | LocalSwim rule |
| --- | --- | --- |
| Calculator sum never went through | It works behind your front window by default. Before version 0.3.1, typing after "open Calculator" could land in a different app | Bring the app to the front. Confirm it is there before typing |
| Text kept being added to the web address | Repeated typing is a known problem that its code now tries to catch | Clear the box, type once, then read the box back |
| Enter was never pressed | It stops after 6 rounds by default, so it may have run out. It also asks before pressing Enter in some text boxes, though the current version skips that for address bars | Make "search" one action: fill, press Enter, check that the page changed |

The lesson is to give the model fewer and bigger actions, and let the app handle the small steps. That matters even more with a small model.

### Open source projects worth learning from

These findings come from each project's own code and notes. None of the apps was run for this plan.

| Project | Stars | What to learn | Why not use it as is |
| --- | --- | --- | --- |
| [nafisfaysal/OpenSkydive](https://github.com/nafisfaysal/OpenSkydive) | 195 | Small Mac app. Simple clicks took 0.09 seconds in its own tests | Runs only on a Mac. Offers five outside AI services |
| [localdive](https://github.com/EschatiaLabs/localdive) | 671 | Closest to this idea. Local by default, with honest test results | Installed by typed commands. Most simple tasks took 5 to 9 seconds on an old Windows PC |
| [Opensky](https://github.com/saadkamal/opensky) | 8,589 | "Scroll down" took 0.27 seconds from the end of speech, with no AI model | Built around ChatGPT sign-in and outside services |
| [Freefall](https://github.com/walidboulanouar/freefall) | 43,819 | The most popular one. Good stop and confirm controls | Built to work with any vendor |
| [Nanodive](https://github.com/Nanodiveapp/nanodive) | 34 | A 7 MB app with a very simple design for Mac and PC, including a shortcut and a typing box | Supports more than 20 AI providers. Its Windows version builds, but its makers say it is untested |
| [approximatelabs/OpenSkydive](https://github.com/approximatelabs/OpenSkydive) | 21 | Closest to Skydive's live control | Its model does not run on Mac chips yet |

The other three read were [Benson](https://github.com/kenveroworks/benson), [DeskDive](https://github.com/lymvista/DeskDive) and [Open Skydive by Valen](https://github.com/Valen-Team/open-skydive).
