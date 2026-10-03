# Step 241E reconciliation — 3 October 2026

Baseline: feature/tenant-foundation at eb3bbad96ff1b4b70676b3eb58764a00fb02ecbf,
matching safety/codex-governance-ready-20261003. Initial working tree was clean;
all five safety tags were present. No completed architecture discovery was repeated.

## Required capability and current evidence

| Requirement | Authoritative implementation / tests | Remaining acceptance |
| --- | --- | --- |
| Script Library and draft/version lifecycle | ArtimationScriptEndpoints, ArtimationScriptTenantService; ScriptTenantServiceTests and ScriptEndpointContractTests | Library GUI belongs to Step 241K. |
| Validation and publication | ArtimationScriptRules; validation/test snapshots and PublishAsync; ScriptRulesTests and ScriptTenantServiceTests | Exercise the real runner result through publication in the CSV integration scenario. |
| Immutable versions and content hash | ArtimationScriptContentProtector, TenantDbContext.ArtimationScriptHistory, published source resolver; persistence/content/runtime-source tests | Preserve exact version references through end-to-end evidence acceptance. |
| Parameters and output definitions | ArtimationScriptContracts, ArtimationPowerShellActionBindingRules; binding and rules tests | Entra CSV scenario across the complete runtime path. |
| Governed Windows execution | SafeWindowsRunner, GovernedPowerShellSandbox, WindowsWorkflowActionAdapter; execution, sandbox and adapter tests | Production worker transport is explicitly deferred to Step 241G by the script-test service. |
| Isolated workspace | WindowsProcessJob, sandbox, production identity/firewall/destination guards; sandbox/isolation tests | Deployed production isolation acceptance remains a Step 241M gate. Test-only permissive guards are not production isolation evidence. |
| Cancellation and timeout | Durable test-run queue/cancel/recovery and runner process cancellation | Reconciliation found missing completion lease/deadline checks and unbounded heartbeat renewal; repaired in the lease-authority batch. |
| Output manifest | Sandbox output capture and hash; typed test-manifest validation | Review retained metadata for unexpected fields and add full CSV byte-integrity acceptance. |
| Safe logging | Sandbox stream redaction and bounded diagnostics; secret resolver/runtime binder tests | Validate that untrusted runner metadata cannot persist script content or secret material. |
| Entra Users CSV end-to-end | Existing isolated tests use Entra_Users.csv, synthetic manifests, and separate binder/runner/materialization fixtures | NOT COMPLETE: no single test yet demonstrates the entire collection-to-evidence chain, and no live authorized Entra collection is claimed. |

The remaining work is not a replacement subsystem. Reuse the existing script
lifecycle, runner, tenant dispatcher, evidence materialization and authority rules.
Internal claim/heartbeat/complete methods must remain inaccessible to ordinary
authoring clients until the runner-authenticated transport is implemented.

## First coherent batch: test-run lease authority

Completion and heartbeat must require a live tenant lease, an unelapsed execution
deadline, current runner eligibility and the originally admitted runner build.
Completion also verifies the exact active central capacity reservation.
Heartbeat renewal cannot exceed the pinned test timeout.

Negative coverage includes missing/expired lease, missing/expired start deadline,
released/expired/cross-target capacity, disabled/stale/wrong-cloud/wrong-protocol
runner, changed build, wrong-target requests, stale-token replay and post-recovery
completion. Valid completion and cancellation behavior remain covered.

Validation totals and the committed checkpoint are recorded in ROADMAP_STATE.md.
No model change or migration is required for this batch.

## Next unfinished objective

Close output-manifest retention and CSV integration gaps, then reconcile E
acceptance again. Runner-authenticated transport/worker deployment remains owned
by Step 241G; production isolation and live deployment acceptance remain release
gates. Step 241E and Step 241 overall remain IN PROGRESS.
