# Delivery and release engineer, round 2

## Round 1 points
1. Effort: **partly**. Table adopted, but Phase 0 grew.
2. Test PC: **resolved**.
3. Signing and updates: **partly**. No early signed-installer test.
4. Traceable releases: **partly**. Scorecard isn't tied to the signed build.
5. CI proof: **resolved**.

## Remaining changes
**1. Major: Phase 0 no longer fits one week.** Three projects, two models, 12 tasks and 3 runs make 216 runs. The fix rerun adds 36; two close projects at 10 runs add 240. At an assumed minute each, that is 8 hours before setup or debugging. Two days of fixes sit inside that week too. Blocked internet conflicts with web tasks.

*Phase 0 row:* "15-25 h | 4-6 h | 2 weeks". *Total:* "75-140 test hours, 30-45 h of people's time, 8-13 weeks."
*Add to the bake-off:* "Models are downloaded first. Web tasks use test pages hosted on the PC."

**2. Major: The partners get a Phase 1 build before confirmations exist (Phase 2).** This contradicts promise 4. Phase 1's stop target also includes spoken stop, but voice arrives in Phase 2.

*Add to Phase 1's result:* "confirm list enforced in code". *Replace "confirmations, voice" in Phase 2 with:* "voice, including spoken stop". *Phase 1 gate:* "key, button and mouse stop targets met".

**3. Major: signing and final testing can miss the shipped file.**

*Add to Phase 1's result:* "signed test installer opened on a clean PC with Smart App Control on".
*Replace Phase 4's gate with:* "full scorecard and real-model no-network test pass on the exact signed installer, then committee sign-off".

## Cut
Run the shared model only on the two leading projects, saving 36 runs.

## Vote
**Approve with changes.** These are wording and schedule fixes, not a redesign.
