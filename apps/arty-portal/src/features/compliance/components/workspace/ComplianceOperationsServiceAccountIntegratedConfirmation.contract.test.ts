import { describe, expect, it } from 'vitest'
import actions from './ComplianceOperationsInventoryGovernanceActions.tsx?raw'
import api from '../../../../services/api/complianceOperationsInventoryGovernance.ts?raw'
import policyEditor from './ComplianceOperationsServiceAccountReviewPolicyEditor.tsx?raw'

describe('Service Account integrated confirmation boundary', () => {
  it('opens confirmation independently of persisted metadata readiness', () => {
    expect(actions).toContain("mode={dialog.kind === 'service-confirm' ? 'confirm' : 'edit'}")
    expect(actions).toContain('disabled={busy || !capabilities.canServiceAccountsGovern}')
    expect(actions).not.toContain('busy ||\n                  !serviceSnapshot\n                    ?.confirmationReady')
  })
  it('validates required fields inside the confirmation form', () => {
    expect(actions).toContain('<form onSubmit={submit} noValidate>')
    expect(actions).toContain('serviceAccountGovernanceFormErrors(form, policy, confirming)')
    expect(actions).toContain('Complete the highlighted fields before submitting.')
    expect(actions).toContain('Save and Confirm')
  })
  it('keeps dialog lifetime and the original concurrency authority pinned', () => {
    expect(actions).toContain('STEP240OBR33CR2A_PINNED_SERVICE_DIALOG')
    expect(actions).toContain('detail={serviceDialogDetail}')
    expect(actions).toContain('expectedConcurrencyToken: serviceSnapshot.concurrencyToken')
    expect(actions).toContain('mutationError={feedback?.severity')
  })
  it('uses one confirmation payload rather than two mutation requests', () => {
    const start = actions.indexOf('  const saveServiceGovernance =')
    const end = actions.indexOf('  const excludeServiceAccount =', start)
    const save = actions.slice(start, end)
    expect(save).toContain('confirmComplianceServiceAccount(')
    expect(save).toContain('governance,')
    expect(save).not.toContain('await governComplianceServiceAccount')
    expect(api).toContain('await authorizeMutation(readScope, P.serviceAccountsGovern, signal)')
  })
  it('previews dates on the server and cancels stale responses', () => {
    expect(actions).toContain('previewComplianceServiceAccountReviewSchedule(')
    expect(actions).toContain('active && !controller.signal.aborted')
    expect(actions).toContain('previewState?.key === previewKey')
    expect(actions).toContain("slotProps={{ input: { readOnly: true } }}")
    expect(api).toContain('/review-schedule-preview')
  })
  it('keeps anchor, historical expiry, and governance expiry distinct', () => {
    expect(actions).toContain('Review Start Date (UTC)')
    expect(actions).toContain('Legacy expiration / review date:')
    expect(actions).toContain('expirationOrReviewDateUtc: null')
    expect(actions).toContain('nextReviewAtUtc: null')
    expect(policyEditor).toContain('Governance expiration period')
    expect(policyEditor).toContain('does not expire Microsoft credentials or disable accounts')
  })
})
