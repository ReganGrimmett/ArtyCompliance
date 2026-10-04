# Step 182 — BYOS / Self-Hosted Baseline

## Authority

The Step 181 OrganizationAuthorityState remains the only authority selector.

A storage binding is configuration. It is not authority.

A storage binding becomes authoritative only when it is referenced by the current OrganizationDataInstance selected by OrganizationAuthorityState.

Changing an authoritative storage destination therefore requires an explicit Step 181 authority transition to a validated target data-instance configuration. There is no independent "make storage authoritative" flag.

## Hosted

Legacy Arty-hosted Organizations continue to bootstrap the `default` hosted storage binding.

The default provider remains fail-closed until an actual hosted storage backend is configured by deployment infrastructure.

## BYOS

BYOS storage is registered under the Target Organization.

Configuration contains:
- a stable binding key;
- binding type;
- provider kind;
- HTTPS adapter endpoint;
- secret reference only;
- exact permitted object-storage hosts;
- Organization root prefix;
- lifecycle and concurrency state.

Raw credentials are never persisted.

The RemoteAdapter protocol returns narrowly scoped direct object-store upload/download authorizations. Returned object destinations must use HTTPS and an exact host in the binding allowlist. The adapter cannot return Authorization, Cookie, Host, or equivalent sensitive headers for forwarding.

## Self-hosted

The same API, domain model, tenant resolver, artifact lifecycle, quarantine workflow, evidence provenance, authorization, and authority state machine are retained.

Self-hosted databases may use independent database connection credentials through `secretref:` indirection.

The secret value must resolve to a PostgreSQL connection string whose registered host and database match the authoritative OrganizationDataInstance. Mismatch fails closed.

Self-hosting does not permit cross-tenant fallback, user-selected connection strings, multi-master database writes, raw secret persistence, or weaker Artifact/Evidence lifecycle rules.

## Storage adapter protocol

Protocol version:

`arty-storage-v1`

Required operations:

- `GET v1/health`
- `POST v1/sessions/begin`
- `POST v1/sessions/authorize-part`
- `POST v1/sessions/complete`
- `POST v1/sessions/abort`
- `POST v1/downloads/authorize`
- `POST v1/objects/delete`

Session begin must be idempotent for an exact organization, upload ID, object key, byte count and hash. An aborted session must never be reopened by a repeated begin. Abort must be idempotent, including sessions with no uploaded parts, and atomically fence in-flight completion from committing new bytes. Begin must reject changes to the exact request and retain aborted identity across retries. An aborted reference-image admission also invokes exact-object deletion to clean up any object completed before its local receipt was saved. These guarantees allow durable admission to recover lost responses and clean up an upload that was aborted while begin was in flight.

The adapter endpoint itself must be explicitly allowed by deployment configuration using:

`Arty:Deployment:AllowedStorageAdapterHosts`

Adapter authentication is resolved from the binding secret reference just in time.

The adapter credential is sent only to the configured adapter endpoint. It is never forwarded to the direct object-storage URI returned by the adapter.

## Deferred deployment automation

Step 182 establishes runtime and governance contracts only.

It does not:
- automatically create Azure subscriptions, storage accounts, buckets, databases, private endpoints, DNS zones, identities, secrets, or infrastructure;
- implement commercial entitlement/licensing;
- automatically deploy self-hosted Arty.

Those deployment-automation concerns remain deferred to Step 190 after Step 188 UAT and explicit product approval.