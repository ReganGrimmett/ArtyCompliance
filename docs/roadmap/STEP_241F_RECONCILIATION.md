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

The browser.download catalog remains unavailable for publication until bounded
isolated runtime capture and cleanup are validated. This batch grants no upload
authority and does not claim production download/evidence delivery acceptance.
Next: implement governed capture and binary manifest integration, then reference
images and Visual Recorder contracts.
