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

Only an exact acknowledged Succeeded, Failed or Cancelled lifecycle receipt
clears an executed selector. A genuine claim 204 clears only its pending selector.
HTTP errors, lease expiry, registration changes, recovery counts and the
absence of a current job are not settlement acknowledgments. Keep unresolved
state intact. Authenticated expiry recovery can settle server history, but
crash-restart selector acknowledgment remains a separate integration gate.

Polling has bounded cycles, delay and exact claim retries. It returns a fixed
safe reason code when unresolved work remains. A service supervisor may restart
the host using the same private state directory; deleting or editing that state
is not a supported recovery operation. Cancellation stops local work and
cleanup before another attempt can begin. Cleanup failure prevents reuse.

## Evidence and validation boundaries

Scalar approved actions use the existing Windows/Playwright isolation adapters.
File, Screenshot, Table and PowerShell captured-output actions remain closed
until authenticated output staging and Step 241H evidence integration pass.
No metadata receipt alone proves storage IO or evidence materialization.

Local acceptance covers transport bounds, immutable pins, negative authority,
certificate removal/cache behavior, real MSAL certificate request construction,
durable local selectors and signed real-Program API round trips. Synthetic
native executors and intercepted identity endpoints do not establish deployed
Entra connectivity, native service provisioning or production browser/storage
acceptance. Those remain explicit completion/release gates.