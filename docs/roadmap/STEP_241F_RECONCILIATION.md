# Step 241F Web Runner capability reconciliation

## Bounded interaction and wait batch

The existing Web Runner step enum keeps values 1–8 and adds Scroll Into View,
Clear, Keyboard, Hover, Double Click and Wait for Load State. Both legacy
execution and durable workflow sessions use one Playwright interaction handler.
Selector waits support attached, detached, visible and hidden; page-load waits
support DOMContentLoaded and Load. Timeouts, selector sizes and keyboard keys
are bounded. Arbitrary JavaScript and native OS keyboard execution are unavailable.

The catalog enables five previously planned actions and introduces separate
browser.wait-state and browser.wait-load descriptors. The original browser.wait
version 1 descriptor and its visible-selector behavior remain unchanged.
Publication rejects unknown literal keys/states; runtime revalidates resolved
values. Existing host routing, DNS/public-address policy, WebSocket restrictions,
blocked service workers and disabled downloads remain in place.

Browser sessions now also bind Actor Organization, Recipe definition/version
and Assessment alongside execution, attempt, runner, immutable Target Organization
and host policy. Changed authority rejects before page mutation. Cancellation or
deadline expiry closes the browser context and makes the session ineligible for
reuse, preventing an underlying Playwright command from changing a later action.

Fifty-nine added behavior cases cover typed publication/scheduling, invalid
literal and resolved inputs, both browser execution paths, real Chromium DOM
effects, all wait states, bounded timeout, cancellation/context disposal, and nine
changed session-authority boundaries. Chromium fixtures use synthetic local DOM
content in actual isolated browsers; no external authenticated website is claimed.

Validation: API Artimation 541/541 and Application Artimation 250/250 passed,
including existing network/SSRF/DNS hardening coverage; zero failures or skips.
The solution build passed with zero warnings/errors. No model or schema changes;
the latest tenant and central EF drift checks remain green. git diff --check passed.

## Exact next unfinished capability

Implement bounded table extraction and governed downloads through the existing
runner/evidence contracts. Downloads must require an explicitly admitted
capability, exact target/session/host authority, bounded byte/type/name contracts,
verified hashes and isolated capture cleanup. Do not enable unrestricted browser
downloads or treat browser metadata as upload authority.

Reference-image infrastructure and Visual Recorder backend/runtime contracts
remain unfinished F work. Production orchestration and automatic evidence
delivery remain G/H integration work. Continue F before moving to G.

## Bounded HTML table extraction batch

browser.extract-table now publishes a structured JSON table contract. Both
existing runners use one fixed DOM reader with limits of 1,000 rows, 50 columns,
8,192 characters per cell and 60,000 output bytes; authored limits may be smaller.
Explicit null or omitted optional limits preserve those bounded defaults.
The engine accepts rectangular HTML tables with one optional header row,
retains data when an empty thead exists, and generates column labels when needed.
Merged cells, ragged rows, non-table targets and all overflow reject the capture
without partial output or untrusted cell content in diagnostics.

The browser response is independently checked for exact columns/rows shape,
string cells, declared cardinality, cell size and canonical UTF-8 byte size.
The native result uses the existing governed JSON output contract; it grants no
binary upload or evidence-storage authority. Legacy collection retains the exact
canonical table JSON as a structured output for its existing evidence adapter.

Forty-five added behavior cases cover publication bounds, scoped bound references,
null/default compatibility, independent untrusted-shape rejection, both actual
Chromium paths, Unicode/quotes/multiline cells, headerless tables and overflow.
Validation: Artimation API 573/573 and Application 263/263 passed; no failures
or skips. Solution build passed with zero warnings/errors. No model/schema change
or migration. git diff --check passed.

Next unfinished F batch: governed download admission and isolated bounded file
capture. Reference images and Visual Recorder contracts remain after that.

## Governed download admission batch

Server admission now derives web.download capability only from the exact pinned,
active target Connection Version. The version fingerprint is recomputed from
all normalized version fields before its explicit webDownloads policy is used.
Policies declare enabled status, maximum file bytes and exact MIME/extension
pairs. Missing, disabled, duplicate or malformed policy fails closed.

Authored input contains only selector, declared filename, MIME and maximum bytes.
It cannot select Target Organization, Connection, evidence destination or runner
authority. Admission creates an integrity-checked envelope binding the immutable
Actor/Target, Assessment, Recipe, Artifact and Connection versions, invocation
concurrency token, execution/attempt/runner, host policy and bounded deadline.
Fingerprints provide integrity, not authentication; G/M must authenticate runner
transport and enforce durable receipt/lease replay fences.

Seventy-four new cases cover direct and Provider Actor/Target separation,
cross-target and changed-version failures, metadata tampering, disabled policy,
expanded host/file contracts, replayed identities and altered bound fields.
Validation: API Artimation 627/627 and Application Artimation 283/283 passed;
zero failures/skips. Solution build passed. No model/schema change or migration.
git diff --check passed.

