# Native Artimation runner host

The Windows and Web runner projects are executable hosts using the existing
Artimation workload API, dispatcher, journal and isolated native adapters.
Each process executes one attempt at a time across its configured Target list.
The API remains authoritative for Actor/Target permissions, workload enrollment,
source approval, runner eligibility, capacity and immutable execution versions.

## Local configuration

Run either built executable with `--config <local configuration file>`.
`--help` displays usage without requiring authentication.
The configuration has three objects: `host`, `certificate` and `polling`.
Use the public property names of `ArtimationRunnerHostOptions`,
`ArtimationRunnerCertificateOptions` and `ArtimationRunnerPollingOptions`.

Required host values are the fixed HTTPS API root, approved runner instance ID,
runner type, application informational version, lowercase entry assembly SHA256,
and the explicit Target Organization ID list. Windows also requires its
configured Target Machine ID; Web must omit it. Server registration and every
claim must match the configured version, hash, protocol and runner identity.
Entry assembly verification is deployment consistency checking; it does not
attest the complete dependency bundle or replace deployment approval.

Certificate configuration selects an existing Entra application and tenant,
resource URI, authority host, Windows My-store location, uppercase SHA1
thumbprint and lowercase SHA256 of the exact certificate DER bytes.
Supported authority hosts are `login.microsoftonline.com` and
`login.microsoftonline.us`. The API independently enforces the approved
workload profile, sovereign-cloud capability, issuer, audience and application
claims. Authority-host selection cannot grant cross-cloud or Target access.
The provider appends `/.default` to the configured resource URI.

The certificate must already exist with an accessible RSA private key of at
least 2048 bits and current validity. The provider opens the store read-only and
checks the exact certificate, private-key access and validity before and after
token acquisition, including MSAL app-cache hits. Tokens remain in memory.
Credential installation, Entra provisioning, application roles, enrollment,
service identity and production deployment require their established approval
procedures. The host performs none of those changes.

`polling.stateDirectory` must be an existing private ordinary directory.
On Windows its owner and allowed access entries must be restricted to the
current identity, Local System or Administrators. Reparse points are rejected.
The host acquires an exclusive process lock and writes durable initialization
before accepting an initial Idle state. A previously initialized directory
with missing, invalid or incompatible state fails closed.

## Execution and restart behavior

Each Target retains an independent request selector. Pending claim UUIDs are
persisted before the first request and reused after lost claim acknowledgments.
Configuration, build, certificate or Target-list changes cannot migrate or erase
unresolved state. At most one native executor is active in the process.

Before Start, action delivery or native execution, the original attempt is
persisted as `NativeMayHaveBegun`. This state contains public selector IDs and a
one-way lease fingerprint, never raw lease/bearer tokens, action inputs, Script
content, private results or evidence bytes. Restart never executes that attempt
again. Loss of an observation acknowledgment during a live process resends the
same completed result; it does not repeat native execution.

An exact acknowledged Succeeded, Failed or Cancelled lifecycle receipt clears
its executed selector. After restart, the host authenticates its current approved
workload, requests server expiry recovery, then reads a separate settlement proof
for the original request. Only an exact match of Target, request, job, attempt,
execution, runner and frozen lease fingerprint permits an atomic local acknowledgment.
The server verifies immutable execution metadata and a private committed settlement
marker; no action, output, source secret or lease token is delivered by this read.

The original attempt may be Succeeded, Failed, Cancelled, TimedOut, LeaseLost or
ReviewPending. ReviewPending acknowledges only the ended native handoff, never a
human decision or continuation. A later attempt does not erase the original expired
attempt proof. Original Actor or source revocation does not prevent read-only cleanup;
current workload, registry, identity-provider, Target and relationship authority still
apply. Reenrollment and changed builds cannot inherit an old selector.

A genuine claim 204 clears only its pending selector. HTTP errors, lease expiry,
registration changes, recovery counts and an absent or active request never clear
NativeMayHaveBegun. The acknowledgment cycle never replays old native work or
requests a new claim for that Target. A failed durable write stops the host.

Polling has bounded cycles, delay and exact claim retries. It returns a fixed
safe reason code when unresolved work remains. A service supervisor may restart
the host using the same private state directory; deleting or editing that state
is not a supported recovery operation. Cancellation stops local work and
cleanup before another attempt can begin. Cleanup failure prevents reuse.

## Evidence and validation boundaries

