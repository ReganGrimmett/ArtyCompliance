# Governed browser frame targeting

Version-one browser action descriptors remain unchanged. Version two of the
sixteen existing selector actions adds an optional `frameSelector` input. The
Artifact Builder exposes these as “in Frame” palette actions and provides the
scope input in the Step Inspector. Leaving it absent selects the main document.
Clearing it in the inspector removes the property. Frame targeting is not
available for navigation, human authentication, load-state waits or downloads.

A scope must identify exactly one visible iframe. Its actual document origin and
every ancestor must be HTTPS on the execution's immutable approved host policy.
A source attribute, frame name, caller URL or page-wide search cannot supply
that authority. The native action resolves the scope afresh on each invocation;
missing, hidden, detached, ambiguous, foreign and opaque frames fail closed.
Screenshot capture within a frame also requires one unique visible region.
Authentication pages, password fields in frames and authentication popups
cannot become evidence. No workflow-provided JavaScript is executed.

Microsoft browser profile schema two adds the five finite Commercial portal
floated-frame endpoints observed in live Entra acceptance. They are covered by
Microsoft's documented `*.reactblade.portal.azure.net` endpoint family, but ARTY
admits the exact five hosts rather than a wildcard:
https://learn.microsoft.com/en-us/azure/azure-portal/azure-portal-safelist-urls

Schema-one profiles retain their original twelve hosts, fingerprints and
history. A new profile is explicitly validated and published before use; it
does not silently expand a prior Connection version. Future endpoint changes
require another reviewed profile. Directory readiness searches only visible,
admitted Microsoft frames for a unique Tenant ID field containing the exact
server-admitted directory identity. Foreign, duplicate, hidden, unscoped or
wrong-directory proof cannot complete authentication. Credentials and MFA remain
entered directly by the human into Microsoft, never by the workflow or agent.

Native and compiler fixtures verify the framed selector contracts. Production
MFA collection additionally requires the real portal, an approved native
release, genuine human authentication and verified evidence/Assessment
materialization. Diagnostic browser inspection images are not Artifact evidence.
## Bounded context capture

`browser.screenshot@3` adds the literal `contextSelectors` field: one to four
unique selectors separated by newlines, alongside the required primary
`selector`. Each anchor must resolve to exactly one visible element in the
selected admitted frame and lie fully within the current viewport. The native
runner captures their smallest enclosing rectangle as private PNG bytes. No
authored coordinates, JavaScript, DOM text, credentials or screenshot bytes
enter action metadata. `fullPage` must be absent or false. Authentication-screen
protection covers every page and frame and is rechecked immediately before
capture. Versions one and two reject the new field and preserve their original
capture semantics; unknown versions cannot gain this capability.

For the Conditional Access evidence workflow, the primary is the checked MFA
control. Visible Microsoft branding, the exact Require MFA policy heading and
the Grant heading provide context. Any missing/hidden/duplicate/offscreen
anchor fails the capture rather than producing ambiguous or whole-page evidence.