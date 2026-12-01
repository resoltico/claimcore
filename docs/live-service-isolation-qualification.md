# Live service isolation qualification

The reviewed baseline is `b81f78fcc09347a532e6599353a084436970567c`. The workspace archive's eight
manifest entries passed SHA-256 verification. The local runtime reproduction used a synthetic
register, an independent witness and a TLS identity provider. Published release `v0.25.0` is the
comparison point for Unreleased. The isolation changes leave the durable format and release number
as they were at the reviewed commit.

## Pinned baseline freeze

The Release baseline added temporary phase markers to the existing readiness transaction. Its source
archive SHA-256 was `72252ec3f31159b2465ea371cfba1d3e35035cfe14bee0dda5c838813f33b74d` and the
runtime image index was `sha256:acb237a5454763333e09285a0e526a22c6c4b0a8cfea5756e1849a457b75879b`.
It used Linux arm64, Docker Engine 29.9.3, the repository-pinned .NET 11.0.100 images, Node 26.13.1,
npm 12.2.3, PostgreSQL 19.0 and Npgsql 11.0.0. No provider settings were changed before this run.

| Observation | Result |
| --- | --- |
| Ready before pause | HTTP 200 in 24 ms |
| Primary paused, liveness | HTTP 200 in 45 ms |
| Primary paused, independent witness | HTTP 200 in 93 ms |
| Primary paused, readiness | No status after 42.009 s. The external probe exited 28. |
| Ready after unpause | HTTP 200 in 68 ms |
| Warm primary provider | Transaction object obtained within 1 ms. Cancellation requested after 2.004 s. Transaction configuration returned after 42.143 s, followed by failure after cleanup at 42.151 s. |
| Concurrent open attempts | Other probes requested cancellation after about 2 s. Two ended after about 15 s and a third ended after 6.5 s during recovery, without entering the transaction delegate. |
| Fresh primary attempt after recovery | Configuration, installation check, generation query and cleanup completed within 5 ms, with a successful observation. |

