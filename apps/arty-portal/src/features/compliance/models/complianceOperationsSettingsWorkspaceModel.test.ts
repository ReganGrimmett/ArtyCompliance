import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  complianceSettingsConfigurationSummary,
  complianceSettingsSectionDefinition,
  complianceSettingsSectionDefinitions,
  complianceSettingsSectionKeys,
} from './complianceOperationsSettingsWorkspaceModel'

describe(
  'Compliance Operations settings workspace model',
  () => {
    it(
      'contains exactly the twelve canonical sections',
      () => {
        expect(
          complianceSettingsSectionKeys,
        ).toHaveLength(
          12,
        )

        expect(
          complianceSettingsSectionDefinitions,
        ).toHaveLength(
          12,
        )
      },
    )

    it(
      'preserves canonical section order',
      () => {
        expect(
          complianceSettingsSectionKeys,
        ).toEqual([
          'responsibilities',
          'review-schedules',
          'review-templates',
          'alert-rules',
          'device-coverage-rules',
          'inactivity-rules',
          'privilege-catalog',
          'service-account-rules',
          'software-rules',
          'escalations',
          'assessment-integration',
          'data-sources',
        ])
      },
    )

    it(
      'gives every section distinct view and manage authority',
      () => {
        for (
          const definition
          of complianceSettingsSectionDefinitions
        ) {
          expect(
            definition.viewPermission,
          ).not.toBe(
            definition.managePermission,
          )

          expect(
            definition.viewPermission,
          ).toContain(
            '.view',
          )

          expect(
            definition.managePermission,
          ).toContain(
            '.manage',
          )
        }
      },
    )

    it(
      'rejects unknown section keys',
      () => {
        expect(
          complianceSettingsSectionDefinition(
            'not-a-section',
          ),
        ).toBeNull()
      },
    )

    it(
      'summarizes schedules without exposing their identifiers',
      () => {
        const summary =
          complianceSettingsConfigurationSummary(
            'review-schedules',
            {
              schedules: [
                {
                  id:
                    'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
                  isEnabled:
                    true,
                },
                {
                  id:
                    'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb',
                  isEnabled:
                    false,
                },
              ],
            },
          )

        expect(
          summary,
        ).toEqual([
          {
            label:
              'Schedules',
            value:
              '2',
          },
          {
            label:
              'Enabled',
            value:
              '1',
          },
        ])

        expect(
          JSON.stringify(
            summary,
          ),
        ).not.toContain(
          'aaaaaaaa',
        )
      },
    )

    it(
      'summarizes inactivity policy without raw exclusions',
      () => {
        const summary =
          complianceSettingsConfigurationSummary(
            'inactivity-rules',
            {
              userInactiveDays:
                45,
              deviceInactiveDays:
                30,
              requireReview:
                true,
              excludedCanonicalUserIds: [
                'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
              ],
            },
          )

        expect(
          summary,
        ).toContainEqual({
          label:
            'User inactivity',
          value:
            '45 days',
        })

        expect(
          JSON.stringify(
            summary,
          ),
        ).not.toContain(
          'aaaaaaaa',
        )
      },
    )

    it(
      'summarizes software governance booleans',
      () => {
        expect(
          complianceSettingsConfigurationSummary(
            'software-rules',
            {
              reviewNewProducts:
                true,
              versionLevelApprovalEnabled:
                false,
              allowExceptions:
                true,
            },
          ),
        ).toEqual([
          {
            label:
              'Review new products',
            value:
              'Enabled',
          },
          {
            label:
              'Version-level approval',
            value:
              'Disabled',
          },
          {
            label:
              'Exceptions',
            value:
              'Enabled',
          },
        ])
      },
    )

    it(
      'summarizes data sources without connector identities',
      () => {
        const summary =
          complianceSettingsConfigurationSummary(
            'data-sources',
            {
              sources: [
                {
                  sourceKey:
                    'Intune',
                  isVisible:
                    true,
                  connectionId:
                    'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
                },
                {
                  sourceKey:
                    'Defender',
                  isVisible:
                    false,
                },
              ],
            },
          )

        expect(
          summary,
        ).toEqual([
          {
            label:
              'Sources',
            value:
              '2',
          },
          {
            label:
              'Visible',
            value:
              '1',
          },
        ])

        expect(
          JSON.stringify(
            summary,
          ),
        ).not.toContain(
          'connectionId',
        )
      },
    )
  },
)