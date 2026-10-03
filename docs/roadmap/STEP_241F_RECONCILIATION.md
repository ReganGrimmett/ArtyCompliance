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
