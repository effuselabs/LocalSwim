# Open source analyst and skeptic, round 1

**The strongest case against this plan:** 254 clones were listed on 16 December, all days old. localdive already offers local and open source. Reliability is the gap the evidence shows, so LocalSwim earns a separate product only if we can close that gap and upstream won't.

## Points

1. **Blocker: the plan never offers "don't build a separate product".** Contributing upstream is missing, though one coordinate fix took NanoSkydive from 6 of 24 runs to 20 of 24 (evidence.md, besk.tech).
   **Change:** give Phase 0 four outcomes: use a project as is, contribute upstream, extend it, or build a thin core. Before Phase 1, write one page on what LocalSwim offers that the winner's maintainers will not accept. If it is empty, contribute upstream.

2. **Major: the bake-off gate leans towards building from scratch.** A base needs 8 of 12 tasks, but the best project in the independent test managed 2 of 4 simple ones. My judgment: all three may miss, sending us to the riskiest option by default.
   **Change:** record the cause of each failure. Allow two days to fix the best candidate, then rerun. Build only if failures come from its design. Define a passed task as at least 2 of 3 runs. Record exact versions and use the same model where possible.

3. **Major: the leading guess rests on weak evidence.** localdive's 66 of 69 is self-reported, covers short checks, and skipped tasks that control other desktop apps, which is our core. It also had an open Windows "Invalid class string" bug on 16 December.
   **Change:** remove "leading guess" until Phase 0 is done. At least 8 of the 12 tasks must control ordinary Windows apps other than a browser.

4. **Major: licensing covers code but not models.** Holo4-27B shows the danger: stronger, but non-commercial. evidence.md gives no license for Qwen3-VL or any speech model.
   **Change:** list every bundled item with its version, source, license and redistribution terms. Block a release if an entry is missing or bars commercial use. Exclude DiveMakeup while its license is disputed. Choose our license after the base: if we extend localdive, use Apache-2.0 throughout, which is simpler than mixing in MIT.

5. **Minor: no response to upstream churn, and no stop rule.**
   **Change:** pin the base to one version, review upstream every two weeks, and offer general fixes back. If Phase 1 misses 95% after one extra week, or an existing project meets our scorecard, pause and ask the partners whether to continue.

## Must not be cut

The Phase 0 bake-off on the test PC, with failures published. It is the cheapest way to learn whether this product should exist.

## Vote

**Approve with changes.** The narrower promise is honest and Phase 0 is worth doing, but my approval covers Phase 0 only until point 1 is resolved.
