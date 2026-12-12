# Changelog

## [Unreleased]

### Action required

- Settle CLI recovery attempts before upgrading. The local journal moves to format 5 and refuses older records.
- Install .NET 11 runtime patch 11.0.1 or later before upgrading framework-dependent installations.
- Update repeated CLI JSON rows to unprefixed field names and lowercase choice tokens. Use `case` or `caseId` for case grants.
- Use `--details` on write receipts when you need the full accepted case.
- Regenerate API clients for typed activity subjects, review notices, attachment name changes, service-account refusals, grant restrictions, receipt snapshots and absent balances.

### Changes

- Local evaluation setup writes a private service-client credential file for CLI automation.
- Review shows filename changes before upload. Attachment names retain spaces, dashes and common punctuation.
- Open the attachment row menu for downloads, previews, withdrawal and details.
- On phones, open More views to reach tabs that do not fit.
- CLI help keeps flags with their commands, lists configuration and exit-code topics, shows row examples and the effective profile path, and links to matching release docs.
- CLI lists show the party, attachment and account IDs needed for follow-up commands. Context lists role scopes.
- CLI receipts show recorded effects, including role scopes for account admissions.
- Recovery list reads the private local journal offline and marks the listing as unchecked.
- Allow one active write and four queued writes per principal. Web and CLI retry once on a rate limit before execution.
- Activity and stale-edit reviews name each recorded act and its disclosed subject. Erased and withheld subjects are omitted.
- Case lists label the headline and attention as Overview. The CLI gives the next reminder its own column. Case details show Status and Payment progress.
- Payment and correction reviews flag a currency mismatch, and payment sections explain when other currencies are excluded from coverage.
- Grant and admission reviews show human-only capabilities that a service account cannot exercise.

### Fixed

- Return JSON 404 for unrecognized API and health paths.
- Access-request confirmation says the request was recorded.
- Correct German reminder compounds and Chinese, Spanish and Latvian wording.
- Count messages use cardinal plural forms in the selected language.
- The CLI clears definitively refused attempts with IDs it minted.
- CLI sign-in identifies an unreachable identity provider.
- Case advice lists actions on the current case. Human-only work refusals identify the account restriction.

### Security

- Update the .NET runtime and libraries to 11.0.1 to fix denial of service (GHSA-jhxf-6qff-p2jg / CVE-2026-128145).

### Contributors

- Mark unreviewed translations and declare complete plural families for messages with a count.
- Use .NET SDK 11.0.101. CI checks the SDK, container images and runtime-band NuGet pins together.
- Use Node.js 26.15.0 for frontend builds.
- Playwright bundle upgrades run the full Firefox qualification on their pull requests.

## [0.26.0] - 2026-12-08

