import { describe, expect, it } from 'vitest'

import actionsSource
  from './ComplianceOperationsInventoryGovernanceActions.tsx?raw'
import settingsSource
  from './ComplianceOperationsSettingsStructuredEditor.tsx?raw'

describe(
  'Service Account naming convention and confirmation information contract',
  () => {
    it('presents naming-convention rows as approved patterns only', () => {
      expect(settingsSource).toContain('Naming convention deviation')
      expect(settingsSource).toContain('Approved regex pattern')
      expect(settingsSource).toContain('Add approved naming pattern')
      expect(settingsSource).toContain('namingConventionPatterns')
      expect(settingsSource).toContain('Patterns evaluate only the UPN value before @')
      expect(settingsSource).not.toContain('<MenuItem value="Exclude">Exclude</MenuItem>')
    })

    it('uses Governed Exclusions as the sole account-exception authority', () => {
      expect(settingsSource).toContain(
        'Use Governed Exclusions for approved account exceptions.',
      )
      expect(settingsSource).toContain(
        'Pattern-level naming exclusions are no longer supported.',
      )
    })

    it('blocks saving an enabled deviation signal without an approved pattern', () => {
      expect(settingsSource).toContain('STEP240OBR33CR2B2LR1_NAMING_CONVENTION_SAVE_GATE')
      expect(settingsSource).toContain('namingConventionSaveBlocked')
      expect(settingsSource).toContain(
        'Add at least one approved naming-convention pattern before enabling this detection signal.',
      )
    })

    it('keeps confirmation guidance in the information icon inside the action button', () => {
      expect(actionsSource).toContain('STEP240OBR33CR2B2LR1_CONFIRM_INFO_ICON')
      expect(actionsSource).toContain('InfoOutlinedIcon')
      expect(actionsSource).toContain('Service Account confirmation requirements')
      expect(actionsSource).toContain('Complete governance details in the confirmation form.')
      expect(actionsSource).toContain(
        'Complete Purpose, Business Owner, Technical Owner, Associated Application / Service, Review Cadence before confirming this Service Account.',
      )
    })

    it('keeps the separate readiness information box removed', () => {
      expect(actionsSource).toContain('STEP240OBR33CR2B2LR1_CONFIRM_INFO_BOX_REMOVED')
    })

    it('keeps integrated confirmation and stable dialog behavior intact', () => {
      expect(actionsSource).toContain("dialog?.kind === 'service-confirm'")
      expect(actionsSource).toContain('Save and Confirm')
      expect(actionsSource).toContain('confirmComplianceServiceAccount(')
      expect(actionsSource).toContain('serviceDialogDetail')
      expect(actionsSource).toContain('STEP240OBR33CR2A_PINNED_SERVICE_DIALOG')
    })
  },
)