At the admission checkpoint, browser.download remained unavailable until bounded
isolated runtime capture and cleanup are validated. This batch grants no upload
authority and does not claim production download/evidence delivery acceptance.
Next: implement governed capture and binary manifest integration, then reference
images and Visual Recorder contracts.

## Bounded governed download capture batch

Download HTTPS Link File is now an authorable, typed file action with explicit
selector, filename, MIME and maximum-byte inputs. Literal and resolved inputs
reject invalid file contracts; author-controlled target/Connection/header/method/
body/path authority is unavailable. Normal scheduling still fails closed at the
existing binary evidence manifest gate until H integrates that adapter.

The runtime resolves an anchor in the admitted Playwright page and performs a
bounded HTTPS GET. It uses only the applicable cookies from that isolated page
context; no credentials or arbitrary headers are authored or included in results.
Every redirect rechecks HTTPS/default port, host approval, public DNS and cookie
scope. The actual socket connects only to validated public IPs, retaining TLS
hostname/certificate validation. Ambient proxies, automatic redirects, automatic
decompression and client cookie jars are disabled.

Responses must have the admitted MIME and fit the declared byte allowance.
Content-Length and chunked/unknown-length bodies are independently bounded;
the reader consumes at most allowance plus one overflow sentinel. Encoding,
empty bodies, unsafe redirects and partial/oversized captures fail without output.
Browser disk downloads remain disabled. Browser suggested filenames never select
an output path/name. Blob/data/file links and scripted POST exports are unsupported
by this first governed action; it supports approved HTTPS anchor file exports.

Session actions are serialized. A download invocation is consumed once; changed
execution/attempt/target or replay cannot reuse its browser or file. Timeout and
cancellation dispose the context. Native results keep verified capture bytes
separate from durable JSON. The evidence adapter copies and hashes those bytes,
checks admitted identity/name/MIME/size/time, and supplies existing quarantine
payloads without granting storage authority.

Thirty-six new API cases and eighteen publication cases cover actual Chromium
anchor/cookie inspection, controlled HTTP responses, byte/type/encoding/status
failures, redirect scope, DNS rebinding/unavailability, cancellation/deadline,
cross-target session/file reuse, replay and changed hashes/content/time.
API Artimation 663/663 and Application 301/301 passed; no failures or skips.
Solution build passed with 59 existing xUnit analyzer warnings and zero errors.
No model/schema change or migration. git diff --check passed.

The HTTP transport fixture does not claim live external TLS/Entra acceptance.
G/H/M retain authenticated delivery, durable binary materialization and deployed
network/credential acceptance. Next F work: reference-image infrastructure and
Visual Recorder backend/runtime contracts.

## Recorder and reference-image runtime contracts batch

Manual authoring contexts pin actor/user, direct Recipe owner/Target, Recipe
definition/draft token, Connection Version/hash, service/cloud, allowed hosts and
a fifteen-minute deadline. Provider-owned Recipe authoring may record its owner's
context; customer page captures cannot be copied into another owner's library.
These contexts must be issued by authenticated backend admission.

The bounded recorder accepts two hundred catalogued browser actions. It checks
exact event identity/sequence, concurrency, idempotent retries and unchanged
authority. Form fill values are named-variable references only. Governed JSON
secret checks run before storage in the recording state; secret-bearing URL
queries, literal credentials, arbitrary JavaScript/script/download events and
author-controlled tenant fields reject. Stop compiles into the established
Recipe graph/compiler/scheduler, preserving variable references without values.

Reference images are separate manual authoring assets, not compliance evidence.
Immutable version metadata binds owner/Recipe/draft/node/session and captures
exact hash, dimensions, bytes and time. PNG validation checks signature, chunk
CRC/order/type, RGB/RGBA dimensions, bounded decompression, row filters and exact
pixel length. Text/EXIF/unknown metadata, trailing data, malformed and oversized
images reject. Payloads copy verified bytes to preserve ownership.

The Playwright capture keeps a bounded CSS viewport and masks all form controls
and marked sensitive regions. Their contents are also hidden during the capture
to prevent glyph overhang outside the mask; animations/caret are suppressed.
Actual Chromium tests found and repaired two such overhanging pixels. Changing
masked values now produces identical PNG hashes while each capture receives a
distinct immutable image version.

Sixty-six new behavior cases cover ownership/session changes, expiry, replay,
sequence/token conflicts, bounded recording, secret exclusion, existing graph
compilation, image/version integrity, malformed PNGs and actual Chromium masks.
Validation: Artimation API 670/670 and Application 360/360 passed; no failures
or skips. Solution build passed with 61 existing compiler/analyzer warnings and
zero errors. No model/schema change or migration. git diff --check passed.

This is runtime/contract infrastructure. Durable authenticated recorder sessions,
target-owned reference asset storage/admission and draft/publication reference
resolution still require implementation. GUI integration remains K. Next F batch:
complete durable owner-authorized session and reference asset admission before G.

## Durable authenticated recorder admission batch

