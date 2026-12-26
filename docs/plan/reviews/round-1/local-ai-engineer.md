# Local AI engineer, round 1

The approach suits small models, but the draft names no model, memory budget or speed target. Facts below come from evidence.md unless marked "my judgment".

## Points

**1. Major: no models are named, and 8 GB is unproven with speech.**
The action model, vision model, speech model, Windows and the user's apps may all share 8 GB of graphics memory. The best evidence is localdive on an 8 GB card with 2B models, and it skipped tasks that control other desktop apps.
*Change:* add a table for each hardware tier giving model, compression, context size and peak memory. Start tier A with one Qwen3-VL 2B or 4B model for both choosing and vision, and run speech on the processor. Leave at least 1.5 GB free (my judgment). Measure in Phase 0; if it does not fit, raise the minimum.

**2. Major: the bake-off mixes up the app and its model.**
In the independent test, three projects passed 2, 1 and 0 of 4 tasks with an 8B model on an RTX 5090. An 8 of 12 bar may reject every candidate because of the model, which rebuilding would not fix.
*Change:* run each project with its default model, then with one shared model where supported. Record each failure as model, parsing, coordinates, focus or app. Weigh fixable causes as well as score.

**3. Major: there is no speed gate.**
Reported results are a median of 6.8 s per short check on a GTX 1080, and 57.6 s per successful run on a Mac mini.
*Change:* set provisional tier A targets: median 3 s or less per model step, 8 s or less for the slowest 5%, and a visible response within 0.5 s. These are my judgment; reset them after Phase 0.

**4. Major: a valid choice can still be the wrong choice.**
A numbered list prevents unreadable replies, not mistakes. Even Deixis 4B hits its target 55.3% of the time on its own test.
*Change:* always include "none of these" and "ask the user". Check results in code where possible, not by asking the same model. After a failed check, re-read the screen and retry once, then stop and explain. Never auto-retry an action that may already have taken effect. Cap steps per task.

**5. Major: AMD support is assumed.**
None of our evidence is from an AMD card.
*Change:* confirm the test PC's graphics card and memory first. Test llama.cpp's Vulkan version on one AMD and one NVIDIA card before Phase 1 ends. Until AMD passes, label it "experimental". Don't promise Holo4-35B at 24 GB: its 21.3 GB file leaves under 3 GB for everything else.

## Must not be cut

Choosing from a numbered list, with a check after every action. About 15 of 48 replies in the independent test could not be parsed.

## Vote

**Approve with changes.** Phase 0 can start once these changes are in; Phase 1 should wait for proof that memory and speed hold on real hardware.
