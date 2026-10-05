# Governed runner release update

The existing Runners infrastructure panel provides Check runner release, Review runner update, Update idle runner and Test configuration. This implementation supports the explicitly enabled Windows development-host deployment profile. Production and other host profiles continue to require their approved deployment procedure.

The administrator installs approved native packages in the server's `Arty:ArtimationInfrastructure:ReleaseBundleDirectory`, with Web and Windows subdirectories. Each package must remain unchanged after review. The server fingerprints every package file and derives the release version/build; the GUI cannot supply executable paths, scripts, directory authority, credentials or target identities. Original packages remain intact in BundleDirectory.

Updates require direct Target membership, Runner administration and Deployment management. Readiness additionally requires Deployment viewing. The existing deployment must be Active and include the selected runner. The update preserves its enrolled identity, certificate, API profile, Target, polling state and immutable historical receipts; no identity provisioning or IAM change occurs.

The registration row lock also fences production, authoring and recording capacity acquisition. Every unreleased lease blocks an update, including expired leases. The local selector process lock must be exclusive and every selector must be Idle. Operating or unresolved runners are refused; the update does not terminate native work, clear selectors or restart claims. Interrupted pending work must settle through the original authenticated recovery path first.

A private durable release journal retains old/new configuration and enrollment receipts before any mutation. Recovery reconciles only the two distinct approved builds against the persisted registration. It preserves selector revision/history and fails closed on unknown configuration, package, identity or registration changes. The original journal is archived after settlement. Normal deployment resume also refuses an unresolved release journal and retains existing capability opt-ins.

Installation is not runtime health. The persisted deployment reports verification required until Test configuration proves fresh authenticated heartbeats for its deployed runners and the selected managed-storage transfer. That requirement survives portal reload. Microsoft human sign-in and actual evidence/Assessment acceptance remain separate collection gates.

When promoting a new immutable candidate directory, the operator can list exact
prior package roots in `RetainedReleaseBundleDirectories`. Existing installed
receipts remain readable only at those approved workload paths and only while
their complete manifest fingerprints match. The current candidate does not
replace files underneath a running process. Retained roots are server
configuration, never supplied by the GUI or a deployment request. Unlisted,
relative, traversal and mismatched workload paths fail closed. Keep a retained
root until its installed runners have been explicitly updated and verified.