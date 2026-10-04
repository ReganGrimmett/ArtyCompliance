# Artimation in the Operating Calendar

The existing Calendar workspace reads persisted operating activities from
`GET /api/organizations/{organizationId}/calendar/workspace` and governed
collection metadata from `GET /api/organizations/{organizationId}/calendar/artimation`.
No Calendar row, reminder, execution or external synchronization is created by
these views. The routed workspace and enterprise workspace use the same data.

All reads require the current server Target and Calendar.View. Artimation reads
also require Automation.View. Assessment scope and Assessment.View filter records
before paging or counts. Job identity/state requires Runs.View; fixed diagnostic
codes require Runs.ViewDiagnostics. Private variables, script content, credential
references, storage locations, raw audits and exception bodies are not returned.

Both routes accept a half-open UTC range (`fromUtc`, `toUtc`) of at most90 days
and pages of1..100. The workspace route supplies actual filtered totals and
chronological pages. Artimation accepts one exact kind:

- Planned: current active recurrence previews, grouped in stable schedule order.
  Paused/retired and exhausted series supply no future plans. Preview does not
  promise admission, permission, publication, capacity or runner availability.
- Occurrences: actual immutable queued or skipped decisions, including exact
  coalesced/missed range bounds. A range never implies a fabricated skipped count.
  Historical versions remain visible when authorized after pause/retirement.
  Full committed occurrence/run seals are reconstructed before returning history.
- Observations: immutable system scheduling outcomes, distinct from an occurrence
  or runner completion. Blocked authorizer/publication, unavailable or uncertain
  outcomes retain their actual bounded next attempt where present.

Artimation continuations are opaque read-only positions bound to the current
User, Target, assessment, range and kind. Every page rechecks current scope;
continuations grant no authority. Series inspection and expansion are bounded;
an empty planned page can still carry a continuation to the next visible series.
Responses use no-store. Views represent current persisted state, not a frozen
snapshot across publication changes; first-page refresh reselects current intent.

The workspace aborts old reads and hides prior-context rows synchronously when
the organization, grant, permissions, range or view changes. Late responses
cannot reveal another Target. It shows actual page rows, loading/error/empty
states and server continuations. All dates are displayed explicitly in UTC.

Targeted acceptance covers scoped read permissions and counts, range and cursor
validation, immutable history after pause/creator revocation, actual PostgreSQL
keyset/JSONB/read-only behavior, canonical transport and Chromium stale-response,
permission, paging, retry and containment behavior. Full Step241G/M regression
and release acceptance remain separate gates. No schema migration is required.