The primary request was waiting inside transaction configuration, before installation and
generation checks. The cold attempts were still opening the connection. The markers do not identify
the exact internal socket or cancellation-connector call. The pinned driver source shows that the
cancellation-response setting applies after the cancel request attempt. The application therefore
keeps ownership through cleanup and the HTTP health path reads a separate snapshot.
[Npgsql 11.0.0 cancellation implementation](https://github.com/npgsql/npgsql/blob/v11.0.0/src/Npgsql/Internal/NpgsqlConnector.cs#L1804)

The faulted service was unpaused and the disposable baseline Compose containers, volumes and
network were removed. The phase markers were discarded from the candidate. Evidence in this
document contains timings, statuses and build identifiers only.

## Candidate checks

The regenerated wire contract identity is
`2d7cb4ab23b99213763886036163cb597cac70565e62ff13f19a36ef1ed23454`. The Release CLI reports the
same identity. The contract check and the independent Python schema checks passed. The Python
checks accepted five declared 503 pairs and rejected ten invalid status or phase combinations.

| Check | Result |
| --- | --- |
| Locked restore and local Release solution build | Passed on .NET SDK 11.0.100 with zero warnings and errors. |
| Local production Web bundle | Passed with Node 26.13.1 and npm 12.2.3. |
| Full Web unit rerun | 244 files and 1,490 tests discovered and passed with two workers. The final logout refactor passed all ten session tests, Web lint and the production build. |
| Focused native suite | 11 discovered and passed, zero skipped. It exercised runtime shutdown, binding and CLI authentication. |
| Focused Server suite | 20 discovered and passed, zero skipped. It exercised cancellation-ignoring readiness cleanup, issuer observer cancellation, session interruption, installation refusal before body reads, stalled-upload shutdown and request log canaries. |
| Final issuer and readiness regression | Four discovered and passed, zero skipped. It exercised the HTTP handler directly, the cancelled first observer and the late-result control. |
| Disclosure boundary | All three independent build controls rejected the intended unauthorized path. |
| Compose configuration | Evaluation with the streaming and test overlays and production with the streaming overlay parsed successfully. |
| Delivered TLS relay fixture | Accepted a synthetic message, disconnected before final acknowledgement when the cut was set, and accepted again after the cut was removed. |
| Delivered collector scrape transport | HTTP 200 on the loopback scrape port after separating the scrape bridge from the internal StatsD network. |

The initial full Server run found 158 tests, with 141 passed, 17 failed and zero skipped. The focused
rerun corrected stale expectations and confirmed the transfer regressions were fixed. Several full
suite failures occurred before the tests reached application behavior because PostgreSQL or Keycloak
fixture startup timed out. The first independent published consumer found one case and could not
start its Docker fixture. The authorized Docker Desktop restart restored its daemon API temporarily. The
independent published rerun again discovered one case and ended while waiting for the owned
Keycloak fixture. The external consumer did not run its live assertions.

The initial Web unit run found 1,490 tests across 244 files, with 1,480 passed. Three failures referred
to the earlier logout behavior. The updated ten-case session suite passed in the targeted rerun,
including retry after reload. A detached reviewed-baseline control reproduced the work-query return
failure for row availability enabled and user override disabled. A one-worker rerun passed all 24 cases in the five previously failing files. The full two-worker
rerun passed all 1,490 cases.

## Linux field attempts

The standard Dockerfile build restored locked dependencies in the pinned Linux SDK and stalled
while preparing browser catalogs. It produced no qualifying candidate image. To exercise the
delivered edge, relay, and collector, a disposable Compose override mounted a framework-dependent
Release publish in the Dockerfile's pinned Linux ASP.NET runtime
`sha256:4f2b9809c1974acd91dc04777bf464808fb5d22a3455c6657a97847077878936`.
PostgreSQL and the witness became healthy. The initialization service exited successfully after
the override was corrected to mirror the Dockerfile's entrypoint and working directory.
The host's own readiness probe reached healthy on this test stack.

A live login request on the first two publishes exposed an invalid-program exception in the
backchannel when it executed on Linux. The delivered implementation uses an HTTP-message
continuation instead. Its four-case Server rerun passed, including the direct HTTP backchannel
regression. The final publish used these SHA-256 values.

| Artifact | SHA-256 |
| --- | --- |
| Host assembly | `0e66b64ebc5367a428fbae95e1037a1d38654edfb98fa00e90fc352dd7314511` |
| CLI assembly | `b05477a0b8ff5565cc737e6098e7eb1a743bea6b2e7f22674d8a11912643388c` |
| Web index | `726a426a78d9ca210c718abaf35e6af8e4906391864d9cdefe22013d913739e6` |

The edge later stopped completing TCP connections during the final publish's startup window.
The Docker Engine socket also timed out on its own health endpoint.
The final mixed Web, CLI and API run did not reach its baseline health gate. The timeout prevented
qualification of Linux login recovery, same-ticket recovery, streamed transfer faults, collector
interruption under traffic, and shutdown and settlement under the delivered edge. The standalone
relay fixture established acceptance, final acknowledgement loss and relay recovery. Durable
no-resend behavior through that relay was not qualified in this field run.

Docker also timed out during candidate teardown. The disposable candidate stack and its private
synthetic configuration remain for cleanup. The baseline Compose stack and its private
configuration were removed.

These observations leave the all-Linux package, the independent published consumer, and the final
mixed fault matrix open. The local verification does not establish release readiness.

## Audit follow-up

The audit inspected candidate tree `ee8e8d0b6686cc30d5cabd0e07cf77bda1a32fdf`. It reproduced
green readiness with an overdue provider check, an unclassified OIDC timeout after response
headers, and CSV delivery with no total deadline. It also observed an independent-consumer
fixture failure and one fixture-disposal failure in a 23-case focused run.

The revised delivery snapshot was tree `234853d3da487b40177f3a0defd81a5b526366f9` before this
qualification entry. Its source archive SHA-256 was
`144d06d91d698a1febea97a086150fe3834258c96e18ae93d7b3fc89d4112cf6`. The current generated wire
identity is `71b692a0f4a26ded77d8e776f5c5cd8bb1f573001e4a6a08a4ca4e7095720b91`.

| Local Release output | SHA-256 |
| --- | --- |
| Host assembly | `becf7e94bc657ae4b7d2ebcb499a6f7ba2dc77779fd30fee980e37a6cc2f2750` |
| CLI assembly | `74dccf94cecb1376a3be86a78ddf57bb12d9c8cd5fe32e9d0b64d83f8b2d9dcf` |
| Web index | `962456a0b659f82b1f9e65650a8d397d5539b6c64269917fb26ea170664f0a98` |

- A Release solution build passed with zero warnings and errors. Web lint and the production bundle passed.
- Ten focused Server cases passed with zero skips. They included an overdue probe with a still-fresh prior success, CSV progress followed by cancellation and withheld writer cleanup, authenticated edge logging, stalled PAR, and the callback distinction between HTTP 401 and the HTTP 503 recovery page.
- The CLI status control passed. A valid 503 application failure stayed an application result. The same body at 200 left the dispatched operation uncertain. Twelve independent OpenAPI assertions checked status, body and phase on JSON, CSV and attachment routes.
- Six focused Web files and 102 cases passed. Test fixtures cover the declared 503 application result and refusal of the same body at 200.
- The first dispatched-upload cut used bytes already attached to the case and reached the duplicate-attachment rule. The corrected fixture uses distinct bytes. Its rerun discovered one case and failed before the assertions when Testcontainers could not connect to either Docker socket.
- The revised evaluation and production streaming profiles parsed successfully. The earlier disposable Docker stack was removed after the engine briefly recovered.

The pinned packaging attempt used source archive SHA-256
`435d340e8fb42d0cce95d929d6ccadad31c39f9800fc6fc7026280612c7d5b19` before the final
generated TypeScript typing and test-fixture corrections. Catalog generation finished. The
frontend install stopped progressing and the Docker health socket timed out again. The
local checks and this packaging attempt have distinct build identities.

### Field observations after the audit fixes

The fallback image index was
`sha256:a0e4abb7d71644b37e70b6a863344ca3e81db44030eba5539122c6fd1d91137d`
on Linux arm64. It contains the two checksum-matched host and Web outputs above in the pinned
Linux ASP.NET runtime. The field CLI had the recorded CLI checksum. This image was assembled
from the local locked Release publish after the standard Dockerfile attempt stalled.
The delivered evaluation, streaming, collector and relay Compose configuration ran the field
stack. There was no application bind mount or alternate application configuration.

| Intervention | Observed result |
| --- | --- |
| Healthy stack and ingress controls | All five health endpoints returned 200. Chromium authenticated. CLI context exited 0 and the bearer context returned 200. CSV returned identity encoding, exact length and matching installation. Wrong HTTP Host returned 403, an oversized request returned 413, and the previous contract identity returned 409. |
| Independent witness pause | Liveness, primary and identity stayed at 200. Readiness and witness health returned 503 in 19 and 18 ms. The authenticated session remained usable. Protected API and CSV returned `WITNESS_UNAVAILABLE / NOT_STARTED` with 503. CLI exited 3. Fresh witness observations restored readiness. |
| Primary freeze | Liveness, witness and identity stayed at 200. Ready and primary returned 503 in 21 ms each. The workspace document returned 200 in 13 ms. Unpause restored ready and primary to 200 and the original session remained authenticated. |
| Session-table lock | The workspace document returned 200 while both active session calls returned typed `SESSION_STORE_UNAVAILABLE` at 503. The held ticket authenticated again after unlock. |
| Warm issuer pause | Liveness and readiness stayed at 200. Identity health returned 503 in 28 ms. A new login returned `IDENTITY_PROVIDER_UNAVAILABLE` at 503 after about 10 s. The existing session remained valid and identity health returned 200 after unpause. |
| Collector interruption | API context returned 200 and a separate CLI context invocation exited 0 while the collector was stopped. ClaimCore metrics returned after collector restart. |
| Normal Compose stop and restart | The edge returned 502 after the host stopped with exit 0. Health and the original browser session recovered after restart. |
| Edge identifier and privacy | Host and proxy logs shared a generated identifier. The correlation credential, forged identifier and credential canaries were absent. Five additional runtime secret canaries had zero matches. |
| Delivered TLS relay cut | The relay withheld and then dropped final acknowledgement after 2.49 s. ClaimCore liveness stayed at 200. The fixture did not send a real ClaimCore digest in this phase. |

The full Web rerun completed 1,490 of 1,491 cases successfully. One test timed out. Its
six-case file passed immediately in a one-worker rerun. The published independent consumer
was selected again, but its test session aborted during fixture startup before a case completed.
The corrected PostgreSQL attachment test passed on a later rerun. It confirmed an already
dispatched upload can commit after disconnect, the host logs that settlement, and an unavailable
acknowledgement withholds attachment bytes and returns a typed 503.

Compose teardown removed the final field containers, volumes and networks. Private synthetic
inputs and captured payloads were removed after teardown. The earlier baseline and candidate
cleanup outcomes remain recorded above.

The separate pinned-PostgreSQL digest integration case passed with zero skips. It exercised
durable uncertainty and no resend with an independent witness and a real TLS relay fixture.
The delivered relay cut above establishes the end-to-end TLS transport behavior separately.

The field run did not exercise a progressing slow download through the edge, saturated CSV
egress, or exact-limit upload through the edge. It also did not exercise delayed acknowledgement
for a real digest in that stack, or an admitted write during normal Compose stop or a forced stop
deadline. The callback and delivery-deadline controls above used focused fixtures. Live edge-to-host
correlation was verified on admitted requests. A gateway error after upstream receipt remains a
separate cut.

A final standard Dockerfile attempt used the delivery source archive above. Locked restore
completed. The catalog stage made no further recorded progress for more than six minutes,
during which Docker's own API also timed out. The stalled build was stopped without a release
image. The published independent consumer and the remaining end-to-end cuts therefore still
block release qualification, despite the passed mixed field sequence and local controls.

## Second audit follow-up

The independent audit matched 2,048 source files and the Host, Web and CLI checksums from
the preceding delivery. Only the qualification report differed from that source archive.
The new delivery snapshot was tree `39c3b6fae2c5d4d02ce1fe2240dc3b98a5f78aa8` before this
entry and has source archive SHA-256
`72960efe4bece0f1bb78949f7508a19e58861d336ebbabde16e2c6a10e84afb0`. The current generated
wire identity is unchanged from the preceding section.

| Local Release output | SHA-256 |
| --- | --- |
| Host assembly | `a5287885425f79187be0cc67b99ae9ad08aff75bd12644b88056f44ebb83376d` |
| CLI assembly | `74dccf94cecb1376a3be86a78ddf57bb12d9c8cd5fe32e9d0b64d83f8b2d9dcf` |
| Web index | `962456a0b659f82b1f9e65650a8d397d5539b6c64269917fb26ea170664f0a98` |

- A local Release solution build and contract check passed. The focused Server rerun
  discovered and passed 18 cases with zero skips. An earlier run exposed a bare dependency
  container used by a middleware options test. That test now uses the real host lifetime.
- The callback control exercised the framework token exchange. An authentic rejected grant
  returned the 401 recovery page. Client configuration rejection, unknown errors, an empty
  success object, malformed ID-token framing, a temporary error and a stalled body returned
  the 503 recovery page. The backchannel controls distinguished caller cancellation from
  host shutdown. The TCP rerun preserved the authentic 400 and classified stalled,
  truncated, unknown-error, invalid-client and unusable-success replies as dependency failures.
- A checksummed OpenTelemetry Collector release binary reported the absolute
  `csv_delivery` gauge at one. With the lease held throughout, the collector was stopped
  for six seconds and restarted. The fresh collector reported one, then zero after release.
  The probe ran on macOS ARM64 with the shipped collector configuration and loopback ports.
  The release asset is tagged v0.140.0 and its binary reported v0.140.1.
  [Official collector release](https://github.com/open-telemetry/opentelemetry-collector-releases/releases/tag/v0.140.0)
- The audit's loopback Kestrel probe saw HTTP 200 headers on a progressing 4 MiB CSV.
  A concurrent control request received 200. With a 550 ms configured deadline, the audit
  observed the timer signal near 553–554 ms and writer return near 2.4–2.6 s. The client
  drained fewer bytes than declared and saw an I/O failure. The separate in-process control
  held the writer past cancellation to check ownership. Neither control measures end-to-end
  permit reuse through the deployed edge.

Both configured Docker socket paths timed out and resolve to the same Engine socket.
No alternate Linux context was configured. The stalled Desktop build was not repeated.
The package from the standard pinned Dockerfile, the independent published consumer, and
the remaining deployed transfer, relay settlement, shutdown and gateway correlation cuts
still require a stable authorized Linux runner.

## Third audit follow-up

The audit matched 2,048 archived regular files and the Host, Web and CLI checksums from
the preceding delivery. It reproduced HTTP 401 on the browser callback when a compact
ID token had an invalid JSON payload. The regression now exercises that callback. The
backchannel decodes the token with the pinned IdentityModel parser before handing a
well-formed response to the framework for validation. A decoder failure maps to the
sanitized `IDENTITY_PROVIDER_UNTRUSTED` result without attaching the decoder exception.
The exact-assembly TCP probe rejected the malformed JWT as a typed dependency failure
and still passed through the genuine `invalid_grant` response.
The local Release solution build and contract check passed. All 18 focused Server cases
passed with zero skips, including the browser callback regression.
[IdentityModel JSON token parser](https://github.com/AzureAD/azure-activedirectory-identitymodel-extensions-for-dotnet/blob/8.23.0/src/Microsoft.IdentityModel.JsonWebTokens/JsonWebToken.cs)

The supported telemetry topology is one Web process per collector and a distinct scrape
target for each replica. The audit repeated the single-sender restart control and recovered
the gauge from one to one, then zero after release. It also observed a shared collector
merge two senders into one gate series, where the zero sender masked the held lease.
Shared ingestion is outside the supported topology.

The revised delivery snapshot was tree `ce3b1816a4ed6f272962b577114cc1de8bb83edc` before
this entry. Its source archive SHA-256 was
`fad91d3581fb025f86270366f8ab1001bc68610751f1c18b189da6c3d0aae214`.
The generated Web and CLI wire identity is unchanged.

| Local Release output | SHA-256 |
| --- | --- |
| Host assembly | `f647a3a6c96032a52dab14fd78e278600bc9feb555bb05b17bf136433e87cb97` |
| CLI assembly | `74dccf94cecb1376a3be86a78ddf57bb12d9c8cd5fe32e9d0b64d83f8b2d9dcf` |
| Web index | `962456a0b659f82b1f9e65650a8d397d5539b6c64269917fb26ea170664f0a98` |

Both `docker image ls` and `docker info` exceeded the five-second probe bound. The
configured contexts still refer to the same Desktop Engine. The standard pinned build
and independent published consumer were not restarted on that Engine. Deployed slow upload
and download, CSV saturation and permit reuse, exact-limit upload, real SMTP final-ack loss
and durable no-resend, admitted and forced shutdown with settlement after restart, and
upstream-received gateway-failure correlation remain unverified on a matched standard image.

## Independent re-audit closure

The re-audit matched the third audit follow-up's source archive and Host, CLI and Web
SHA-256 values. Of the 2,048 archived regular files, only this report differed from
the worktree. The contract check and all 18 focused Server cases passed independently.
The TCP probe against the delivered assembly classified the malformed compact JWT as
an issuer dependency failure and passed through the genuine `invalid_grant` response.

The audit exercised the supported topology with two actual exporters and two
checksummed OpenTelemetry collectors on separate loopback ports. With one lease per
exporter, the collectors reported `(1, 1)`. The second release produced `(1, 0)`.
Restarting the first collector while its lease stayed held recovered `(1, 0)`.
The final release produced `(0, 0)`. These were local collector checks.

Release qualification remains blocked. The audit's bounded Engine probes for ping,
version, containers and images all timed out. Both configured Docker contexts target
the same Desktop Engine. There is no configured alternate runner. Qualification
requires authorized access to a healthy Linux x64 runner with Docker and Compose,
the pinned toolchains and access to their locked package and image sources, and the
ability to run and remove isolated synthetic stacks. The stalled Desktop build was
not repeated.

From one delivery snapshot, the remaining gates are the standard pinned Dockerfile
image and matched CLI and Web package, the independent published consumer, and the
shipped-stack fault cuts. Those cuts include progressing uploads and downloads, CSV
saturation and actual permit reuse, exact-limit upload, real ClaimCore SMTP final
acknowledgement loss and durable no-resend, admitted writes during normal and forced
shutdown with settlement lookup after restart, and upstream-received gateway-failure
correlation. Artifact identities, redacted results and teardown remain part of that
qualification.

## Docker recovery and pinned build retry

The retry snapshot was tree `b1d3896aa16aa9aedab37c753df8cbc7395887e7`. Its source archive
SHA-256 was `3ade4e03c07bd5240ba8aef0dc99df643339393d44aaba86fd92e706ec8249e1` and
the unchanged Dockerfile SHA-256 was
`cd1e72b80fa08d1ae3630f4bc83e2d63abb37f386c4e70bccea0de211adef70e`.

- The pinned Linux runtime reported x64 under Desktop emulation. The standard amd64
  Dockerfile build reached archive extraction in the pinned SDK and failed with
  `Function not implemented` when GNU tar tried to open archived files. The error
  is consistent with the reported Ubuntu tar and emulator syscall interaction. The
  running Desktop VM used Rosetta.
  [Ubuntu tar bug 2166326](https://bugs.launchpad.net/ubuntu/+source/tar/+bug/2166326)
- Native arm64 extracted the same archive and restored locked catalog dependencies.
  The Engine stopped answering health probes during catalog generation. The restart
  interrupted that build with an RPC EOF. The Desktop restart command could not stop
  the original backend. A scoped SIGTERM replaced it and restored Engine responses.
- After recovery, a temporary container-backed BuildKit worker was configured with
  a four-CPU quota, 4 GiB memory limit and at most two parallel stages. The Engine
  timed out again during the pinned worker image pull, before the worker started.
  The bootstrap was cancelled and the temporary builder was removed after recovery.
- The declared `linux-x64` CLI package built using locked restore from the retry snapshot.
  Its executable SHA-256 was
  `f486137ee2b4f0d4c47ee4288826d7e394e8a67ea0c5a2261680a4f53ef75c22`.
  It ran `version --json` inside the pinned x64 Linux runtime and reported contract
  identity `71b692a0f4a26ded77d8e776f5c5cd8bb1f573001e4a6a08a4ca4e7095720b91`.
  The local CLI archive SHA-256 was
  `38fe15d7aa9654053968335d58b078ec5dfe5b54533d0a335181688a0017fba9`.
  The project declares the x64 CLI release RID. A separate arm64 CLI attempt refused
  locked restore because that RID is absent from the lock file.
- The independent consumer was retried without a competing build. Both PostgreSQL
  fixtures reached readiness. The Keycloak fixture did not reach its port and the
  Engine stopped responding again. The retry was interrupted during fixture startup,
  before the independent consumer could run its assertions.

The retry produced a runnable x64 CLI package. The standard image and matched deployed
Web package, the independent consumer and the remaining shipped-stack fault cuts are
still open. An authorized healthy native Linux x64 runner remains the qualification
prerequisite.

The independent run reported zero completed cases and exited 143 after cancellation.
The disposable field configuration and its private keys were removed before any Compose
field stack started. Final Engine recovery required stopping orphaned Desktop backend
and virtualization processes and launching the app again. Desktop reported running.
The Engine's health probe still timed out, so removal of the independent run's Docker
fixtures and recovery of the pre-existing stack could not be verified after that last
restart. No Docker settings, user images or user volumes were purged.

## GitHub-hosted Linux x64 qualification

The public review branch runs the regular ClaimCore CI and a separate, read-only qualification
workflow on GitHub's Ubuntu 24.04 x64 runners. The separate workflow runs the Python consumer
against the published fixture and the fault probes through the shipped streaming Compose
stack. Neither workflow publishes the artifacts or deploys the stack outside its runner.

The [first complete hosted attempt](https://github.com/resoltico/claimcore/actions/runs/46577431176)
built the standard pinned image and started the disposable stack. The field driver stopped before
its assertions. The independent consumer discovered one test, reached the live HTTP and CLI
assertions, and timed out at the terminal EOF probe. It had passed the new failure-code, phase
and status controls. The [regular CI run](https://github.com/resoltico/claimcore/actions/runs/46577431090)
reported eight failures in 1,318 pure tests and one failure in 166 Server tests, with zero skipped.
The old cases still expected HTTP 200 for a definite store-unavailable result or expected all
non-200 OpenAPI responses to be a host-only reference. The exact-limit HTTPS fixture used an
unavailable test store. The regular Compose smoke also expected a response body from the
snapshot-only identity health route. These checks were updated to verify their respective
boundaries. The local Release build and the 15 focused pure cases and one exact-limit Server
case then passed with zero skipped.

The reconsidered wire identity is
`403aee214b4af76f90ff23cf7a5d83648fb00b728835c86bf012829a9debc4a7`.
The [second independent consumer attempt](https://github.com/resoltico/claimcore/actions/runs/46578597138)
again reached the EOF probe and timed out. Waiting for the prompt alone left a race with
the .NET terminal mode change. The probe now waits until its PTY leaves canonical mode before
sending Ctrl-D. The updated regular Linux x64 pure, Server and Web suites passed.

The second streaming run built and started the standard image and matched local CLI from a
single runner checkout. The baseline reached all five green health endpoints. The 25 MiB slow
upload reached acceptance after 14.5 seconds, a competing upload returned 429 and the API
stayed at 200. A progressing attachment download held its slot. A competing download was
refused, then a later download verified all 25 MiB and the original SHA-256 after slot reuse.
The 3.4 MB CSV fit through the runner's socket queues before the competing request, which
returned 200. That run did not establish CSV saturation, its deadline or permit reuse.
The next probe constrains TCP buffer autotuning in only the disposable Web and edge network
namespaces to make that cut repeatable. It preserves the shipped application and edge budgets.

The same run verified primary and witness isolation, same-cookie recovery after a real
session-table lock, issuer recovery and the collector interruption. It observed a real
PostgreSQL waiter before stopping the Web container. The admitted operation returned ACCEPTED
and stayed accepted after restart, and Web exited 0. Killing Web during another observed
waiter produced an edge 502 and a PENDING lookup after restart. Suspending Web during an
observed waiter produced a 504 with the exact trusted request ID subsequently recorded by
Web. The real digest worker lost its relay's final acknowledgement, recorded durable UNKNOWN
and made no second send on the next sweep after restart. Five secret canaries were absent
from the Web and edge logs and disposable Compose teardown succeeded.

The second field run checked tree `fcb013b55e1f2793d6561d156c450e4f189d9cc6` from the
synthetic PR merge checkout `9de4fff81c1f53ea50ebf78c04f1757191f63450`. Its source archive SHA-256
was `e925ef3d76e6034e33dc511446c4a198be1c0ad826a69a9d3ffbac5cc326a2b6`.

| Output of that build | SHA-256 |
| --- | --- |
| Standard runtime image | `7ecf02fda69ce5f66f3fae31c88f81f745c961786e7bfb7012d3f60649184ca3` |
| Host assembly | `d41af688f60cf77859ede37b27eda3a448e54aedd1d5734dbc1dac84b2ac173c` |
| CLI apphost | `f486137ee2b4f0d4c47ee4288826d7e394e8a67ea0c5a2261680a4f53ef75c22` |
| CLI assembly | `89ed36212ada09d743db2d5de34c63cd1921236aec4e0d125abe9786475fb045` |
| Web index | `3d332d67bcdca80980db810f30a766f0113b9a8b6eb9c6907a84ca76f9b55f4f` |

The [third independent consumer attempt](https://github.com/resoltico/claimcore/actions/runs/46579884621/job/142411450681)
passed one discovered test with zero skips. The consumer completed all 14 groups and
independently admitted 84 JSON replies. Its local Desktop retry ended during fixture startup
and did not reach consumer assertions. A later bounded probe of the earlier disposable
Desktop Compose project again timed out before it could verify teardown.

Constraining socket autotuning alone still allowed the CSV to complete at the host
before its receiver drained it. The next cut shapes the disposable Web-to-edge link.
This holds the actual producer and leaves the server and proxy configuration untouched.
The relay's TLS floor was also verified independently. TLS 1.0 and 1.1 connections
were refused and TLS 1.2 reached the synthetic greeting.

The first link-shaping attempt used an interface also carrying provider traffic. The
CSV response failed the expected length at 15.5 seconds, consistent with hitting
the materialization budget before delivery. The revised cut selects only traffic from the HTTPS listener to the shipped
proxy. It also checks the media type and declared length before starting its delivery
clock.

### Passing hosted run

The [streaming Compose fault run and independent consumer](https://github.com/resoltico/claimcore/actions/runs/46582364150)
both passed. The runner used the normal pinned Dockerfile and shipped evaluation, streaming
and relay Compose configuration with synthetic inputs. The PR merge checkout was
`b8c7619e7718816b49787c8782ef8f6ebc4d32bb`, with review head
`c297477518c28a6509093357b687988f148e49fa` and source tree
`8078670de7b2c2fa914604fa2a120696bcb55332`.

| Build input or output | SHA-256 |
| --- | --- |
| Source archive | `fc4df9591caf94d8a1804cf63db6269fb0830d6f4b8c2109f1c879359a589dc7` |
| Pinned Dockerfile | `cd1e72b80fa08d1ae3630f4bc83e2d63abb37f386c4e70bccea0de211adef70e` |
| Standard runtime image | `9799edc4afc099052f29f0f1029fbddb6b3d5f6cfb77bac47da2782845612909` |
| Host assembly | `d41af688f60cf77859ede37b27eda3a448e54aedd1d5734dbc1dac84b2ac173c` |
| CLI apphost | `f486137ee2b4f0d4c47ee4288826d7e394e8a67ea0c5a2261680a4f53ef75c22` |
| CLI assembly | `e357363895935927096987bf1d76e35668ae2df6804ea4d1238184dad1cff192` |
| Web index | `3d332d67bcdca80980db810f30a766f0113b9a8b6eb9c6907a84ca76f9b55f4f` |

| Fault or control | Observation |
| --- | --- |
| Baseline and boundary controls | Five health endpoints returned 200. Authenticated browser, published CLI and bearer API worked. Wrong host returned 403, oversize framing 413, and the previous contract 409. |
| Progressing exact-limit attachment upload | Accepted 26,214,400 bytes in 14.4 s. A competing upload returned 429 while the API returned 200. |
| Progressing attachment download | The first download read 24,576 bytes before the client disconnected. A competing download was refused with 429. After cleanup the slot was reused and all 26,214,400 bytes and the original SHA-256 matched. |
| CSV delivery during backpressure | The response declared 3,408,817 bytes. A competing export by the same principal returned 429 and the ordinary API returned 200. The client consumed 1,114,112 bytes during paced reads. |
| CSV abort, cleanup and receiver handling | The host recorded `TransferDeadline` after 31.656 s of total request lifetime, including materialization. The receiver observed an incomplete object with 1,448,554 bytes by 34.270 s after headers. After removal of the network cut the next export reused the slot, returned 200 and delivered the declared length in 1.535 s. The separate regression holds ownership if writer cleanup outlasts the deadline. |
| Primary freeze | Liveness, independent recovery health and the browser shell returned 200. Local readiness and primary health returned 503. All five health endpoints recovered. |
| Witness freeze and disclosure | Liveness, primary health and the authenticated browser session stayed available. Bearer API and export refused with `WITNESS_UNAVAILABLE/NOT_STARTED` and the CLI exited 3. Witness and readiness recovered after unpause. |
| Session interruption and recovery | Two requests waiting on a real session-table lock returned typed `SESSION_STORE_UNAVAILABLE/NOT_STARTED`. The browser shell still returned 200. The original cookie remained authenticated after recovery. |
| Issuer and collector isolation | The paused issuer degraded only identity health and new login, with a typed login 503. Identity health recovered. A bearer API call succeeded with the collector stopped, and the collector was restarted. Independent endpoint-specific issuer and collector gauge controls are recorded above. |
| Admitted write at Compose stop | A real PostgreSQL waiter was observed before stop. The write returned ACCEPTED, the host exited 0, and the operation remained ACCEPTED after restart. |
| Forced stop and gateway correlation | Killing Web during another observed waiter caused an edge 502 and a PENDING lookup after restart. A separate suspension after upstream receipt caused a 504 with the exact request ID later logged by Web. |
| SMTP final acknowledgement | The real SMTP acknowledgement was held for 2.353 s, during which the API returned 200. The cut then dropped the acknowledgement. PostgreSQL recorded durable UNKNOWN and the next digest sweep after restart sent nothing. |
| Privacy and cleanup | Five credential canaries were absent from the host and edge logs. The runner removed its disposable Compose stack and volumes. |

The independent consumer discovered and passed one test with zero skips, completing all
14 groups and independently admitting 84 JSON replies. The matching regular qualification
passed 1,318 pure tests, 166 Server tests and 1,491 Web tests across 244 files.
The prior hosted attempts, local fallback and Docker Desktop failures are retained above.
The report and one-off workflow cleanup are separate from the qualified application,
contracts, relay and deployment configuration.

### Sequential paging follow-up and final product build

The next [full PostgreSQL check](https://github.com/resoltico/claimcore/actions/runs/46583551965/job/142424059981)
found 491 cases, with 485 passed, six failures and zero skipped. Three administration
checks needed to include the new closed dependency field, the session drain check needed
the typed shutdown refusal, and the HTTP pressure check expected incomplete bodies to
take provider permits. The remaining failure reproduced a 429 between sequential CSV
pages. The final result now releases its reservation as soon as the host writer completes.
The request scope covers earlier failures. The provider lease still ends before delivery.

A [new run](https://github.com/resoltico/claimcore/actions/runs/46585532782) rebuilt the
standard image and reran the shipped fault matrix. The three targeted PostgreSQL tests
passed with zero skips, including sequential paged CSV, real pool and relation pressure,
and session drain. The independent published consumer again passed one test with zero skips,
14 groups and 84 JSON replies. Two local Server cases passed with zero skips. They check
same-principal and process-wide CSV admission and retention through actual writer cleanup.

The passing checkout was `59edc38339cea543a797fcf6b470c01a83284928`, with review head
`a8d038fde8c646ffcd622277eeed54073b5e7ff2` and source tree
`595088ffd1cea83c9a3e9565889038ea0d428ece`.

| Matched build input or output | SHA-256 |
| --- | --- |
| Source archive | `961849344db5d65b5c1afe62ced94dca4ffbd8010e947349ee651207aa2ff1be` |
| Pinned Dockerfile | `cd1e72b80fa08d1ae3630f4bc83e2d63abb37f386c4e70bccea0de211adef70e` |
| Standard runtime image | `8430f1a7d75dbf7c7323663062be5d5528452b2ab678f16de4de7b97f0157ca8` |
| Host assembly | `6ec76eb8b2ce925b623e25510b44c924c963e4e151df9e670c29ded8824d90bc` |
| CLI apphost | `f486137ee2b4f0d4c47ee4288826d7e394e8a67ea0c5a2261680a4f53ef75c22` |
| CLI assembly | `a898529eabc27ca6c91f35e11745d108e74f2368df1d5e3bc6f3b468aac5d589` |
| Web index | `3d332d67bcdca80980db810f30a766f0113b9a8b6eb9c6907a84ca76f9b55f4f` |

The repeated fault matrix passed the same controls. The 25 MiB slow upload was accepted
in 14.3 s. Under CSV backpressure, a competing export still returned 429 and the
ordinary API returned 200. The host logged the deadline after 31.537 s of total request
lifetime. The receiver observed truncation with 1,452,650 of 3,408,817 bytes, and the
same slot then delivered a complete retry in 1.431 s. The paused SMTP acknowledgement
held for 2.341 s while the API stayed green. Loss of that acknowledgement was durable
as UNKNOWN and the next sweep made no send. The normal and forced stop, post-restart
lookup, 504 correlation, privacy canaries and hosted Compose teardown all passed again.

The local Docker Engine recovered long enough to remove the earlier named disposable
Compose stack and its synthetic configuration. Its containers, networks and volumes
were verified absent. The focused local PostgreSQL seed fixtures created during this
qualification were also removed.

The [full PostgreSQL rerun](https://github.com/resoltico/claimcore/actions/runs/46585532639/job/142430677507)
passed all 491 discovered cases with zero skips. The published acceptance assertions
also check the definite application 503 and its closed storage-dependency field, and
distinguish the witness admission 503 from an operation lookup result. The final review
changes after the passing field snapshot consist of these test assertions, the direct CSV
capacity regression, this report and removal of the temporary runner files.

The next [regular Server run](https://github.com/resoltico/claimcore/actions/runs/46587546908/job/142437282644)
discovered 167 cases and passed 166, with one cancelled attachment fixture and zero skips.
The fixture polled by taking the same transfer permit as the upload. The revised tests
observe an actual server-side body read before checking concurrent refusals. Both
attachment regressions then passed locally with zero skips. The two updated published
diagnostic and restore cases also passed locally with zero skips.

The next [native acceptance run](https://github.com/resoltico/claimcore/actions/runs/46589134845/job/142444067944)
discovered 52 cases and passed 51 with zero skips. The fresh Compose browser case
reported its restart stage as the only failure. The fixture waited for local readiness
and for discovery from the runner. Web's own issuer observation now has an independent
lifetime, so the browser fixture also waits for the host's identity health before opening
the login flow. Closed restart markers distinguish local readiness, issuer health, login,
and session recovery.