Owner-authorized Recipe recording endpoints now persist the immutable admitted
context, bounded event receipts, concurrency and terminal graph in the owning
tenant database. Start, append and completion require Automation Edit plus
Validation Test and their permission prerequisites. Historical read requires
Automation View; cancellation remains available with Edit after Test revocation.
Direct owner/user and route/Recipe checks prevent delegated or cross-target
source access. No frontend field supplies actor or tenant authority.

Accepted events recover across process restarts; identical retries retain the
same receipt and do not create duplicate audits. Context and snapshot hashes,
sequence and immutable-prefix checks protect durable history. Expired recordings
display as expired, reject new events and are audited/cancelled before a fresh
admission. Cancellation works after draft changes, revocation or expiry.

Recording writes fence the Recipe and Connection alongside session concurrency.
PostgreSQL tests prove a competing event, Recipe retirement or Connection
revocation rolls back the stale event and its audit. Completing a recording
returns a compiler-validated graph without overwriting the Recipe draft.
Completed graph fingerprints and canonical JSON preserve exact output after
JSONB reload; the initial PostgreSQL formatting failure was repaired and rerun.

Migration 20261004010437_Step241FDurableRecorder adds only the recording table,
restrictive owner-source foreign keys, bounded state/deadline/completion checks,
an active-session unique index and a Recipe recording concurrency token.
Explicit temporary local PostgreSQL acceptance validates constraints, microsecond
round-trips, restart/expiry handling, concurrency rollback and migration down/up.
No production database was changed.

Seventy new cases comprise 53 API admission/permission cases, five explicit
PostgreSQL cases and twelve Application recovery cases. Full API regression
4,150/4,150 and full Application 378/378 passed with zero failures/skips.
Solution build passed with 59 existing test compiler/analyzer warnings and no
errors; the API build retains its two existing nullable warnings. Tenant and
central EF models have no drift. git diff --check passed.

This completes durable recorder admission as a logical F batch. Reference-image
storage/admission and Recipe draft/publication reference resolution remain the
next F objective. Visual Recorder and designer GUI integration remain K; no F
or Step 241 completion is claimed.

## Durable reference images and exact Recipe references — F backend completion

Implementation 4941634928c434962a49495ce498242f5cd2aab9 persists reference-image
admission in the direct Recipe owner/user context, after current recorder,
Recipe, Connection, node and token validation. Raw PNG bodies are bounded before
allocation and independently validated. Metadata pins exact image/session/node,
SHA-256, dimensions/time and the immutable server-resolved storage registration.
Historical storage never redirects through a changed current key; changed or
unavailable registrations fail closed. Signed upload/download authorizations
remain ephemeral and are not persisted in image metadata.

Created/Uploading/Completing/Ready/Aborted states recover across restarts.
Provider receipts verify exact object key, byte count and hash. Abort persists
its fence before remote cleanup, recovers a lost Begin identity and performs
exact-object deletion. Optimistic concurrency rolls back late completion and
its Ready audit. Existing adapter contracts explicitly require atomic idempotent
Begin, no resurrection after Abort, completion fencing and idempotent cleanup;
actual deployed adapter behavior still requires G/M acceptance.

Captures receive a durable ordinal so simultaneous timestamps never choose a
random older image. Recorder completion blocks unfinished uploads and embeds
the latest Ready image per node in its canonical graph without overwriting the
Recipe draft. Draft and publication validate exact owner/Recipe/node/image/hash/
fingerprint and verified state. Immutable published version links and restrictive
foreign keys protect reference history. These assets grant no execution/evidence
or tenant authority and are separate from compliance evidence materialization.

Sixty-seven new cases comprise 54 API cases (including five explicit PostgreSQL
facts) and thirteen Application cases. Full API 4,204/4,204 (Artimation 782) and
Application 391/391 (Artimation 385) passed; no failures/skips. Explicit PostgreSQL
recorder 5/5 plus image 5/5 passed. Acceptance covers equal-timestamp replacement,
JSONB/draft/publication restart recovery, ownership/storage/hash failures, lost
responses after provider success, late Begin/Complete after Abort, competing
finalization, database constraints and local migration down/up. Test-only SQL
literal/JSONB baseline failures were repaired and freshly compiled/rerun.

Migration 20261004021125_Step241FReferenceImageAssets adds only the two asset/link
tables, bounded state/deadline constraints and exact-request/capture/object
uniqueness. Solution build passed with the two existing API nullable warnings
and 59 existing test compiler/analyzer warnings. Both EF models have no drift;
git diff --check passed. Temporary local databases were removed; no production
migration was applied.

All F capability infrastructure is now implemented and validated: bounded
interactions, additional waits, table extraction, governed download admission/
capture, retained network/session hardening, recorder contracts, masked image
contracts, durable recorder admission, image storage/admission and exact Recipe
reference binding. F backend infrastructure is COMPLETE. Continue Step 241G.
K retains Visual Recorder/designer integration; G/H/M retain authenticated runner
transport, automatic binary evidence delivery and deployed storage/identity/
network acceptance. Step 241 overall is not complete.
