# Field follow-up pack 2 retest

The December 4, 2026 retest used a new detached checkout of `04b38ff954565d04a998d0a050f0b11202ac64a4` after WP3 merged. The register, identity provider and browser profiles started empty. The retest used a synthetic Compose Release installation with the pinned Node and Chromium versions. The setup staged identity startup using its configured healthcheck after a cold-start timeout in preflight. [Supported Compose procedure](operating.md)

## Findings

| Finding | Outcome | Work package | Evidence |
| --- | --- | --- | --- |
| H1 | Fixed | [WP1](https://github.com/resoltico/claimcore/pull/253) | Chromium kept the full boundary amount on one line at 1280px in three locales. Chromium, Firefox and WebKit also check both sides of their actual medium-to-wide transition. A 72px wide-column override made the same amount wrap to three lines in all three engines. |
| H2 | Fixed | [WP2](https://github.com/resoltico/claimcore/pull/254) | The focused host checks observed pre-dispatch shutdown during JSON and multipart reads. All three resilience runs passed. A separate incomplete JSON request read HTTP 503 with `RUNTIME_STOPPING` and `NOT_STARTED`. |
| H3 | Fixed | [WP2](https://github.com/resoltico/claimcore/pull/254) | Preview accepted `"3"` for review and rejected `"03"` with the attachment length error. |
| H4 | Fixed | [WP2](https://github.com/resoltico/claimcore/pull/254) | Each of 15 declared oversize requests returned HTTP 413 with `BODY_TOO_LARGE`, `NOT_STARTED` and `Connection: close`. The focused host checks covered the two-second drain deadline, the 1 MiB cap and zero body reads without admission. |
| H5 | Fixed | [WP3](https://github.com/resoltico/claimcore/pull/255) | The check rejected hand-authored short stems and the unchanged glossary. Twelve focused tests passed after the 14 field entries and three adjacent entries were corrected. |
| H6 | Fixed | [WP1](https://github.com/resoltico/claimcore/pull/253) | The fresh screenshot set covers Cases, case detail and the report at 375, 768 and 1280px in English, Arabic and German. The matrix checked horizontal reflow. The published checks also cover the shared spacing, dense rows and maximum case values. |
| H7 | Fixed | [WP0](https://github.com/resoltico/claimcore/pull/252) | Nine clean, idle registrations were pruned. The dirty worktrees at `/private/tmp/claimcore-field-work.AplsYy2c/admission-control` and `/private/tmp/claimcore-yy3-audit.I1np1v/source` were retained. |

## Field retest results

- The Chromium retest captured 27 layout screenshots. It checked the complete 9,999,999.999 KWD amount at 1280px and document width on all three routes at each test size. The published matrix covers the alternate engines and table transitions.
- Three resilience runs paused each dependency, restarted PostgreSQL, and stopped the host under a burst of 12 writes. The bursts included rate limits and connection resets. Two replies in the second burst reported `RUNTIME_STOPPING`. None reported `INPUT_INVALID`. Every accepted write matched its later settlement, and the session survived each restart. The independent request that withheld part of its admitted JSON body read `503 RUNTIME_STOPPING` with `NOT_STARTED`.
- The attachment preview used the digest of a three-byte synthetic file. The canonical count `"3"` returned `REVIEWED`. The padded count `"03"` returned `REJECTED` with `ATTACHMENT_LENGTH_INVALID` in the input errors.
- The HTTP/1.1 client tried 65,537, 70,000, 200,000, 1,048,576 and 4,194,304 bytes three times each. All received the documented typed reply and close header. Clients can still see a cut connection above the drain budget.
- For G1, both `case.amendRegistration` on an open case and `case.reviseDecision` on a decided case retained their drafts, announced an external revision and displayed both versions in the comparison. The four editor screenshots cover the draft notice and comparison for both actions.

## Qualification

All 21 automatic full main-push checks, including Gate, passed on the tested implementation SHA. Its five Chromium shards passed. Chromium 1/5 passed 114 tests in a 16m 23.747s acceptance step, leaving at least 3m 36s against Playwright's 1,200-second suite limit. Firefox and WebKit each passed 119 cases. The native clients and the three pure and compiled-architecture platforms passed. [Automatic main-push run](https://github.com/resoltico/claimcore/actions/runs/47253474238) · [Chromium shard 1/5](https://github.com/resoltico/claimcore/actions/runs/47253474238/job/144776438178) · [Firefox](https://github.com/resoltico/claimcore/actions/runs/47253474238/job/144776438465) · [WebKit](https://github.com/resoltico/claimcore/actions/runs/47253474238/job/144776438290)

Earlier hosted results and remaining observations:

- The initial WP2 Chromium 1/5 attempt passed 111 cases and left three unrun at the 1,200-second suite and teardown limit. The design matrix took 507 seconds. The retry passed all 114 cases on the same head. Playwright discovery shows that the five-way split puts attachment transport and the design matrix in the same shard despite the CI policy comment. A discovery-only six-way comparison separated those two files and selected the same 442 unique Chromium cases. The merged implementation qualified with the existing partition and limit. [WP2 timeout and retry](https://github.com/resoltico/claimcore/actions/runs/47150665440) · [Discovery notes](https://github.com/resoltico/claimcore/pull/255)
- The earlier WP1 manual run passed 119 cases each in Firefox and WebKit. Its aggregate Gate failed when the macOS ARM64 job was cancelled and the Gate classified it as abandoned. [WP1 manual matrix](https://github.com/resoltico/claimcore/actions/runs/47150682071)
- A supplemental WP2 Firefox run received the held attachment response with HTTP 200 and nine bytes. It timed out waiting for the browser download event after the focus checks had passed. The single hosted retry passed all 119 cases on that head, and the implementation's automatic Firefox job passed on its first attempt. [Initial Firefox failure](https://github.com/resoltico/claimcore/actions/runs/47240600365/job/144732745303) · [Firefox retry](https://github.com/resoltico/claimcore/actions/runs/47240600365/job/144747465608)
- WP0's separate automatic run cancelled the native walkthrough during Playwright dependency installation. WP2's separate automatic run stopped at the SDK-free frontend test waiting for a reviewed-action button. The two disclosure tests passed in three local runs on that SHA, and the later automatic frontend job passed on the implementation merge. [WP0 automatic native job](https://github.com/resoltico/claimcore/actions/runs/47235240182/job/144715143201) · [WP2 automatic frontend job](https://github.com/resoltico/claimcore/actions/runs/47248460228/job/144757753388)

The observed results support E1–E5 in the exercised cases. The evidence manifest verifies all 31 screenshots and eight scenario logs.

## Verification limits

The field retest used synthetic records and ordinary case navigation. A preflight attempt using a direct editor URL immediately after sign-in timed out. Production data and fluent translation review were outside the retest scope. Format 14 remains unreleased. The attachment count check runs before storage.
