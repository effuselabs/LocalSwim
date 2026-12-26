# Delivery and release engineer, Mac change

**Arithmetic:** every column adds up, and the option table matches it.

**Shipping:** I agree with the recommendation.

## Changes

**1. Blocker: the Windows pass has no visible proof.** The plan says "9 of 9" at 0.3 s and links to the prototype page. That page says "Not yet run on the test PC" and shows different trials. If the run happened, add its raw results, commit and PC specs to that page before merging. Otherwise use, in the platform table:

> "Passed 14 of 15 (2B) and 15 of 15 (4B) on GitHub's machines. Not yet run on the test PC"

and in Phase 0:

> "Windows: not yet run on the test PC."

**2. Major: the Mac does hold up Windows.** Phase 1 waits for the Mac prototype, on a Mac whose model we don't know. The recommended option also adds 2 to 3 weeks to Windows. Replace its trade-off with:

> "The partner on a Mac has a build from Phase 1. Windows ships about 2 to 3 weeks later than if built alone. After Phase 1 starts, a failed Mac gate does not delay Windows. The Phase 0 week starts once the partner's Mac is available."

**3. Major: Mac signing has nobody responsible and no date.** Phase 1 needs a signed installer on a clean computer, and the partner's everyday Mac isn't clean. Add to "Signing":

> "Before Phase 1 ends, the partners choose who holds the Apple account and whose name appears. Signing keys stay in protected CI secrets. The clean-Mac test uses a freshly erased or rented Mac."

## Must not be cut

Separate gates and published raw results for each platform.

## Vote

**Approve with changes.** The estimates add up, but the Windows pass must be provable first.