- Start a [fresh format-14 installation](docs/operating.md#install-a-fresh-register). Stores from v0.25.0 (format 13) and earlier development format-14 builds are refused.
- Settle unconfirmed operations against the v0.25.0 installation before replacing it. Keep its build and keys for its backups and unresolved operation IDs.
- Remove `CLAIMCORE_WEB_MAX_JSON_BYTES` from deployments. The fixed JSON request cap is 65,536 bytes, and OpenAPI publishes the byte profile.
- Update server, Web, CLI and [API clients](docs/integrating.md#http-admission) together for typed host failures and exact paths and headers. Omit the representation header on binary reads and CSV.
- Regenerate API clients. HUMAN entries and columns drop `recorded`. The Core omits unrecorded facts and supplies empty messages; render what it sends.
- Regenerate API clients. HUMAN `RegionRowGroup` replaces `titleId` with presented `title` and adds required `countKind`. `case.summary` DATA uses `groups` with nested currency totals.
- HUMAN case and reminder lists return grouped party names as `PARTY_NAMES` values. Regenerate clients that consume HUMAN documents.
- Generic JSON admits escaped U+0000 in names and values. OpenAPI declares the installation binding required on successful CSV responses.
- Use `casesInGroup` in place of `count` in [summary CSV](docs/integrating.md#case-reports). The case count repeats on each currency row.
- Cases and CSV include policy numbers and insurer claim references. CSV includes incident date and country. Search folds accents and reports invalid reference check digits.
- Use next reminder in JSON, CSV and CLI, including `NEXT_REMINDER`, `NO_PENDING_REMINDER` and `--next-reminder-timing`. Restart saved queries using the previous selectors.
- Use typed CSV and attachment refusal codes for automation. Attachment transfers still require verified delivery metadata. Wrong-method replies include `Allow`.
- Amounts and exact totals admit at most three decimal places. Attachment digests must use lowercase hexadecimal.
- Amounts respect currency minor units. Sign-in IDs and digest addresses have stricter input rules. Attachment names retain usable extensions when the original stem is empty.
- Send attachment byte counts without leading zeros. Shutdown during body intake returns `503 RUNTIME_STOPPING`. Admitted overages get a bounded drain before HTTP 413.
- Early HTTP/1 refusals signal connection closure when the declared length exceeds the active transport cap, including uploads refused before intake.
- Refuse compressed HTTP request bodies. Show when to retry sign-in just after re-enabling an account.
- Server version JSON has one shape, bare probe reports usage, and an expected maintenance conflict emits no storage failure log.
- Actor refusals report inactive account state and area permissions. Ended browser sessions return HTTP 401.
- Use `case.reviseDecision` to update an existing decision. Omitted values stay as recorded. In `case.correct`, send the fields to change or specify `CLEAR` for the decision.
- Update [CLI automation](docs/integrating.md#cli-use) for aggregate batch exits, nonzero incomplete output and correlated `NOT_SENT` preparation failures. Read individual frames for request outcomes.
- For named JSON verbs, read confirmation guidance on stderr. Cancelled consent produces one correlated `NOT_SENT` frame and exits 130.
- CLI scalar usage errors name the rejected input, value and rule, then direct users to its help topic. Review declines exit 130 in text and JSON.
- If stdout closes after a confirmed write, the CLI exits 3 and reports the recorded operation ID on stderr.
- Use `--actions` for runnable CLI hints. Default text reads show results, the core recommendation and any next-page command.
- Use `--language` and `--display-locale` before or after any CLI command. After `--` they are ordinary arguments.
- Report links keep the grouping and active filters through reload and browser history.
- CLI tables keep all primary and secondary columns and katakana words whole, choose widths for the fewest lines, fall back to complete records when needed, and repeat headings after layout changes.
- CLI tables keep columns in logical order in bidirectional terminals by isolating each cell on lines with right-to-left text.
- HUMAN note and payment regions report their count once. Timeline headings show a count when the first page contains the complete activity.
- Web uses the core language defaults for first-visit regional formatting. Spanish and Arabic counted headings use corrected wording.
- CLI entry regions and table sections attach the colon to each label and align values and continuation lines by terminal cells. Empty sections and tables print their empty message without a header.
- Narrow CLI records indent values and separate rows. Joined case attention and state share one localized list.
- CLI and Web group headings count cases, reminders or related cases, and CLI region counts use localized count messages. Three Arabic messages now place commas directly after the preceding text.
- CLI help names each operand as the usage line does, for example `CASE-REFERENCE` and `ATTACHMENT-ID`.
- Web reports show group counts above their currency rows. Stacked tables show the first column label under each group heading.
- In the web Cases list, the due date stays beside the first line of the reminder action when space permits. Longer actions wrap in full below the status chips.
- Case and report breadcrumbs share a top inset, and case header cards align with the page.
- Settings shows hints below option names and exposes the active device theme as an accessible description.
- Report grouping keeps focus on Group by. Submitting or clearing a search keeps focus in the search field. Clearing an applied filter moves focus there too.
- An editor link opened while the sign-in landing page is loading keeps its destination.
- The compact sidebar keeps the account control within the rail and names the account for assistive technology. The full caption appears on desktop.
- Desktop pages share a sidebar width and gutter. Cases adapts its columns to the table width, keeps ordinary amounts together, and uses the same padding on every edge of the case header.
- Web amounts stay on one line when space permits, including large report totals. Narrow displays wrap between digit groups and keep the currency with the final group.
- Case report links back through a breadcrumb, and case groups and draft notices have more space.
- Arabic amount entry accepts unambiguous ASCII decimal and grouping separators.
- Open case forms keep drafts through refreshes, offer conflict review, and restore masked drafts after case-scoped access returns.
- Conflict review omits the history denial when full access is verified and the refresh has no history document.
- The case tracker names the payment coverage stage and shows Payment covered when reached. The reminder panel is titled Reminders.
- Web and CLI refusals name the required role or explain the inactive requester’s next step.
- `case.open` reports `NOT_AUTHORIZED` for missing installation registration permission. The web new-case route shows that advice and announces maintenance once.
- Case reports show removable filters and put CSV export beside the heading. Case rows show the first attention item and count the rest.
- Web edits show current values, send only changed update fields and compare authored values against the reviewed and latest versions.
- Web amounts use the chosen display locale and show the selected currency’s decimal limit.
- Show offline and ended-session status. Keep local Settings available offline and restore the in-memory draft only for the same verified account and installation.
- Ending your own browser sessions clears the initiating tab's draft and offers sign-in in a new tab after confirmation.
- Keep keyboard focus in browser session termination dialogs during submission so Escape works after an unconfirmed reply.
- Use the runtime's admitted time-zone rules for disclosure trail business-date filters.
- Keep keyboard focus on the route heading when the same account's workspace is rechecked.
- Find shows external references and invalid check digits. Reports list their filters. The access and export log uses readable case references, current account names and business dates.
- Use medium dates, keep case references on one line in every wide table (text columns narrow to make room) and put attachment actions on their own row.
- Keep the selected account in audit filters without searching its display label again.
- Scope the local CLI configuration and state directories to the CLI process so other tools use their usual paths.
- Report specific owner issuer and sign-in ID errors from initialization and recovery, including a missing origin slash.
- Refuse a revocation when its stored role assignment could never have been admitted, preserving the ledger for projection recovery.
- Identify payment entries by reference and payment ID before choosing. Review the former entry, replacement and exact per-currency changes.
- Review effective capabilities before changing roles. Requests that change no values are refused without recording a version.
- Review returns focus to a visible heading. Discard confirmation starts at Keep editing, and exact confirmation explains mismatches before submission.
- Use Try preview for eligible attachments. Cancel a pending transfer in Web. A cancelled upload that may have reached the server can be settled by operation ID.
- CLI download refuses occupied output paths before sign-in. Downloads verify the selected attachment's bytes before creating an output file.
- [Request admission](docs/operating.md#request-admission) queues authentication and reads with deadlines, caps in-flight requests per account and gives busy sign-ins an HTML recovery page.
- Browser workspace documents load during authentication pressure. A session storage interruption keeps sign-in state distinct from an expired session or unconfirmed logout.
- Readiness requires fresh primary and witness observations within their deadlines. Diagnose each component separately and allow the documented shutdown grace.
- CSV reserves capacity before buffering, releases storage before delivery and bounds the total write. The streaming TLS profile correlates gateway and host logs.
- React Aria clears announcements through its published Trusted Types fix. ClaimCore keeps external styling for the hidden live region.
- Web lint uses the patched minimatch release for GHSA-3924-r96c-gp9w.
- CI reuses npm downloads for package installs and refreshes Ubuntu package indexes once per browser job.
- Full CI splits WebKit acceptance into two jobs so the engine cases complete within the suite deadlines.
- Verification shares acceptance build preparation and keeps private native test evidence on failure.
- Decoder checks mutate admitted CLI frames and reuse each strict HTTP parse across endpoints with the same limit.
- Compose smoke runs isolate their installation and remove their temporary containers, volumes and image tags. Local setup reports incompatible OpenSSL before creating configuration.
- Vocabulary checks enforce short-stem rules from Unicode script in every language. Terms written entirely in Han, Hiragana, Katakana or Hangul are exempt.
- Enforce one term per concept and language across all nine Presentation, CLI and Web catalogs.
- Reject prohibited vocabulary in translations when the English source uses the word in another sense.
- Clean up authorized, idle worktrees after isolated verification. Keep dirty checkouts registered and preview expired registrations before pruning. See the [guide](docs/contributing.md#first-checkout).
- Web builds derive production license checks and notices from pinned npm. Optional Canvas binaries receive the shared license text.
- Dependabot skips Playwright 1.65.0 through 1.65.2 while their bundled Firefox revision fails browser qualification.

## [0.25.0] - 2026-11-29

- Start a [fresh format-13 installation](docs/operating.md#install-a-fresh-register). Keep the prior matching build and installation material for old backups or accepted attempts.
- Deploy matching server, Web and CLI builds and regenerate API clients. Case facts no longer carry the reference. Earlier development format-13 installations are incompatible.
- Update CSV clients to require the completion header and matching continuation. Restart saved export traversals and omit `--consistent-snapshot` with CLI CSV.
- Choose grant scope explicitly. Use `--installation`, `--case-id` or `--case-reference` for grant and revoke. Use repeated `--grant JSON` rows for admission.
- Grant, revoke, admission and link requests use tagged case selectors and scopes. Regenerate API clients and update `--grant JSON` rows to use the tagged scope.
- Use `nextActionTiming` or `--next-action-timing` for case filters and `ASSIGNED_TO_ME` or `--assignment assigned-to-me` for recorded assignments. The reminder `due` filter stays.
- Replace saved Web party and payment edit links with links from the current case workspace. New links use one partyId or paymentId query parameter.
- Coordinate the digest schedule across hosts. The recovery witness retains both dispatch dates. An uncertain relay attempt never resends, including after restore.
- Paged case, reminder and report CSV refuse a changed selection. CLI CSV with `--all` marks earlier stdout bytes incomplete and exits nonzero if a later page fails.
- Export grouped or ungrouped case reports from Web with the current filters. Report DATA includes `authorizedScopeEmpty` to distinguish an empty accessible scope from a selection with no matches.
- Cases Due today includes any pending reminder due today. A case can also be overdue. Earliest next action timing still drives the timing filter and report facet.
- Case and reminder tabs count the full filtered selection in the same read as the rows. Web restarts paging after a register change. Shell badges keep their overview.
- Mine shows active, open work you can read and manage. Use Assigned to me for retained assignments. Supervisors can still hand over work from unavailable assignees.
- Digests check database time at startup and after wakeups. Catch-up uses the latest reached slot and covers the authorization day. Empty polls leave the day available.
- Add related case requires one selector, keeps the form open on input errors, and focuses the field to correct.
- Authorized case reference bookmarks open the canonical Case ID URL and keep the selected reminder or editor.
- Related-case lists and totals include readable peers. A source handler can detach a hidden link. Activity and settlement can show generic operation evidence.
- Retrying a link with an equivalent case selector settles the original write while both peers remain readable. Use operation lookup for available settlement evidence after access changes.
- Case erasure now uses an opaque review token and the explicit case revision.
- A payment chosen for correction or removal stays selected when you reload the Web editor. The action must be reviewed again.
- Review erasure again if owned contents or covered relationships change. Confirmation checks current permission and leaves newly changed private data intact when refused.
- Add, update and remove parties in the Web case workspace. Party edit links require a selected party. Revision conflicts show authorized changes for that party.
- Reinstating a previously closed case keeps it closed. Pending reminders keep their original dates and return to active queues on reopening.

## [0.24.0] - 2026-11-28

- Start a [fresh format-12 installation](docs/operating.md#install-a-fresh-register). Settle pending attempts or keep their IDs, database, witness, keys, client state and matching build.
- Provision an independent PostgreSQL recovery witness before initializing the register. Use separate owner and runtime credentials. Earlier development format-12 stores are incompatible.
- Configure the approved OIDC client profiles and synchronized clocks. Deploy matching server, Web and CLI artifacts and regenerate API clients.
- Remove custom and changeable case references from integrations. ClaimCore issues permanent references. Record external identifiers in erasable business fields.
- Use the new Cases CSV layout with one row per case and currency. Count distinct case IDs to reconcile case and contribution counts with reports.
- Bind session termination, settlement and retirement to the intended installation. Keep the installation ID when preparing or recovering CLI requests.
- Fence the recovery witness and isolate old hosts and SMTP before restore. Preserve WAL and timeline history or record an explicit disclosure gap before admission seals the decision.
- Keep older wrapping keys for retained same-format backups. Restart cursor traversals after encryption generation rotation.
- Correct payments by sending changed facts, including amount or currency alone. Omit facts to keep them, including a removed payee. Send null to clear a reference or payee.
- Record, correct or remove transfers on active closed cases. Financial exceptions appear in Needs attention and suppress close recommendations.
- Read exact payment progress and see No payment due, Payable covered and Overpaid separately. Latest transfer date includes current returns.
- Reconcile currency balance changes once on each Activity case effect. Receipts retain those changes and the ordered transfer entry differences.
- Recover a settled operation with its original ID when the private receipt is unavailable. CLI recovery listings report unreadable records and keep healthy attempts accessible.
- Preserve the last admitted ledger prefix and operation-expiry cutoff across restores, including restores with a disclosure gap.
- Supersede a permanently lost pending restore target at the witness without reopening traffic. Restored registers suppress reminder digests through the reopening and dispatch cutoff.
- Request access explicitly. Earlier sign-in identities stay reserved to their initial account and cannot open requests.
- Sign in again after admission, re-enablement, identity replacement or restore. A different signed-in Owner must perform a routine Owner identity change.
- End browser sessions across an account’s reserved identities. Resume an unconfirmed Web termination to retrieve its saved count and keep newer sessions open.
- Startup and publish verify the compiled server and Web handshake, public asset bytes, HTML references, dependency closure and viewer resources.
- Scoped continuations reuse unchanged authorized evidence and bounded reports. Operation lookup releases read capacity before queued confirmation.
- Audit protected reads and exports with refused selectors redacted. Read case detail and timeline separately. The audit trail pages against a fixed upper bound.
- Use audited server CSV from Web or CLI. For CLI streaming with --all, check the exit status before using the resulting file.
- Erasing either case closes related-case links and clears protected notes and targets. Source handlers can detach an active link whose target is inaccessible.
- Private Web views start masked when hidden or offline. Activation and foreground expiry require a fresh authorized result.

## [0.23.0] - 2026-11-26

- Start a [fresh installation](docs/operating.md#install-a-fresh-register) for format 11. Keep previous databases and backups with their matching builds.
- Supply the PostgreSQL trust root at `ca.pem` for Compose. Startup validates TLS before initialization and refuses an initialized cluster with no application database.
- Prepare browser catalogs before building Web. Deploy the matching immutable catalogs with the server's verified public asset inventory.
- The browser uses a fresh recovery journal. Keep earlier journal records with the builds that wrote them.
- For custom opening references, replace the positional reference in `claimcore case open` with `--case-reference REF`. With no reference supplied, ClaimCore assigns one.
- Regenerate API clients for opening reference inputs, offers and previews, `REFERENCE_UNAVAILABLE`, `TRAVERSAL_CHANGED`, typed logout and identity dependency failures.
- Regenerate HUMAN document clients for the larger continuation limit used by scoped case and report queries.
- Update owner automation for structured attachment verification findings, `PROJECTIONS_CURRENT` and the publication generation in `status`.
- Use a trusted checkpoint at sequence one or later for rebuild, restore admission and attachment repair. The first owner operation binds the case-reference policy.
- Remove `Multiplexing` and `Write Coalescing Buffer Threshold Bytes` from database connection strings for Npgsql 11.0.0.
- If you set `Application Name`, update Npgsql connection pool metric filters that select the previous pool label.
- System-assigned references use 80 random bits and two check digits. Exact lookup validates the complete reference. System-assigned references stay fixed, and case links use Case IDs.
- Choose `CUSTOM_ALLOWED` at initialization to permit custom references and corrections. Custom references stay reserved after correction or erasure.
- Use up to 32 ASCII letters, digits and single separating hyphens for custom references, starting with a letter. ClaimCore reserves the `CC-` prefix.
- Malformed case-reference links explain the issue and offer Find a case when search is available. The opening form and review identify automatic or custom reference assignment.
- Cases, Reminders, reports and Access Requests reject stale continuations. Restart from page one. Bounded CSV exports recheck current disclosure and record audit before sending.
- Healthy rebuilds return `PROJECTIONS_CURRENT` with no projection writes. Repairs stage rows off-lock and publish them together. Check `status` after an uncertain outcome.
- During maintenance, use `repair-attachment` with a trusted checkpoint and exact retained bytes. Repair preserves the accepting position and refuses erased content.
- Local readiness and valid sessions continue through discovery outages. Check `/health/identity` for sign-in and bearer dependency status.
- Browser recovery takes over a suspended tab's in-flight check. Coordination failures pause automatic checks and leave selected manual checks available. Automatic checks resume after storage recovers.
- Daily digest monitoring reports durable in-flight, expired and terminal counts, including uncertain relay acceptance. ClaimCore never automatically resends.
- PostgreSQL enforces read-only snapshots for shared read and verification paths.
- Browser preferences preserve incompatible data until you explicitly reset them. Browser JSON enforces the published nesting limit for empty and populated containers.
- Case work, payment selection and People dialogs open in the center. Scroll the dialog to reach its actions on short screens. Web and Keycloak share the framed ClaimCore mark.
- CI checks shipping project references and test discovery, and qualifies dependency, Compose and catalog changes. Release checks bind the tag and notes to the built product version.
- Incremental F# builds refresh stale reference assemblies after a product version change. Release inputs check project versions in NuGet locks.
- Build Web with Vite 8.4.0, Node type definitions 26.6.11 and oxlint-tsgolint 7.0.2009.

## [0.22.0] - 2026-11-26

- Use a [fresh installation](docs/operating.md#install-a-fresh-register) for format 9. Previous formats require their matching builds, including for restoring backups.
- Supply the production HTTPS intermediates in the operator PFX. ClaimCore serves them with the configured leaf certificate.
- Preview appears for attachments whose verified bytes meet the media profile. Original downloads remain available.
- Cases distinguish an empty accessible scope from a view with no matches. Regenerate Cases DATA clients for `authorizedScopeEmpty`.
- Oversize files report the actual size and byte limit before upload. Regenerate CLI usage clients for the typed size refusal.
- Case drawers retain edited and unconfirmed work, keep field rules in view, and explain when to enter both amount and currency.
- Attachment intake distinguishes drop and paste from the file chooser. Same-name files show their IDs, and Details lets you copy the full ID.
- Regenerate HUMAN clients for joins, case IDENTITY, region counts, recorded entries, payment empty labels, state detail, due dates, reminder timing and view columns, recommendations and short labels.
- Regenerate clients for subjectInput, review modes, collection labels, code tones, view prominence, creation summaries and `case.parties`.
- Regenerate HUMAN clients for lookup row choices, which now carry a value and a core label message.
- Regenerate clients for task selections, which now declare the prompt and case list source together.
- Update scripts to use `claimcore batch` for structured requests. `claimcore session` now selects browser-session commands.
- Fresh visits go to the identity provider. In a Keycloak realm with the installed ClaimCore theme, select `claimcore` as the login theme for both clients.
- Client-cancelled requests without a reply record `ABANDONED` with null status. Classified replies keep their outcome after a disconnect. New acceptances use metric result `accepted`.
- Cases, Reminders and People use wide lists at 1366px with classic scrollbars and keep the list width when a drawer opens.
- Choose a payee by party name and role. A saved value missing from the loaded choices remains selected until it is changed.
- Compact rows keep values together when they fit. Table chip labels stay whole, and the phone app bar leaves the full case reference in the breadcrumb.
- Date focus highlights the active part, money fields separate amount and currency, and drawer hints and facts align consistently.
- A payment correction or removal link prompts you to choose an eligible payment entry and opens its editor in the same drawer flow.
- Lists wrap maximum-length values and keep row controls in view. Case actions open over the case page, with one subject summary in the drawer.
- HUMAN lists omit observation regions and Cases relegates payable amount to details. DATA and CSV retain payable amount. The CLI prints the list basis in a footer.
- Actions inapplicable to the current subject no longer arrive as HUMAN affordances.
- If the CLI cannot launch a browser, it prints the sign-in address to stderr and waits for you to open it.
- Case attention shows only the overdue deadline when a case also has an overdue next action. Case-list CSV uses the same attention rule.
- The redesigned workspace adds the Cases breadcrumb, compact row menus, and About ClaimCore.
- List controls share one height. Phone lists keep search visible, put filters in a sheet, and scroll the view tabs horizontally.
- Case sections share a layout and show supplied counts. Read views omit unrecorded values, and technical details open in dialogs.
- Accepted operations show a focused banner with View receipt, including reminder completion from a list.
- Wide lists keep words intact. Stacked rows omit absent secondary values, and grouped reminders show timing in the group header.
- Find opens with an empty query and inline suggestions. The shortcut selects the query when open. Editing or closing cancels stale lookups.
- The app bar and browser tab follow the current page. The workspace, signed-out page and realm sign-in use the same brand mark.
- Refresh the pinned .NET 11 and PostgreSQL 19.0 images and the Node.js build image.

## [0.21.0] - 2026-11-22

- Use a [fresh installation](docs/operating.md#install-a-fresh-register) for format 8. It requires PostgreSQL 19, UTF8, built-in C.UTF-8 and data checksums; older databases have no migration.
- Production Compose requires a separate `postgres/superuser.password`, a dedicated non-superuser database owner and verified TLS for database access.
- Provide a private 32-byte [`data.key`](docs/operating.md#data-at-rest-keys) to Web and administration. Back it up separately from database backups and WAL, including older recovery points.
- Configure an HTTPS OIDC `end_session_endpoint` and register the Web origin plus `/` as the post-logout redirect URI. Keep the logout ID token hint out of provider and proxy logs.
- Attachment bytes and private ledger compartments are encrypted per installation. Rotate the master key with `claimcore-server rotate-master-key`; keep prior keys for older recovery points.
- Add, download and withdraw [case attachments](docs/case-work.md#add-download-and-withdraw-attachments) in Web or CLI. Archive refused file types before attaching them.
- Preview supported static PNG and JPEG images and PDFs in the browser; the original remains downloadable. Withdrawal hides private file details but retained bytes count until case erasure.
- Installation-wide Auditors can page through the [disclosure trail](docs/operating.md#disclosure-trail). Covered reads and exports fail if the required disclosure record cannot be written.
- Confirm the exact sign-in subject before admitting a person in Web or CLI. Access requests show issuer, subject and email verification status.
- Ordinary Web Sign out now ends both the ClaimCore ticket and identity-provider session. Settings distinguish it from ending all ClaimCore browser sessions.
- Regenerate clients for the logout location reply, typed attachment and disclosure facts, new refusals and the `filename*`-only download disposition.
- Regenerate HUMAN clients for typed history targets, field comparisons and task-specific editable inputs. CLI `version --json` includes the consumer contract identity.
- Fresh Web preferences and the evaluation sign-in provider use Blue. Refused callbacks offer a fresh sign-in while retaining the original return path.
- Search within a Cases view or across readable cases. Report date pairs apply together; reports refresh after Settings and retain their selection when returning to Cases.
- Scan Activity and Access history by event, target and changed field; Details shows before-and-after values and technical records.
- Compact navigation includes Access history and Unconfirmed changes. Back restores the prior link or focuses the heading if access removed that link.
- Stale case and party reviews offer an authorized case-ID read and fresh review. Attachment review refuses a retained duplicate before upload.
- CLI details retain full notes and exact read commands for related references. Text and CSV contract mismatch diagnostics can identify both builds.
- The server image uses shell-free chiseled Ubuntu 26.04; non-root Web can read public assets. Local Compose initializes or skips an existing matching installation.
- Web serves verified startup copies of pages, assets and legal files. Responses add HSTS and a stricter Permissions Policy; startup failures appear as complete JSON lines.
- The workspace enforces Trusted Types. Date editing uses DOM operations for live announcements.
- Refresh Keycloak 26.8.2 and Java 21 LTS image digests. Dependabot proposes Docker updates but ignores Temurin major updates; identity tests use the Dockerfile Keycloak pin.
- Releases attest the server image and archives. Publication requires the annotated tag to match the workflow dispatch commit.

## [0.20.0] - 2026-11-19

- Use a [fresh installation](docs/operating.md#install-a-fresh-register) for format 7. Older databases are refused. Maintenance rebuild and restore require the exact active pause handle.
- Format 7 previews with links removed after target erasure can fail verification. Preserve the database and recovery records and [start fresh](docs/operating.md#install-a-fresh-register).
- Regenerate clients for paged case summaries, grouped related-case rows, ordered HUMAN notices, historical exact-reference selectors and typed case-selection refusals.
- Regenerate clients for optional registration, Received dates, party and link parts, typed closure and authority, signed payment totals and reminder completion dates.
- Case receipts carry ordered `payments` differences. Payment-page consumers use supplied `actions` in place of `canRemove`.
- Open a case with a reference. Clear unknown registration facts, record multiple parties, and search their names or contact details.
- Record payments and returns in their own currencies at any point in handling. Correct entries atomically and review overpayments or negative net totals.
- Record a decision basis, choose a closure outcome, and give a reason on reopening. The tracker shows the current closure outcome.
- Change case references while keeping earlier references reserved. Read related cases with case-scoped access. Add or remove links when both cases are readable and the target has not been erased.
- Track deadlines, record completion dates and filter reminders by kind and deadline outcome. Configure optional daily digest prompts.
- Page grouped and overall reports with whole-selection counts. Restart an expired report page from the beginning. Download the complete authorized selection as bounded CSV over HTTP.
- Group case reports by Registered, Received or Closed month, closure outcome, responsible account or days open.
- Use CLI `--format csv` for declared snapshot exports and `--all` to stream pages from paged reports.
- Repair malformed Cases filters in place. Opening a historical exact-reference result retains the earlier spelling and rechecks access.
- Keep the browser draft after a confirmed first refusal. Earlier uncertain attempts remain available for recovery after a refused retry.
- CLI help describes party rows and payment defaults. Invalid recovery options and nonabsolute recovery paths give field-specific remedies.
- Change a person's sign-in identity with roles and responsibilities intact. Use `recover-owner` to restore owner access through the owner connection.
- Regenerate reminder query clients for explicit ANY state selection; omitted ordinary state remains Pending, and explicit inactive-parent false survives links and filters.
- CLI hints preserve option-looking values with assigned options; `--` protects reference operands, and lookup hints show required input placeholders.
- CLI help retains optional reminder --case-id and treats help-like named option values as data.
- Task choice controls retain explicit empty or invalid selections and use declared defaults only when input is missing.
- Open a case’s reminder queue from its workspace link, see the case restriction, and clear it without losing other filters.
- Ordinary case reads and selected child operations acquire bounded live facts and write projection deltas; full verification and rebuild still reconstruct complete history.
- Clear actor profiles only with current accepted erasure evidence; older erasures cannot clear replacement profiles.
- End all of your ClaimCore browser sessions or, as an owner, a person's sessions; identity-provider sessions and bearer tokens remain valid. Unconfirmed deletion is never retried automatically.
- Invalid or duplicate reminder URL filters show a recoverable error without losing the signed-in workspace or dispatching a broader reminder query.
- Summary-only edits omit dormant assignee values, including when assignments are unavailable on a closed case.
- Native and browser operation acquisition share binding plans, revision bounds and scope defaults; conflicting grant selectors refuse instead of broadening to installation.
- Download complete bounded CSV for case lists, timelines, reminders and people history; each page rechecks rights, and late failure produces no successful partial file.
- CLI wording and display locale are independent; --display-locale, CLAIMCORE_DISPLAY_LOCALE and profile displayLocale control dates, numbers, money and counts.
- Long CLI reviews preserve the previewed identity and installation; operational uncertainty has no ledger journal or automatic retry, and copied hints retain all filters and update choices.
- Browser response decoding rejects malformed structures before recovery or date observation; uncertain delivery keeps its recovery identity.
- Contract generation refuses unsupported browser scalar formats and regex syntax; generated guards preserve complete strings and declared Unicode, byte and calendar bounds.
- CLI case selectors accept explicit IDs; ID-based erasure confirms the previewed reference, and grant/revoke IDs select case scope.
- CLI HUMAN output includes supplied receipts, links and controls, with preview/dry-run action hints that preserve observed bindings.
- The people workspace offers account-only registration and admission separately; reminder selection includes assignment and case-target URL round trips.
- Worklist filters, due/assignment classification and assignee eligibility share core plans across lists and counts; clearing private projections requires accepted erasure evidence.
- Deploy the released Linux x64 server image by digest with the [production Compose setup](docs/operating.md#install-from-release-artifacts).
- Releases include a source archive and CLI archives for Linux x64, Linux musl x64 and macOS arm64 with SHA-256 checksums.
- Update terminal character widths and development tooling. Refresh the pinned PostgreSQL 18.7 image.

## [0.19.0] - 2026-11-17

- Use a fresh installation for format 5; format 4 databases have no migration or cross-version reader. Use fresh CLI state for recovery journal format 4.
- Rebuild integrations for shape-based bindings; case.open now authors field:caseReference in inputs; case/person creation has no target selector.
- Regenerate HUMAN clients for one document/read grammar, generic affordances and links, scalar seeds, and recommendation/context regions replacing primary flags.
- Acquire collection rows from declared minimums/defaults; choicesWhen is a condition array with Core restriction messages, alongside contextual choices and lookups.
- Post semantic input:principal.* keys to people.requests.dismiss; the earlier kind, issuer and subject members are rejected.
- Update DATA history consumers for generic part subjects and change descriptions; payment changes can emit both case and payment entries.
- Regenerate DATA clients for nullable receipt disposition and DISPOSITION timeline changes; authorized receipts/history retain each operation's exact stewardship reason.
- People history combines identity, profile, enablement and roles in one person change description with current private-data availability.
- Application includes PostgreSQL storage, reads and administration; the Postgres project and IReadTx/IWriteTx interfaces are removed.
- Reply kinds belong to Application.Contracts; CLI maps exit codes. Production Knip and test ownership checks follow the current boundaries.
- Accepted case receipts use the available width and place Close above the facts, including narrow and RTL layouts.
- Tasks own declarations, checks and decisions; case-family and person aggregates share execution, replay, verification and reconstruction.
- Live family decisions skip unrelated note/reminder text; selected values supply review, and child projections update only changed parts.
- Format 5 retains opaque task/input/effect structure with owner compartments; SQL enforces revision chains, ownership and authorized clearing without business task lists.
- Core supplies business wording and action placement; browser and CLI acquire operations from declarations and controls instead of task branches.
- Business catalogs are current in all nine languages; translated changes remain AI-assisted and require human linguistic review.
- Update OpenAPI, Testcontainers, user-event, oxlint and minimatch dependencies; refresh the Keycloak test image digest.

## [0.18.0] - 2026-11-15

- Fresh installation is required for InstallationFormat 4; stored act identities now use dotted task IDs.
- Submit operations as {operationId, task, binding, inputs}; use declared input tokens, omit to keep updates, and null only for clearable inputs.
- Regenerate HUMAN clients: documents carry subject, actions, links and paging; each row carries its own controls instead of separate handle arrays.
- Assignee reads include caseId and workRevision; payment reads include workRevision to bind controls to their observed case/work versions.
- Existing-person changes require ActorId and reviewed expectedRevision; acquire it from people.grants. Creation requires zero. CLI automation supplies --expected-revision.
- Replace claimcore-database with claimcore-server subcommands; start hosting with claimcore-server serve. Missing-command usage exits 64.
- Use people.* endpoints and MANAGE_ACCESS/READ_ACCESS capabilities. CLI verbs follow dotted IDs, including case notes and case payments.
- Regenerate clients: rejected replies use rejection, failed replies share fault with messageId, and input issues use input tokens and row ordinals.
- Case erasure requires the reviewed expectedFamilySequence from case.get; any accepted case, work, note, reminder or payment change invalidates it.
- Cookie authentication queues up to eight requests for two seconds, retaining two active slots and isolated bearer/interactive budgets; expiry remains overload.
- Inline notes keep text, focus and caret during same-account read refreshes; only their own unchanged acceptance or explicit discard clears the draft.
- Grant forms select one case reference or ID, retain invalid active text for correction, and preserve fixed seeded targets.
- New visible reviews start at their heading; the same review retains reading position through Settings and display changes.
- Collapsed account controls and exact navigation counts stay within the rail; full identity and roles remain in the account disclosure.
- People directories use full width with existing drawers; empty access-request chrome is omitted and no-pending status requires complete successful reads.
- Core supplies People primary actions and editable seeds; tasks preview when every authored input is acquired; editable UPDATE hints remain omitted until selected.
- Stage rows render their supplied query links and primary or blocked actions through the generic renderer.
- People receipt reads offer explicit retry after a read failure without resending the accepted change.
- Offline checks validate supplied People and erasure preconditions; draft syntax alone permits omission for explicit acquisition.
- People reviews derive access consequences from Domain states; accepted logical changes and deliberate reaffirmations advance one account revision.
- Browser Back/Forward preserves managed entries and drafts; dirty or uncertain work requests native exit warnings, subject to browser limits.
- Reminder links open exact reminders and their supplied actions, including completed or cancelled entries; known queue returns restore filters, scroll and focus.
- Runtime transactions refuse a changed installation ID or business zone before reads, sessions, access requests or housekeeping; readiness fails closed.
- Owner commands handle cancellation and await cleanup, preserving confirmed commits and uncertain outcomes; production storage failures emit safe correlated diagnostics.
- Subject contracts share access, maintenance and lifetime admission in execution, preview and replay; case writes load all owned payments.
- Work, reminder and note timeline differences use subject-owned retained application, preserving accepted values and integrity checks.
- The browser trusts server-owned payloads while retaining contract identity, operation echo and byte bounds; generated runtime validators are removed.
- One runtime image serves and administers the installation; the human CLI is distributed separately. Compose retains status-then-initialize restart behavior.
- Wire owns CSV columns and serialization; cells starting with TAB after leading spaces now receive the formula-protection prefix.
- Native acceptance and Chromium run in isolated shards. Offline CLI checks run in-process with published smoke coverage.
- Docs-only pull requests run configuration, lint and unit; main pushes, merge groups and manual dispatch keep full verification.
- Project folders follow subject and interface responsibilities; shared command-line types live in ClaimCore.CommandLine. The store port is an internal seam.
- Contract-schema tooling uses JsonSchema.Net 9.7.0 with explicit .NET 11 support; refresh locked contributor dependencies.
- Evaluation PostgreSQL 18.7 uses the vendor’s current immutable image manifest; rebuild the evaluation stack.

## [0.17.0] - 2026-11-13

- Fresh installation is required for InstallationFormat 2, and CLI recovery format 3 requires fresh CLI state.
- PostgreSQL 18.7 or later in major 18 is required; evaluation and test images use 18.7. Contributors and frontend builds require Node 26.13.1.
- Contributors require SDK 11.0.100; framework-dependent CLI installs require the .NET 11 runtime. Compose images now use .NET 11.
- Original project work now uses AGPL-3.0-only; prior MPL grants remain valid. Keep source and notices with deployments; separate commercial terms are pending. See [scope](PROJECT-NOTICE.md).
- Contributions are accepted under the [contribution terms](PROJECT-NOTICE.md#contribution-terms), which also let Ervins Strauhmanis license them commercially.
- The 21 endpoints negotiate HUMAN documents and DATA projections; text and browser clients explicitly select HUMAN.
- Revision-conflict change pages add a required `basis` (observedAt, businessDate, timeZone); regenerate clients. CLI conflict times use the business zone.
- Tasks expose semantic input IDs, choices, issue targets and submitted collection rows.
- Custom stores receive `CasePageQuery.Selection` (a `CaseSelection`) instead of copies of its six fields, matching `ReminderPageQuery`.
- Custom stores use one operation root, ordered composite effect positions and independently erasable salted compartments; receipts commit the complete operation.
- Retain trusted checkpoints outside backups. Restore admission requires isolated traffic and maintenance, verifies accepted history, raises expiry and invalidates restored sessions.
- verify and rebuild use --checkpoint FILE; head emits the installation, accepted prefix/hash and durable expiry frontier.
- initialize owner flags establish the baseline, first human owner, profile and optional roles atomically.
- RECORD_PAYMENT accepts amounts/currency; REMOVE_PAYMENT targets the accepting operation ID.
- CSV exposes paidAmount, paymentCount, lastPaymentDate and workRevision; payment dates and summaries remain exact across paging and replay.
- Configure at least 15 runtime pool connections with default core permits; housekeeping reserves a connection alongside reads, writes, sessions and readiness.
- Country/currency inputs require [Core-supported codes](contracts/codes.ts); reserved/retired countries and non-national/fund currencies refuse.
- Update frontend tooling and locked dependencies, including Vite 8.3.8, Prettier 3.10.1 and native TRX reporting 2.5.3. Refresh the Keycloak 26.8.2 image pin.
- Compose restarts after `down` keep the existing installation: the initializer skips an initialized database instead of blocking Web.
- A separate Compose restart workflow builds the evaluation stack and checks `down`/`up` on deployment changes and weekly.
- Empty case views show one message without an empty page footer; unavailable cases omit retry advice, and optional open-case text fields are directly editable.
- Verb help shows the dry-run usage only where its requirements differ, labelled `With --dry-run:`.
- CLI version and installation mismatches give CLI advice instead of browser reload advice; services no longer probe the missing GSSAPI library at startup.
- CLI mutation text focuses on the outcome and recorded fields; timestamps use the business zone, page-size errors state bounds and sign-in timeout explains retry.
- Receipts distinguish case status, payment progress and voided/erased lifecycle; case summaries and inactive reminder parents use case state labels.
- INVALID_FRAME replies include a bounded reason for malformed JSON, duplicate keys, unknown endpoints, byte limits or schema failures.
- CLI usage reflects execution and dry-run requirements; schema help and missing-name errors list the available exports.
- Closed stdout pipes end discovery and read output quietly; mutation output loss retains exit 4 and recovery guidance.
- Delivered refusals remain in recovery as refused, awaiting final confirmation; only acceptance or final absence clears them.
- CLI help and web notices link licensing and the build’s source archive; modified deployments must update the offered Corresponding Source.
- Final operation absence commits expiry before replying; restored cookies require new sign-in, while bearer and CLI safety also depends on the trusted prefix and frontier.
- ClaimCore.Wire owns transport contracts, and ClaimCore.Presentation owns shared human presentation.
- Domain values and shared operation policy are independent of JSON, storage and presentation. Custom stores supply bounded financial and transactional payment context.
- Payments have no total-50 business limit. case.payments pages current entries, default 20 and maximum 50 per page; case reads retain only the latest three plus totals.
- Decision changes preserve entries and their currency and cover the paid total; withdrawal/clearing requires no entries. Zero payable is Paid without entries.
- maintenance on/off controls the operator pause; inspect status before ending it. Hosts clean expired sessions and access hints.
- Operator failures use closed categories and phase-aware outcomes without raw provider messages. Confirmed work survives cleanup failure; graceful stop drains admitted operations.
- claimcore help supports --format text|json, and help exit-codes documents command outcomes.
- operation.get reports ACCEPTED, PENDING/finalAt and final account-scoped NOT_ACCEPTED.
- work.views supplies combined workspace counts, and case.timeline supplies activity.
- Operation IDs are UUIDv7; first execution expires after ten minutes with two minutes of future allowance. Exact accepted replay is checked before expiry.
- Optional text distinguishes omission, empty text and explicit null; browser profile changes offer separate Record and Clear controls.
- Money updates select amount and currency together; task entry keeps Core meaning and erasure limits visible before review.
- Add optional searchable policy numbers and insurer claim references. Registration amendments use flat amount/currency pairs.
- Add and remove case notes without revisions; current reads page up to 20, workspace shows the latest three, and only FULL history discloses retained text.
- Reassign responsibility from filtered Cases rows with reviewed work versions; people link to active open cases within the viewer's access, including known zero.
- Browser and native text render Core Screens and recommendations; correction groups, assignee captions and authority receipts retain supplied presentation and bounded controls.
- Timeline, payment and conflict continuations discard older disclosure on tightening. Authority actions bind repeated row keys within their issuing page.
- Draft, delivery and disclosure lifetimes are separate: Settings preserve authored input, replaced sessions mask private drafts, and uncertain retries retain exact bytes.
- Accepted case feedback survives same-session read refresh and refetches its receipt; known access loss, actor, installation or session changes invalidate prior feedback.
- Accepted receipts form a named region; embedded Core sections remain groups, keeping current-case and receipt landmarks distinct.
- CLI reviews and history keep technical identities behind --details; full timeline/conflict differences are opt-in. Irreversible confirmation follows the Core consequence.
- Interactive CLI writes read omitted versions and freeze reviewed input; automation requires versions. Offline dry runs validate without inventing versions.
- Shared terminology and supported choices come from Core declarations; interface chrome keeps its own wording. Required authored en, lv and ar catalogs use source hashes.
- Runtime catalogs use English fallback and strong ETags at GET /catalogs/{language}.json. Only contracts are generated catalog outputs; human language and assistive review remain pending.
- The workspace groups facts, paged payment cards, notes and activity beside work and next actions; task drawers use one confirmation and collapsed Record details.
- Verification and rebuild share Domain replay with stored business dates and pre-operation authority; erased compartments retain structural commitments without private contents.
- Reads retain per-principal admission, bounded FIFO waits, cancellation and explicit busy recovery; clients enforce structural admission and operation-ID echoes.
- Unconfirmed changes show pending and final result cards, with links only from disclosed receipts; saved identities never reconstruct or resend requests.
- Contributor checks exercise independent semantic, byte, storage and published-consumer witnesses.
- PR CI uses Linux x64 and Chromium; main, merge groups and manual dispatch also run Linux musl, macOS ARM64, Firefox, WebKit and dependency advisories.
- Verification writes per-stage TRX and uploads CI evidence on failure. Optional timing probes have no performance or source-size gate.
- Failed browser CI retains synthetic traces, screenshots and bounded service logs for three days; authentication-state files and private fixture configuration stay excluded.
- Accepted receipt reads offer an explicit retry after admission pressure or transient network failure, without resubmitting the recorded change.
- CLI note add/remove persist recovery identities; journal validation and request assembly share Core operation subjects and action vocabularies.
- Country and currency pickers use the same authored lists on every browser and rank exact codes, code prefixes, name prefixes, then substrings.
- German, Spanish, Japanese, Korean and both Chinese catalogs are completed; release qualification refuses missing or stale entries in every offered language.
- shell now reports localized usage errors with exit 64 for redirected stdin or automation mode; use session for piped requests.

## [0.16.0] - 2026-11-06

- Recreate databases for authority format 3 and ledger entry format 5; old installations are rejected without migration.
- Supply an authored owner display name during provisioning and a profile when registering people; identity-provider claims do not supply profile names.
- Custom stores must load complete operations and generate fresh payload salts per effect; receipt and checkpoint proofs use the final effect.
- Regenerate work/reminder, assignee, receipt, activity, full case-history and authority-history readers for named ActorRefs; refs omit contacts and reflect current profile erasure.
- Authority list, grant/history and assignee pages require snapshot basis alongside items and cursors; regenerate strict readers.
- Update work review/receipt readers for responsible ActorRefs; authority receipt targets now use Disclosed/Withheld projection under current authority-read rights.
- Regenerate clients for core case headlines, attention and recommended acts; clients must use the offered recommendation instead of ranking tasks.
- Case and reminder state refusals use NOT_OFFERED and REMINDER_NOT_OFFERED; DECISION_REQUIRED is retired. Invalid corrections keep targeted input diagnostics.
- Regenerate consumers for NOT_AUTHORIZED.required and ASK_FOR_ACCESS, CHOOSE_ANOTHER_REFERENCE and REVIEW_LATEST guidance; unreadable targets remain RESOURCE_UNAVAILABLE.
- Regenerate case-list and CSV consumers: state.fields now comes from listed declarations; core work state replaces duplicate nested work and progress columns.
- Regenerate revision-conflict consumers for typed change pages of up to 50 entries; continue via case.timeline under current history permissions.
- Regenerate timeline and conflict readers for disclosure-scoped event overviews and bounded highlight references; full differences remain available without duplicating large payloads.
- Schema validators must enforce x-claimcore-maxUtf8Bytes as part of the wire profile; standard maxLength alone does not preserve permanent UTF-8 limits.
- Regenerate preview consumers for required review.presentation and retained money displayScale; CASE subjects replace raw string changes with typed core presentation.
- Regenerate catalogs for hintId/ruleId, GUI diagnostics, consequenceId/doneId and role meaningId; field meaning and checkbox confirmation identities are removed.
- Receipt basis and runtime observedAt describe the current server snapshot; recordedAt remains the accepted event time, including on replay and later checks.
- Replace CLI case history and case activity with case timeline; typed changes, actor names and canonical CSV support bounded or complete live traversal.
- Actor-directory search matches current names or contacts plus typed role filters; discard old actor cursors. Profile erasure clears both private search indexes.
- Discard case-list cursors: format 6 binds the selected core view. Standard views intersect with explicit filters and preserve read permissions.
- Protected Application calls check requester availability before input refusals; malformed calls can need storage. Offline CLI syntax checks remain local.
- Application case validation combines syntax and business-date issues against an authoritative service snapshot; Domain parsing stays storage-free.
- Reminder changes require positive expected revisions; zero returns input diagnostics instead of an encoding error. Initial work updates and case opening still accept zero.
- Irreversible human CLI commands require an exact typed target or matching --confirm; dry-run and structured protocol calls retain their wire contracts.
- Regenerate work readers and custom stores for summaryChangedAt/summaryRecordedBy; responsibility-only edits preserve the summary's actual author and time.
- Browser settings use claimcore.presentation.v3 and ignore v2; choose preferences again in Settings or the sign-in footer dialog.
- Incomplete dates survive Settings and language changes as private draft segments; canonical dates and prepared request bytes stay separate.
- Set or erase actor profiles separately from identity and grants; historical names use current profiles, while erasure preserves acceptance but can prevent exact replay.
- Case and reminder view counts share a snapshot; case timelines combine fact, work and reminder changes under current history permissions.
- ADMIT records an authored profile and up to 48 role assignments atomically; access requests distinguish human and service identities and clear on admission.
- Sign-in distinguishes unregistered, roleless and disabled accounts; owners can review unverified request hints and bind admission to the exact account.
- People show bounded role summaries and explicit assignment state; optional responsibility counts and links use the viewer's case-read access and preserve known zero.
- Unavailable case actions carry current core reasons; case trackers use recorded dates and keep absent financial stages unrecorded after closure.
- Web task drawers use one routine confirmation button; reminder completion stays beside its row, and erasure still requires the exact reference.
- Activity details stay expanded across Settings visits; case action groups follow the page heading outline.
- Use Manual filters in Reminders to include inactive work; standard views keep their own selection rules.
- Case, work, reminder and timeline text use typed core descriptors; case tables adapt to width without truncating money, and retained actor names are safely escaped.
- Work overview attention includes due-today and ready-to-close cases, matching core case views.
- Case lists identify exact visible reference matches using installation case-folding and expose the next reminder identity; unavailable cases remain undisclosed.
- CLI adds family/verb help and --version, rejects irrelevant clear flags, names escaped usage tokens and reports declined reviews.
- CLI language follows explicit flag, environment, profile and POSIX locale precedence; configure --show reports the effective choice and source.
- CLI --dry-run rejects malformed writes locally with exit 2 and ordered input issues; structured refusals retain the existing frame shape with NOT_SENT delivery.
- CLI money keeps meaningful precision and adds ISO minor units for known currencies; canonical JSON and CSV amounts stay unchanged.
- CLI human values use explicit regional cultures, including Latin-digit ar-AE, so money, dates and observation footers agree across supported platforms.
- Green and blue accents support light, dark and device modes, stronger control boundaries, OS contrast preferences and forced colours.
- First visits negotiate supported browser languages and regional formats; add en-US, ar-AE, de-DE and fr-FR display locales.
- Contributors can diagnose selected browser specs without replaying full suites; diagnostic batches collect failures but never qualify acceptance. Reuse applicable CI evidence.
- Published-client fixtures drain Web logs for their full lifetime and retain bounded tails; capture metadata identifies truncation and incomplete cleanup.
- Secondary-principal browser specs obtain real OIDC sessions at file setup, preserving authentication expiry and login admission during long suites.
- Rate-limited host responses include Retry-After: 1 without increasing authentication or admission capacity.
- CLI and web add draft Korean, Japanese, Spanish, German and Simplified/Traditional Chinese translations; Chinese selection preserves script and regional defaults.
- Choose regional date/number formats independently in the web; CLI dates use Gregorian conventions for the selected language and retain exact money values.
- Long pickers keep focused options in view instead of scrolling the page and closing before a choice can be made.
- Contributor browser and published CLI checks cover each language and interface risk without multiplying independent language, command, theme and viewport choices.
- Native units build their Debug closure; CI runs complete non-browser published acceptance once and qualifies each browser engine separately.
- Recovery guidance distinguishes unresolved status, exact in-memory retry and account-scoped permanent settlement; an existing acceptance returns its receipt.
- Correct payment acknowledgement choices, ordering directions, active/open counts and localized operator faults, milestone labels and name interpolation across catalogs.
- Case lists retain summary integrity failures and reuse validated visible exact matches; outside-page lookup and disclosure checks remain.
- Reuse immutable CLI cultures and bounded browser locale resources while preserving Gregorian dates, exact amounts and captured input formats.
- Pointer presses begun on disabled buttons, including those disabled by a fieldset, cannot trigger a delayed submission after reenabling.
- Source tooling uses npm 12.2.2, jsdom 31 and updated lint/build packages; restore locked dependencies and install the pinned Playwright browsers.
- Evaluation deployments use Keycloak 26.8.2 security fixes and refreshed pinned base images; pull/rebuild the declared Compose inputs.

## [0.15.0] - 2026-11-03

- Use a fresh database with pg_trgm 1.6: case request/snapshot/ledger format 4 and work/reminder format 1 replace the baseline. Authority/Control stay at 2; old installs refuse; no migration.
- Build with Node 26.13.0 and npm 12.2.1; source toolchains, dependencies and pinned CI/container inputs are refreshed.
- Next follow-up is derived from Pending reminders; remove followUpDate writes. Work and each reminder have independent revisions, so scheduling does not invalidate financial edits.
- Regenerate clients for WORK/REMINDER operations, entity-specific revisions, bounded pages and correlated effects. Complete-and-plan-next commits exactly two effects under one operation ID.
- Reminder get/list replies add server-derived timing; regenerate strict clients. Both clients label active Pending due buckets and inactive work without reclassifying historical receipts.
- New strict identity-only recovery journals refuse old formats without deletion or conversion. In-memory reviewed requests retain exact retry bytes; restart recovery never reconstructs business text.
- Regenerate consumers for tagged reference/ID targets, stable CaseIds, resolved grant scopes, history differences, core progress and correlated operation replies.
- Bind execute/resolve to authenticated InstallationId with ClaimCore-Installation. Stale prepared requests cannot adopt a replacement installation.
- Discard old cursors: case lists use format 5; assignee, reminder and activity pages use 1; other pages use 2. All bind installation/scope; traversal and --all exports remain live.
- Web case links use /cases/id/CASE-ID; exact reference links use /cases/reference/REFERENCE. Replace bookmarks using the former unqualified reference path.
- Remove ASSIGNED_TO_ME filters and rename context hasAssignedCases to hasScopedCases. MINE now requires explicit responsibility; scoped read grants provide visibility only.
- Regenerate clients for typed partial registration/decision UPDATE payloads, complete money pairs, explicit payment REAFFIRM, and independent case-work fields.
- Replace CLI operation resolve with operation status for passive checks or explicit operation settle for permanent nonacceptance; interactive settlement requires confirmation.
- Regenerate authority previews and catalog consumers for scoped capability-source explanations and separate role/capability scope and principal-kind admission.
- Update source callers for Application.Contracts, typed business groups and complete Payment values. Historical verification checks retained request effects independently of current admission policy.
- Web admission separates principal/read/write/passive-recovery budgets; the write queue maximum is eight. Enable pooling with at least 16 connections at defaults; limits apply per process.
- Browser reads retain admission through bounded response draining after a view becomes obsolete, reducing busy responses during rapid navigation without resending writes.
- Rebuild requires explicit maintenance and a trusted checkpoint. Use owner status and generation-bound enter/resume; register/control writes pause while reads and authentication continue.
- Case-list text and CSV add responsibility, follow-up, due state and its business-date/zone basis. Update consumers of the qualified CSV header; erased work cells remain empty.
- Publish the full web build with its verified asset inventory; restart for new bytes. Only verified public assets use immutable caching; APIs and HTML remain no-store.
- Load views and complete language pairs on demand. Failures preserve working text, direction and authored values; explicit reload guards drafts and retains recovery identity.
- Preserve operation drafts across equivalent session refreshes and isolate receipt feedback and delayed completions by requester and session generation.
- Owner prune-sessions deletes a bounded expired batch with row locking and deadline rechecks; live sessions, business history, recovery fences and keys are retained.
- CASE_HANDLER humans manage responsibility, Handling summary and reminders. Targets need current case-read/work rights; assignment grants no access and service financial rights stay intact.
- Work pages, queues and overview report scoped counts and business-date/zone observations. Closing/voiding retains inactive reminders; erasure clears related current and historical payloads.
- Partial reviews show selected facts and exact amounts/dates; chronology issues identify the asserted field and its retained counterpart. Amount entry keeps its original display-locale meaning.
- Catalogs add act family, affected sections, effect and wire-required input metadata; clients rank tasks explicitly and never select erasure as a default.
- Actor-scoped operation.status is an installation-bound read for valid roleless actors too; unresolved reads create no fence and foreign actors’ operation UUIDs remain undisclosed.
- Fence guards validate retained control-node identity/hash and projection timestamps; missing, fabricated or contradictory evidence fails integrity instead of creating a false final answer.
- The web Recovery area separates status checks, confirmed permanent settlement and general receipt lookup; cleanup failure retains identity and shows the known result.
- New case-scoped OWNER grants refuse as meaningless; owners can still revoke recognized obsolete grants. Disabled and overlapping meaningful grants remain allowed.
- CLI human text renders narrative paragraphs with escaped data segments and inert terminal controls. JSON/NDJSON remain exact and CSV keeps its export rules.
- Clients persist identity-only attempt journals before mutation dispatch. Storage failure blocks sending; restart recovery checks final outcomes without resubmitting business data.
- Recovery checks preserve ownership across same-identity refreshes and actor/epoch changes; stale completions cannot release newer checks or clear another scope’s records.
- Use CLI recovery list/check/settle with text or JSON output; retain exact retry frames and their installation binding until uncertainty is settled.
- Final nonacceptance is an ordered actor/operation control. Verification and trusted-checkpoint rebuild restore fences, live projections and erased identity without reconstructing erased content.
- Owners can rebuild projections with a trusted checkpoint and explicitly invalidate restored sessions. Keep actor traffic isolated during restore; older backups can resurrect data and cookies.
- Typed registration constructors and retained-state decoding reject incident dates after notification; input groups and snapshots must obey chronology.
- Core supplies progress and review/history differences; clients retain typed requests through preparation, review and pagination and reject mismatched reply identities.
- Storage diagnostics retain bounded safe failure context. Provider cleanup and throwing diagnostic observers preserve confirmed results and conservative commit uncertainty.
- Contributor checks allow identical shapes and wording and remove mechanical size targets; actual ownership, dependency, byte, security and complete-test controls remain enforced.
- CI retains bounded native, frontend and browser failure reports for 14 days; private fixture credentials and keys are excluded.
- Patch transitive tooling matcher/traversal dependencies; import-boundary lint loads the configured upstream runtime rules without disabling the audit or boundary checks.
- Use the pinned Keycloak 26.8.1-2 vendor image rebuild for local deployment and identity qualification.
- Work in a redesigned Cases, Recovery and Access workspace with grouped queue facts, task-specific editing, before/after review, case-work cards and accessible preferences.
- Incident description and Handling summary are optional LF plain text, each up to 600 Unicode scalars. Omission preserves, explicit clear removes; action text is single-line, up to 200 scalars.
- Complete, cancel and explicitly reopen reminders without rewriting prior history. Completing the last Pending action is valid and exposes missing-plan attention.
- Accessible work attention ignores case page/search filters, distinguishes case/reminder units and counts overlapping attention once. Mine inherits current case responsibility within read access.
- GIN indexes support literal search across case facts and Handling summaries; account for their database storage and write-ahead-log overhead.
- Growth reports retain raw latency samples and live progress; failed native runs and bounded private publication diagnostics survive cleanup.
- Source releases reuse successful main-branch CI for the exact annotated commit; publishing a tag does not repeat the gates.

## [0.14.0] - 2026-10-30

- Use a fresh database: notification/amount projections and authority-history indexes change the SQL checksum. Earlier installations are refused; no migration or reader is supplied.
- Regenerate catalog, client and OpenAPI consumers; bindings name vocabularies/advice groups and add CHOICES for repeatable worklist facets.
- Context adds actorId/hasAssignedCases, case views add assignedToYou, and catalog roles declare principal-kind admission; regenerate consumers for these required fields.
- Discard earlier case-list cursors; format 3 binds canonical filters, assignment and notification order. Other existing cursor formats remain unchanged.
- CSV exports prefix formula-leading cells with an apostrophe before quoting; use JSON for exact authored values.
- CLI public settings load from a private Unix profile with per-value environment overrides; unknown members are refused. Use configure --show to inspect sources.
- Stored browser preferences reset; version 2 adds independent SYSTEM, LIGHT and DARK themes.
- Update source callers for typed IDs/positions, complete field groups, grouped refusals, act descriptions and endpoint reply classification; Schema interpreters handle Vocabulary annotations.
- Handle new CASE_STATUS_PROJECTION, CASE_PROGRESS_PROJECTION, CASE_CHANGED_AT_PROJECTION and CASE_SEARCH_PROJECTION verification findings.
- Audit authority changes with installation OWNER or AUDITOR rights using authority.history or the CLI, including typed facts and target-filtered newest-first pages.
- Select assigned cases and oldest notifications; case.summary counts the current visible filter and returns exact per-currency totals beyond single-amount precision.
- Erasure clears notification dates and all amount/currency projections; verification identifies divergence in each new column.
- Local evaluation setup creates an isolated Firefox CA profile when certutil is available and writes ready public CLI settings; installed Firefox is the documented default.
- Run reviewed commands in claimcore shell with one sign-in; access/refresh tokens and arrow-key history stay in memory, with 15-minute idle discard and no history file.
- Vocabulary token plans reduce repeated work in case writes and ledger verification while retaining permanent bytes and integrity checks.
- growth-compare compares three alternating same-host pairs and fails relative throughput, latency or verification regressions using workload fingerprints.
- Run optional full growth comparisons on a fresh CI runner; paired workload reports are retained as a downloadable artifact.
- Use focused checks during development; change probes and growth runs require a concrete question or explicit acceptance scope, while implementation PRs retain full product verification.
- Musl CI installs pinned Python required by native comparison controls.
- Positive test inputs use inventory builders; local golden updates refuse CI and permanent vectors, and one transition oracle supplies semantic expectations.
- Case history now pages newest revisions first; follow nextCursor for older changes. Cursor bytes and shape remain unchanged.
- Filter case lists by lifecycle, status, progress and normalized reference/claimant/insurer substrings; order by reference or latest accepted change.
- Case-list rows include claimant, insurer, canonical claimed/payable amounts, notification date, progress and last-change time; erased rows expose only retained metadata.
- Case lists hide cases with corrupt case-scoped human-only grants to the querying service principal, even with installation-wide read access, matching case.get.
- Export case lists as RFC 4180 CSV; --all follows per-page snapshots and stops with the reached cursor on refusal.
- Terminal text verbs can fetch an omitted revision, preview and ask before execution; automation still supplies a revision and omitted correction groups default to KEEP interactively.
- Browser routes preserve worklist queries, deep links and sign-in return; reserved references use reversible prefixed escaping.
- Browser inputs use locale dates/amounts and currency/country suggestions; linked error summaries focus first, and the server remains authoritative.
- The responsive work surface adds saved worklists, grouped facts, progress/history and contextual case/authority actions with distinct primary actions in both themes and en/lv/ar.
- Compact case rows open as links; facts share group help, exact amounts retain all digits, and localized history shortens actor/operation IDs with exact details.
- Authority grants require an explicit role and disable inadmissible principal kinds; desktop actor tables and compact mobile cards show known grant counts and open detail.
- Unknown routes stay offline on a localized not-found page.
- Accepted browser case changes return to the current case with an act/revision notice; uncertain delivery retains exact retry and final-resolution controls.
- Authority actor actions bind the selected principal; retained requests need explicit discard consent before a fresh request can target another actor.
- Stored act, role and principal kinds use permanent decoders; unknown tokens fail reads and diverge verification even when SQL accepts their shape.
- Erasure also clears searchable text and status/progress projections while retaining reference, revision, last-change time and ledger metadata.
- One ClaimCore meter exposes bounded request, ledger and session observations; verification replies include elapsedMilliseconds and administrative heads support genesis.
- Field/act declarations drive shared processing; private constructors enforce complete typed groups while permanent ledger encodings stay unchanged.
- Browser forms use catalog vocabulary, correction advice and selected-entry constants; core labels remain owned by their declared vocabularies.
- Tests share a hand-authored independent inventory and one input-builder owner per language; seed-corpus failures name their shared cause without skipping properties.
- Protocol source paths follow Wire, Api, Catalog, Messages, Presentation and CommandLine responsibilities.
- Total exhaustive tables may justify complexity suppressions; rule bodies and product/test code retain the existing lint limits and controls.
- Built-in lint severities inherit enabled categories; explicit exceptions, configured rules and JavaScript-plugin rules remain in place.

## [0.13.0] - 2026-10-28

- Initialize a fresh installation; the SQL baseline checksum changes. Earlier installations are refused untouched; preserve them with matching software. No migration or reader is supplied.
- Deploy matching service, CLI and browser builds; wire tokens, input diagnostics and locale keys change. Regenerate integrations from the checked contracts.
- Input refusals carry a nonempty INVALID_INPUT.issues array; each issue has field, code and declared parameters. Replace single-target scalar diagnostics in integrations.
- Technical-target locale keys use field.*; history detail uses input.detail.*. Replace token.* keys with vocabulary-qualified labels and typed terms; renderer catalogs cannot copy core wording.
- Database HELP/VERSION replies use kind tags; help exitCodes lists code/number entries. Update consumers of earlier machine replies.
- Database USAGE_ERROR carries a typed issue and applicable syntax; update machine consumers. Both tools share help/version models and declare supported exits locally.
- Build with .NET SDK 10.0.403 and deploy .NET/ASP.NET Core 10.0.14; production JWT/configuration transitives and deployment images track the security patch train.
- Independent input errors accumulate within parsing and admission phases. CLI prints each issue; browser forms show all field errors, focus the first and report the count.
- Principal kinds and roles stay typed after decoding. Unknown tokens are protocol faults; malformed stored kinds or roles produce integrity faults instead of input refusals.
- Actor replies use admitted principal identities with canonical HTTPS issuers. Authored identity fields remain separate from trusted output models.
- Case advice lists act kinds with conditional correction choices; offers omit expectedRevision. Use the snapshot revision, or zero when opening.
- Catalog inputs, paths and branch conditions derive from request codecs. Generation refuses missing/orphan annotations and undeclared branch tokens; CLI owns command syntax.
- Source integrations use Domain outcomes, typed amendments/act slots, shared grants/actors and EntryHash positions; Protocol owns endpoint, catalog and command-line models.
- Registration amendments expose KEEP/REPLACE; CLEAR remains a wire decode error. PaymentProgress prevents payment without a decision. Retained encodings and format numbers stay unchanged.
- Other refusals and faults retain flat code-tagged parameters; actualRevision is specific to revision conflicts. One checked diagnostic registry supplies direct message-key lookup.
- Authority admission belongs to Domain. Service and named ports replace Application routes and handlers; CLI authority input uses --principal-kind.
- Client reply correlation checks are removed; clients trust schema-admitted HTTPS replies. Retain exact frames for resubmission or final resolution after uncertain delivery.
- Execute OUTCOME_UNKNOWN remains distinct from known failure with exit 4 and its recovery guidance. Existing success tags and numeric exits remain stable.
- Remove unproduced REPLAY_EXACT/REAUTHENTICATE actions and SESSION_FORBIDDEN host code; credential failures retain SESSION_REJECTED with HTTP 401.
- Remove REVISION_EXHAUSTED and LEDGER_SEQUENCE_EXHAUSTED; endpoint locale keys replace label.read.<endpoint>.*. Country metadata publishes unknownCode.
- RecordFormat owns literal durable names and record-byte limits independently of wire policy; permanent scalar grammars only relax within a format.
- Compiled controls cover core ownership, unused/duplicate declarations, typed vocabularies/messages and codec/catalog agreement. Each added gate has a prohibited control.
- F# and TypeScript product/test files have 500-line limits. Functions allow five parameters and F# tuples four items; complexity remains capped at 12 without new suppressions.
- Remove unused .NET and browser coverage tooling. Locked dependency audits, meaningful properties, handwritten vectors and complete stage discovery remain required.
- Browser production builds compile app sources and omit OpenAPI from the bundle. Browser unit paths mirror source; lint policy is split by responsibility.

## [0.12.0] - 2026-10-26

- Initialize a separate installation; the new database baseline refuses earlier installations untouched. Preserve them with matching software; no conversion is supplied.
- Deploy matching service, CLI and browser: shared operation preview/execution and renamed acts replace the preceding wire contract. Regenerate integrations from the checked OpenAPI.
- Tagged unions use `kind`; receipts and reviews use `subject`. Cases expose ACTIVE, VOIDED or ERASED state with grouped registration, decision and payment fields.
- Durable records have independent codecs and format 1. Database administration replies use `kind`, `entryHash` and `REJECTED`.
- Executables are `claimcore`, `claimcore-server` and `claimcore-database`. CLI verbs provide localized usage errors, preview and bounded offline preparation.
- Operation identity compares amount values and ASCII-folded case references while retaining authored requests; free text remains exact.
- `operation.resolve` returns the author’s receipt or permanently fences an unaccepted ID. Exit 4 retains the exact retry frame; ordinary failure leaves prior uncertainty unresolved.
- A codec-derived operation catalog supplies CLI syntax, browser bindings and the generated [CLI reference][cli-reference-0.12]; generated contracts replace the preceding artifact inventory.
- Core, browser and CLI own separate locale catalogs using one Template grammar. Typed arguments, bidi isolation and literal-only pseudolocalization support presentation.
- Typed endpoint handlers, field-owned scalar rules and one eligibility table align server, client and persistence behavior while preserving refusal precedence.
- Four test environments share support code; independent byte fixtures, compiled architecture checks and maintained browser boundary rules cover the shared contracts.
- Refresh pinned dependencies and deployment images, including Keycloak 26.8.1-1.

## [0.11.0] - 2026-10-21

[Published release notes](https://github.com/resoltico/claimcore/releases/tag/v0.11.0).

- .NET runtime security updates, managed private-input admission, and persistent protected Web sessions with explicit key-ring custody.
- Closed diagnostics and targeted malformed-business-input rejections; current navigation/advice and bounded history/grant pages.
- Coupled consumer-contract identity and a fresh database baseline; earlier installations remain preserved with matching software.
- Duende OAuth/OIDC clients, offline localized CLI help, and strict loopback callback handling.
- Conservative CLI output-loss handling, bounded readiness and explicit browser recovery preserve delivery uncertainty.
- Managed build/process controls replace native components; framework-dependent publication retains reviewed redistribution notices.
- Owned Compose readiness, private path handling and identity memory budgets improve evaluation setup.
- Closed domain types, pure verification folds, independent contract/record checks and retained numeric growth evidence strengthen verification.

## [0.10.0] - 2026-10-17

[Published release notes](https://github.com/resoltico/claimcore/releases/tag/v0.10.0).

- Owner-private file admission checks ownership, modes and ACLs on the qualified platforms.
- A coupled twelve-endpoint client/host contract separates principal syntax from authoritative identity admission.
- Case listing and bounded actor/grant views authorize independently and preserve snapshot scope.
- Generated browser authoring and complete decoders cover business, stewardship and authority work; preferences retain only their declared fields.
- PostgreSQL verification, project closures and bounded fixture/process cleanup gain dedicated controls; native publication prerequisites are documented in the release notes.

## [0.9.0] - 2026-10-15

[Published release notes](https://github.com/resoltico/claimcore/releases/tag/v0.9.0).

- One PostgreSQL authority and accepted ledger replace the primary/witness model; incompatible installations are refused untouched.
- A coupled eleven-endpoint contract and versioned RFC 8785 records define case work and exact bounded wire values.
- Current authority controls snapshot disclosure; preview remains advisory and execution rechecks state under the ledger lock.
- Case references retain accepted spelling, service principals need explicit registration/grants, and historical accepted values remain readable.
- VOID, REINSTATE and ERASE become accepted case acts, with live erasure limits stated explicitly.
- Build and verification stages are simplified; product-managed witness, copy-custody and backup/restore orchestration are removed.

## [0.8.0] - 2026-10-08

[Published release notes](https://github.com/resoltico/claimcore/releases/tag/v0.8.0).

- Dependency auditing retires the patched build-tool advisory exception and refreshes pinned runtimes and providers.
- Docker contexts exclude private/generated material, while publication retains package-specific redistribution notices.
- Witness schema and asynchronous native interfaces change; matching deployments and fresh compatible baselines are required.
- Exact draft comparison, independent preference changes and delayed-result handling preserve authored browser state.
- Database and audit work honor cancellation; timestamp validation, runtime diagnostics and bounded evidence handling are tightened.
- Operating guidance covers public origins, separate listeners, private macOS paths and complete deployment qualification.

## [0.7.0] - 2026-10-04

[Published release notes](https://github.com/resoltico/claimcore/releases/tag/v0.7.0).

- Original work and incoming contributions move to MPL-2.0; covered redistribution requires corresponding source information.
- TLS revocation, public-only trust roots, private-file Unicode handling and platform admission receive security hardening.
- Raw Ed25519 key comparison enforces signing-role separation; backup and lifecycle approval controls bind current authority and time.
- Session deadlines and conservative CLI cancellation/output handling preserve unresolved mutation outcomes.
- Browser recovery and stale-read handling preserve the intended case, current disclosure and authored values.
- Bounded frames, typed admission phases and Unicode warnings make input/delivery behavior explicit.
- Independent oracles, complete report discovery and owned restore/overload controls strengthen qualification; detailed historical advisory exceptions remain in the published notes.

## [0.6.0] - 2026-10-02

[Published release notes](https://github.com/resoltico/claimcore/releases/tag/v0.6.0).

- A separately credentialed PostgreSQL witness records acceptance, attempts, grants, lifecycle transitions and owner authority.
- Actor-bound authorization, void/reinstatement holds and staged privacy erasure govern case work.
- Signed copy custody, encrypted captures, isolated restore qualification and two-owner terminal retirement support the then-current operating model.
- Fresh schema and client/native contracts replace earlier baselines and unbound facades; recovery artifacts become authenticated and installation-bound.
- Authority, clock and TLS checks cover runtime opening, delayed work and audits.
- Contributor tooling, compiled boundaries, source/publication evidence and strict report qualification are expanded.

## [0.5.0] - 2026-09-23

[Published release notes](https://github.com/resoltico/claimcore/releases/tag/v0.5.0).

- English, Latvian and Arabic browser text, RTL layout and independent display formats preserve drafts and prepared work.
- Initialization binds one schema, installation identity and immutable business time zone; earlier migration and historical import paths are removed.
- Versioned canonical requests, recovery envelopes and closed diagnostic identities require matching clients and exact uncertain retries.
- Explicit project dependencies and scalar-aware identity strengthen contributor and integration boundaries.
- CLI/database delivery handling, typed HTTP failures and targeted correction guidance preserve known outcomes through failures.

## [0.4.0] - 2026-09-21

[Published release notes](https://github.com/resoltico/claimcore/releases/tag/v0.4.0).

- Installation-calendar guidance requires consistent host time-zone data and canonical IANA identifiers.
- Compiled component boundaries and strict decoding/property controls cover protocol and recovery surfaces.
- Hosting and CLI protocol responsibilities are separated, and pinned toolchains/publication trees are documented.
- Canonical identity and workflow policy receive preventive hardening; GitHub release notes avoid duplicate headings.

## [0.3.0] - 2026-09-20

[Published release notes](https://github.com/resoltico/claimcore/releases/tag/v0.3.0).

- One-step factual correction covers registration, decision and payment facts while retaining the thirteen-field register.
- An installation-wide business time zone and safer bounded recovery clarify unfinished work.
- Coupled client contracts, fresh identities after editing and durable revocation prevent stale work from changing a case.

## [0.2.0] - 2026-09-14

[Published release notes](https://github.com/resoltico/claimcore/releases/tag/v0.2.0).

- Backup/restore guidance requires reconciliation of accepted work newer than a restored checkpoint.
- Replaying accepted work returns the original receipt without prior recovery details.
- Conflicting retries preserve private receipt/recovery information and do not repeat the accepted act.

## [0.1.0] - 2026-09-13

[Published release notes](https://github.com/resoltico/claimcore/releases/tag/v0.1.0).

- First release.

[cli-reference-0.12]: https://github.com/resoltico/claimcore/blob/v0.12.0/docs/cli.md