Scalar approved actions use the existing Windows/Playwright isolation adapters.
Production File, Screenshot, Table and PowerShell outputs use authenticated
Target-owned output-stage receipts and the validated Step 241H evidence pipeline.
No metadata receipt alone proves storage IO or evidence materialization.

Local acceptance covers transport bounds, immutable pins, negative authority,
certificate removal/cache behavior, real MSAL certificate request construction,
durable local selectors and signed real-Program API round trips. Synthetic
native executors and intercepted identity endpoints do not establish deployed
Entra connectivity, native service provisioning or production browser/storage
acceptance. Those remain explicit completion/release gates.

## Operational acceptance surface

The signed Program acceptance suite connects the real HTTP transport, immutable
original workload claim and server settlement journal to a reopened private
selector file. It covers legacy and versioned sources, successful and failed
settlements, source retirement after settlement, active unresolved attempts and
workload revocation. Restart never invokes native work or claims another request
for that Target in the acknowledgment cycle. Only an exact server settlement
proof clears the corresponding selector; denial or an active attempt preserves
its bytes and original request. The test's native OS executor is synthetic.

Supported Microsoft cloud routing reuses the Step 240 profiles:

| Profile | Entra authority | Microsoft Graph | Acceptance boundary |
| --- | --- | --- | --- |
| Commercial | login.microsoftonline.com | graph.microsoft.com | Supported profile and approved resource scopes |
| GCC | login.microsoftonline.com | graph.microsoft.com | Distinct capability profile; do not treat as GCC High |
| GCC High | login.microsoftonline.us | graph.microsoft.us | Government authority and matching approved resource scopes |

Connection configuration validation reports `ConnectivityNotTested`. Source
validation checks current approved identity, owner, capability and immutable
configuration authority; it does not imply a successful remote provider probe.
A runner's own API resource is configured independently of Graph. Real MSAL
certificate assertion tests intercept public and government identity endpoints
and verify signature, audience and resource scope. Unsupported cloud/capability
combinations fail closed. These local results do not establish deployed cloud
connectivity or authorize provisioning identities, credentials or services.

## Isolated Recipe authoring tests

After an explicit production claim returns 204, the same authenticated host polls
its separate Recipe authoring-test queue. Test leases pin the saved draft snapshot,
original request, execution, attempt, runner, machine and original deadline. They
do not create a published Recipe version, production job or evidence binding.

The private local selector records the test purpose and snapshot IDs before any
native admission or execution. An interrupted admission is not retried. Exact
observation and completion delivery may retry; native effects do not. A restarted
host reads only the original authenticated settlement proof until the selector is
acknowledged. Expiry and cancellation cannot infer successful execution.

Each test uses a fresh native browser or Windows executor and the existing governed
action contracts. Captured outputs carry separate private test seals tied to their
snapshot and invocation. They cannot substitute for production storage-stage
receipts, and production receipts cannot substitute for test captures. Binary bytes
are verified locally and cleared after delivery; the test journal retains bounded
capture metadata, without materializing compliance evidence. Local wire tests do
not establish deployed Entra, browser or storage acceptance.
## Live manual Recipe recording

When both production and Recipe test queues return no work, enrolled Web hosts
poll a separate live recording queue. A direct owner explicitly opts an empty,
saved-draft recording session into live mode. The original owner, Connection
version/source, draft, workload binding, runner, machine and 15-minute deadline
remain fenced. Live recording has no production Job, published Version or
evidence authority.

A session claim is immutable and is never reassigned. A fresh host after a crash
cannot resume its browser or replay recorded history. Exact claim replay is
marked and cannot start another native browser. Commands are durably admitted
before browser interaction. An uncertain admission stays Executing; the owner
must cancel and start a fresh recording. Only exact observed-result delivery may
retry. Each native action also monitors current owner/source/workload authority;
revocation or cancellation closes the isolated page.

The existing governed action catalog and approved-host/DNS/WebSocket boundaries
apply. Popups and downloads cannot create another uncontrolled browser surface.
Fill actions record named variable references only. Temporary non-secret form
values are protected separately and removed on settlement or cancellation;
password and marked-sensitive fields are rejected. Masked PNG previews are
protected, original-owner authoring assets, never compliance evidence. Only the
latest settled frame is retained, and frames are not released after the original
session deadline or a terminal transition. Existing immutable reference-image
upload/version binding remains a separate deliberate authoring operation.

Local signed HTTP, Chromium and PostgreSQL validation does not provision or
substitute for deployed Entra/runner acceptance in the final release gate.