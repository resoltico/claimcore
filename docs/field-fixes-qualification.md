# Field fixes qualification

The field pack archive matched its SHA-256 sidecar. Qualification cloned merged main at
`667c88564c6f5d952a43e442cf7126d6de2f50f6`. The tested source tree matches the head that passed
the CLI and administration Gate. A fresh local Compose project used a Debug server and a Release
CLI on .NET 11.0.100. The browser probes used Node 26.13.1 and the pinned Playwright engines.
The register used Europe/Riga as its business zone and contained synthetic accounts and cases.
Installation format 14 retains its public number. The new identity and schema baseline refuse
earlier development format-14 stores. The WP2 startup control verifies refusal and unchanged store bytes.

| Work package | Pull request |
| --- | --- |
| Repository state | [WP0](https://github.com/resoltico/claimcore/pull/236) |
| Admission | [WP1](https://github.com/resoltico/claimcore/pull/237) |
| Core values, edits and refusals | [WP2](https://github.com/resoltico/claimcore/pull/238) |
| Vocabulary | [WP3](https://github.com/resoltico/claimcore/pull/239) |
| Web and audit | [WP4](https://github.com/resoltico/claimcore/pull/240) |
| CLI and administration | [WP5](https://github.com/resoltico/claimcore/pull/241) |

## Retest

The account and case controls started from the fresh register. The administration probes did their
owner recoveries after the CLI checks because those recoveries replace the synthetic owner.
The close-out uses the same product code and generated contract contents as the tested revision.

| Stage | Effective exit | Assertions | Observations |
| --- | --- | --- | --- |
| smoke | 0 | 0/0 | 10 |
| b-people | 0 | 71/71 | 46 |
| c-case | 0 | 58/58 | 81 |
| d-work | 0 | 46/46 | 13 |
| e-attach | 0 | 32/32 | 73 |
| f-reads | 0 | 58/58 | 33 |
| g-http | 0 | 56/56 | 57 |
| g2-stall | 0 | 0/0 | 6 |
| h-delivery | 0 | 15/15 | 30 |
| seed | 0 | 0/0 | 30 distinct cases |
| k1-matrix | 0 | 324/324 | 162 |
| k2-flow | 0 | 4/4 | 19 |
| k3-flow | 0 | 0/0 | 24 |
| k4-flow | 0 | 0/0 | 19 |
| k5-flow | 0 | 36/36 | 30 |
| k6-money | 0 | 14/14 | 0 |
| k7-money-ambiguous | 0 | 14/14 | 0 |
| m-stress | 0 | 0/0 | 12 |
| m2-browsers-five | 0 | 2/2 | 8 |
| m2-browsers-ten | 0 | 2/2 | 5 |
| l-resilience | 0 | 2/2 | 19 |
| n-admin | 0 | 2/2 | 2 |

Stages without assertions produced runtime observations or the seeding artifact. The original
`retest-manifest.tsv` records the first process exits. For the two repeats, the effective results above
use the terminal summaries and JSONL from the corrected runs. A fresh synthetic register at merged
revision `e800e44d5360bc5b7b908a9a06f4448b89f15245` independently confirmed the actual process exits.

| Stage | First exit and evidence | Corrected historical evidence | Fresh repeat exit |
| --- | --- | --- | --- |
| `f-reads` | 1 after 26 checks. The retired view selector stopped the fixture. | `f-reads-final.log` and final JSONL show 58/58. | 0 with 58/58 |
| `k2-flow` | 1 before the first assertion. The fixture used the other platform's shortcut. Later attempts lost Find in the longer flow. | `k2-flow-fresh-route.log` and final JSONL show 4/4 after opening Find on the freshly read case. | 0 with 4/4 |

The companion `reconciled-wp6-manifest.tsv` retains both sets of exits. Its fresh exit evidence comes
from `audit-final-exits.tsv`, whose runner captured each process status directly.

All 22 administration commands returned their expected exit codes. The unknown command retained
`frob` as its token. Generation zero returned the typed invalid value. Both maintenance checks
passed and the final recoveries acted on the disposable register. Its services are stopped.

## Browser and load evidence

The responsive pass completed 324 checks across nine languages. K5 passed 36 checks, including
18 axe scans and the real new-tab sign-in and draft restoration. The K6 and K7 amount matrices
passed 14 checks each. They verified the exact preview decimals and the distinction between local
syntax refusal and currency precision refusal.

Paced browsing completed 51 case loads across five browser pages and 106 across ten pages, with
zero HTTP 429 responses. The five-account paced API run admitted 576 requests with a 61 ms page
median and a 251 ms page p95. The deliberate burst of 20 simultaneous page loads returned 42
HTTP 429 responses under the per-account limits. A normal read completed in 28 ms during the
32-request stalled-body probe.

Firefox and WebKit reported zero runtime errors before screenshots. The separate WebKit
screenshot phase recorded four style CSP diagnostics and two context-load diagnostics.

## CLI and host evidence

The CLI retest passed 112 checks, including every printed action exercised with its required
values, both attachment-download selectors, the runtime's help commands, and exact confirmation
declines and EOF. A note sent to a closed pipe exited 3 and named the recorded operation. The
literal pipe to `true` also returned writer exit 3. An independent case read confirmed the notes
were recorded. Both the CSV header pipe and the CSV pipe with no reader returned 3.

Cookie and bearer requests admitted identity encoding and refused gzip with HTTP 415. The
declared oversized request returned HTTP 413 with `BODY_TOO_LARGE`. After session termination
the note request returned `SESSION_REJECTED` before antiforgery validation, and an independent
lookup confirmed it remained pending.

A fresh sign-in immediately after re-enable reported `SIGN_IN_REQUIRED` and a UTC retry time
4.254 seconds in the future. A sign-in after the indicated time returned an active requester.
The deployed server's help named `claimcore-server serve`. The documented CLI function selected
the generated profile and left the parent Node process's XDG state directory unchanged.

## Fixture corrections

- The account fixture expects `ACTOR_CHANGED` for the stale actor write and obtains a fresh sign-in
  after the configured clock allowance. The case and work fixtures use the current business date.
- The decision fixture uses the revision action for an existing decision. It checks refusal of
  retired correction inputs. The completed reminder is checked in an observed list response.
- The read fixture uses the adopted reminder selectors and checks refusal of the previous selectors.
  Business dates and explicit UTC instants are separate filters for the audit API. The fixture
  checks both range rules. The CSV witness puts a harmless formula-shaped string in an exported
  external reference.
- The browser login helper initially waited for an authenticated session without sending the
  contract header on the probe. The successful browser run used the checkout’s contract identity.
  The amount probes compare authored decimals with the actual preview request. A separate local
  validation control checks malformed amounts for zero dispatched previews.
- An isolated Find probe held the next authorization response. The dialog and case reference were
  masked at the 15-second display deadline. Fresh authorization allowed the same case to reopen
  Find and show the check-digit reason. An interrupted Find query must be entered again.
- The hosted WebKit trace caught a setup payment form crossing that same deadline during amount
  entry. The payment qualification now obtains fresh case authorization before each setup write.
  The separate draft qualification checks masking, recovery and a fresh review after suspension.
- The HTTP lab records the eager oversized write separately and verifies a structured refusal from
  a declared oversized body before its transfer. The CLI lab checks a pipe with no reader and
  confirms the recorded write independently.

## Vocabulary

The structural guard passed for the Presentation, CLI, and Web catalogs. On the adopted glossary,
the pack’s lexical report produced 157 matches. Each corresponds to an explicitly declared
alternate sense. It produced no rejected forms under the adopted glossary. Updated translations
remain marked machine-made pending fluent review.

## Merged-main follow-up

The required [main-push Gate](https://github.com/resoltico/claimcore/actions/runs/46966198939/job/143795561143)
failed at `e800e44d5360bc5b7b908a9a06f4448b89f15245`. Chromium shard 4/5 passed 85 of 86 tests.
The lost accepted reply journey timed out waiting for the discard confirmation on return from Settings.
The [original job and trace](https://github.com/resoltico/claimcore/actions/runs/46966198939/job/143770943726)
recorded Close enabled and stable at 377838.5 ms, a recovery lookup abort at 377843 ms, and the click
at 377859.4 ms. The snapshot after the click showed both header buttons disabled.

The unmodified journey passed in a focused Darwin ARM64 repeat. A second focused repeat held a
lookup until the returned editor had an enabled Close button. Releasing it as a transport failure
disabled the button. The button's DOM click method in that interval left consent closed. A
Playwright click after the button re-enabled opened consent. The fixture now parks only that
operation's passive lookup until manual replay. It retains both consent checks, exact resend bytes,
the `ALREADY_ACCEPTED` receipt, and a case revision of 2. Local published Chromium on Darwin ARM64
passed all seven selected tests across the replay, report and links, and payment correction specs
on the first attempt.

[PR #243](https://github.com/resoltico/claimcore/pull/243) passed its hosted Gate at
`d8539a2f1898b267996097decbc5c9d513a289ca`. Chromium shard 4/5 passed all 86 tests on the first
attempt, including the lost accepted reply journey.
[PR Gate](https://github.com/resoltico/claimcore/actions/runs/47005513756/job/143924551074) ·
[PR Chromium 4/5](https://github.com/resoltico/claimcore/actions/runs/47005513756/job/143911284407)

The automatic full push Gate passed at delivered product revision
`700cb595bd1c93ae03b2dc53d32453a8b874a158`. Its tree matches the reviewed PR head. Chromium
shard 4/5 again passed all 86 tests on the first attempt.
[Main-push Gate](https://github.com/resoltico/claimcore/actions/runs/47010001143/job/143938827384) ·
[Main Chromium 4/5](https://github.com/resoltico/claimcore/actions/runs/47010001143/job/143927108956)

The vocabulary audit covered 93 English `not` markers across 90 entries in the three catalog
families. The [vocabulary source](../src/ClaimCore.Presentation/Messages/concepts.json) defines
44 concepts. All 27 original catalogs passed once translated rejected forms were
checked for every concept after masking the message's allowed forms. No existing translation
needed an exemption or wording change. Appending Spanish `caso` to `task.work.update.label` passed
the old guard and failed the corrected guard with the exact catalog, key, and concept.

## Findings

| Finding | Outcome | Work package | Evidence |
| --- | --- | --- | --- |
| F01 | Fixed | [WP1](https://github.com/resoltico/claimcore/pull/237) | Five and ten browser pages completed 51 and 106 paced loads, with zero throttles. |
| F02 | Fixed | [WP1](https://github.com/resoltico/claimcore/pull/237) | The pre-body ceiling held 16 of 300 requests in admission qualification. A normal read completed in 28 ms during the merged-main stalled-body probe. |
| F03 | Fixed | [WP1](https://github.com/resoltico/claimcore/pull/237) | The provider quota and real sign-in burst passed, including 30 fresh sign-ins in 1.868 seconds in the admission lab. |
| F04 | Fixed | [WP3](https://github.com/resoltico/claimcore/pull/239) | All 27 catalogs passed the guard, which rejected the seeded vocabulary errors. The adopted glossary produced zero unexplained lexical matches. |
| F05 | Fixed | [WP2](https://github.com/resoltico/claimcore/pull/238), [WP4](https://github.com/resoltico/claimcore/pull/240) | Independent first and revision controls and the live revision review preserve the original decision basis. |
| F06 | Fixed | [WP2](https://github.com/resoltico/claimcore/pull/238), [WP4](https://github.com/resoltico/claimcore/pull/240) | Exact minor units, 17 locale round trips, and 28 merged-main amount entry checks. |
| F07 | Fixed | [WP2](https://github.com/resoltico/claimcore/pull/238) | No-change refusals and recorded replay checks cover preview, execution, and replay. |
| F08 | Fixed | [WP4](https://github.com/resoltico/claimcore/pull/240) | Seeded edit controls are visible, and the untouched submission is refused as no change. |
| F09 | Fixed | [WP4](https://github.com/resoltico/claimcore/pull/240) | The conflict controls compare the authored values with the reviewed and latest versions. |
| F10 | Fixed | [WP2](https://github.com/resoltico/claimcore/pull/238), [WP4](https://github.com/resoltico/claimcore/pull/240) | Typed requester and area refusals, 71 account assertions, and the owner/auditor trail cases. |
| F11 | Fixed | [WP2](https://github.com/resoltico/claimcore/pull/238), [WP4](https://github.com/resoltico/claimcore/pull/240) | The ended note returns 401 before antiforgery, stays pending, and is editable after same-account sign-in in a new tab. |
| F12 | Fixed | [WP2](https://github.com/resoltico/claimcore/pull/238) | ASCII sign-in and SMTP parsing controls and the published invalid issuer and control-character cases. |
| F13 | Fixed | [WP2](https://github.com/resoltico/claimcore/pull/238) | The attachment suite retains the emoji filename’s extension and verifies rejection and transfer controls. |
| F14 | Fixed | [WP2](https://github.com/resoltico/claimcore/pull/238), [WP4](https://github.com/resoltico/claimcore/pull/240) | Folded and accented Find queries return the same case, and the keyboard rerun observes the check-digit reason. |
| F15 | Fixed | [WP2](https://github.com/resoltico/claimcore/pull/238), [WP4](https://github.com/resoltico/claimcore/pull/240) | The returned list and CSV expose both references and the CSV witness verifies incident date and country. |
| F16 | Fixed | [WP4](https://github.com/resoltico/claimcore/pull/240), [WP5](https://github.com/resoltico/claimcore/pull/241) | Audit filters use current account wording, preserve raw identifiers, and give selected accounts a stable picker state. Both date bounds were exercised. |
| F17 | Fixed | [WP4](https://github.com/resoltico/claimcore/pull/240) | The report shares the case filters and its published test traverses all 51 months and exports them. |
| F18 | Fixed | [WP5](https://github.com/resoltico/claimcore/pull/241) | The live default list shows data, its basis, and exactly one runnable continuation. |
| F19 | Fixed | [WP5](https://github.com/resoltico/claimcore/pull/241) | All 57 emitted action lines in the selected contexts passed dry-run after supplying required values. |
| F20 | Fixed | [WP5](https://github.com/resoltico/claimcore/pull/241) | The two-line scalar errors identify the value and rule. Missing, unreadable and non-file cases and both download selectors passed. |
| F21 | Fixed | [WP5](https://github.com/resoltico/claimcore/pull/241) | Terminal declines and EOF return 130, and missing noninteractive consent returns 64 before a request. |
| F22 | Fixed | [WP5](https://github.com/resoltico/claimcore/pull/241) | Independent native and browser date witnesses cover 17 locales. The regional commands also passed. |
| F23 | Fixed | [WP5](https://github.com/resoltico/claimcore/pull/241) | The literal pipe and the no-reader pipe return 3 with a recorded operation, verified by a later note read. |
| F24 | Fixed | [WP4](https://github.com/resoltico/claimcore/pull/240) | The live offline status masks case facts, and the online editor retains the draft. |
| F25 | Fixed | [WP4](https://github.com/resoltico/claimcore/pull/240) | The malformed account route is part of the 324-check browser scan and the routed recovery controls. |
| F26 | Fixed | [WP4](https://github.com/resoltico/claimcore/pull/240) | Bookmarked valid filters use their declared labels and invalid names show the unknown-filter flow. |
| F27 | Fixed | [WP4](https://github.com/resoltico/claimcore/pull/240) | The currency hint follows the amount hint, and picker guidance concerns selection. |
| F28 | Fixed | [WP4](https://github.com/resoltico/claimcore/pull/240) | Ordinary and maximum classic-scrollbar fixtures passed, along with stable one-line references and selectable medium dates. |
| F29 | Fixed | [WP4](https://github.com/resoltico/claimcore/pull/240) | The attachment fixture verifies separate facts and action rows, equal controls and stable dialog geometry. |
| F30 | Fixed | [WP4](https://github.com/resoltico/claimcore/pull/240) | The recovery route passed the single-heading and panel controls. |
| F31 | Fixed | [WP3](https://github.com/resoltico/claimcore/pull/239), [WP4](https://github.com/resoltico/claimcore/pull/240) | Arabic rendering uses the catalog separator and isolates numerals. |
| F32 | Fixed | [WP5](https://github.com/resoltico/claimcore/pull/241) | The actual CLI schema help omits ZZ. |
| F33 | Fixed | [WP5](https://github.com/resoltico/claimcore/pull/241) | The deployed server help names `claimcore-server serve`. |
| F34 | Fixed | [WP2](https://github.com/resoltico/claimcore/pull/238), [WP5](https://github.com/resoltico/claimcore/pull/241) | The admin probe retains the unknown command token, rejects generation zero as invalid, and refuses the invalid owner input. |
| F35 | Fixed | [WP4](https://github.com/resoltico/claimcore/pull/240), [WP5](https://github.com/resoltico/claimcore/pull/241) | The host lab gives HTTP 415 for gzip in cookie and bearer requests. |
| F36 | Fixed | [WP5](https://github.com/resoltico/claimcore/pull/241) | The live retry time was UTC and a later sign-in returned an active requester. |
| F37 | Fixed | [WP4](https://github.com/resoltico/claimcore/pull/240) | The empty opening review includes parties under **Not entered**. |
| F38 | Fixed | [WP5](https://github.com/resoltico/claimcore/pull/241) | The global option definition and distinct case and reminder view rows passed on the actual CLI. |
| F39 | Fixed | [WP5](https://github.com/resoltico/claimcore/pull/241) | The documented wrapper selects the CLI profile and preserves the parent Node process’s XDG state directory. |
| F40 | Fixed | [WP0](https://github.com/resoltico/claimcore/pull/236) | The prunable worktree registration was removed in the repository-state package. |

## Verification limits

The load timings come from the isolated synthetic register. Production workload and external SMTP
delivery remain unverified. The catalog guard verifies structure and vocabulary. Fluent review
of the machine-made translations remains pending.
