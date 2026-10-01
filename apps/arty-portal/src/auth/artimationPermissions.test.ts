import {
  describe,
  expect,
  test,
} from 'vitest'

import {
  artyPermissions,
  hasPermission,
} from './permissions'

const artimationPermissions = [
  artyPermissions.artimationAutomationView,
  artyPermissions.artimationAutomationEdit,
  artyPermissions.artimationAutomationPublish,
  artyPermissions.artimationAutomationActivate,
  artyPermissions.artimationAutomationDeactivate,
  artyPermissions.artimationScriptView,
  artyPermissions.artimationScriptEdit,
  artyPermissions.artimationScriptExecute,
  artyPermissions.artimationValidationManage,
  artyPermissions.artimationValidationTest,
  artyPermissions.artimationScheduleManage,
  artyPermissions.artimationSchedulePause,
  artyPermissions.artimationScheduleResume,
  artyPermissions.artimationCollect,
  artyPermissions.artimationBulkCollect,
  artyPermissions.artimationRunsView,
  artyPermissions.artimationRunsDiagnosticsView,
  artyPermissions.artimationRunsCancel,
  artyPermissions.artimationRunsRetry,
  artyPermissions.artimationRunsRerun,
  artyPermissions.artimationEvidenceView,
  artyPermissions.artimationEvidenceDownload,
  artyPermissions.artimationAuditView,
  artyPermissions.artimationAuditExport,
  artyPermissions.artimationRunnerAdmin,
] as const

describe(
  'Artimation granular permission contract',
  () => {
    test(
      'publishes the exact 25 canonical permission keys',
      () => {
        expect(
          artimationPermissions,
        ).toHaveLength(25)

        expect(
          new Set(
            artimationPermissions,
          ).size,
        ).toBe(25)

        expect(
          artimationPermissions,
        ).toEqual(
          expect.arrayContaining(
            [
              'artimation.automation.view',
              'artimation.automation.edit',
              'artimation.automation.publish',
              'artimation.automation.activate',
              'artimation.automation.deactivate',
              'artimation.script.view',
              'artimation.script.edit',
              'artimation.script.execute',
              'artimation.validation.manage',
              'artimation.validation.test',
              'artimation.schedule.manage',
              'artimation.schedule.pause',
              'artimation.schedule.resume',
              'artimation.collect',
              'artimation.collect.bulk',
              'artimation.runs.view',
              'artimation.runs.diagnostics.view',
              'artimation.runs.cancel',
              'artimation.runs.retry',
              'artimation.runs.rerun',
              'artimation.evidence.view',
              'artimation.evidence.download',
              'artimation.audit.view',
              'artimation.audit.export',
              'artimation.runner.admin',
            ],
          ),
        )
      },
    )

    test(
      'keeps independent action permissions independent',
      () => {
        const granted = [
          artyPermissions
            .artimationRunsView,
        ]

        expect(
          hasPermission(
            granted,
            artyPermissions
              .artimationRunsView,
          ),
        ).toBe(true)

        expect(
          hasPermission(
            granted,
            artyPermissions
              .artimationRunsCancel,
          ),
        ).toBe(false)

        expect(
          hasPermission(
            granted,
            artyPermissions
              .artimationRunsRetry,
          ),
        ).toBe(false)
      },
    )

    test(
      'fails closed for wildcard and case-mismatched Artimation grants',
      () => {
        expect(
          hasPermission(
            [
              'artimation.*',
              'ARTIMATION.RUNS.VIEW',
            ],
            artyPermissions
              .artimationRunsView,
          ),
        ).toBe(false)
      },
    )
  },
)