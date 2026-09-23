import {
  describe,
  expect,
  it,
} from 'vitest'
import {
  complianceCapabilityLimitationPresentation,
  complianceSourceFailurePresentation,
} from './complianceSourceOperationalPresentation'

describe(
  'Compliance source operational presentation',
  () => {
    it(
      'humanizes optional PIM capability limitations without treating base Entra as failed',
      () => {
        const result =
          complianceCapabilityLimitationPresentation(
            'compliance.entra.pim.license_required',
          )

        expect(result.title).toContain(
          'Privileged Identity Management',
        )
        expect(result.detail).toContain(
          'Base Microsoft Entra directory-role assignments continue to synchronize',
        )
      },
    )

    it(
      'humanizes optional license metadata capability limitations',
      () => {
        const result =
          complianceCapabilityLimitationPresentation(
            'compliance.entra.licenses.metadata_permission_not_configured',
          )

        expect(result.title).toContain(
          'Readable Microsoft license names',
        )
        expect(result.detail).toContain(
          'License assignments remain tracked',
        )
      },
    )

    it(
      'surfaces the safe backend synchronization failure instead of hiding it',
      () => {
        const result =
          complianceSourceFailurePresentation(
            {
              response: {
                data: {
                  code:
                    'compliance.microsoft.connection.not_executable',
                  error:
                    'Configured Microsoft Artimation Connection version is not executable for the Target Organization.',
                },
              },
            },
            true,
          )

        expect(result.code).toBe(
          'compliance.microsoft.connection.not_executable',
        )
        expect(result.message).toContain(
          'current executable version',
        )
        expect(result.message).toContain(
          'Data Sources',
        )
      },
    )

    it(
      'preserves the retained-request fallback when no server problem details are available',
      () => {
        const result =
          complianceSourceFailurePresentation(
            new Error('transport failure'),
            true,
          )

        expect(result.code).toBeNull()
        expect(result.message).toContain(
          'No automatic retry was issued',
        )
      },
    )
  },
)
