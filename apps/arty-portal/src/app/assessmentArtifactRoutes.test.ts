import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  artyPermissions,
} from '../auth/permissions'

describe(
  'assessment and artifact portal contracts',
  () => {
    it(
      'exposes assessment execution permissions',
      () => {
        expect(
          artyPermissions
            .assessmentExecutionView,
        ).toBe(
          'assessment.execution.view',
        )

        expect(
          artyPermissions
            .assessmentExecutionEdit,
        ).toBe(
          'assessment.execution.edit',
        )

        expect(
          artyPermissions
            .assessmentExecutionDetermine,
        ).toBe(
          'assessment.execution.determine',
        )
      },
    )

    it(
      'keeps artifact permissions canonical',
      () => {
        expect(
          artyPermissions.artifactView,
        ).toBe('artifact.view')

        expect(
          artyPermissions.artifactUpload,
        ).toBe('artifact.upload')

        expect(
          artyPermissions.artifactReview,
        ).toBe('artifact.review')

        expect(
          artyPermissions.artifactApprove,
        ).toBe('artifact.approve')
      },
    )
  },
)