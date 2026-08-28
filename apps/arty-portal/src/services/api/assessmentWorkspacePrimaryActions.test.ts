import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  normalizeAssessmentWorkspaceActions,
} from './assessmentWorkspace'

describe(
  'assessment workspace primary actions',
  () => {
    it(
      'fails closed when action availability is absent',
      () => {
        expect(
          normalizeAssessmentWorkspaceActions(
            undefined,
          ),
        ).toEqual({
          canStartAssessment:
            false,
          canSendToQa:
            false,
          canCloseAssessment:
            false,
        })
      },
    )

    it(
      'preserves server-authoritative action availability',
      () => {
        expect(
          normalizeAssessmentWorkspaceActions({
            canStartAssessment:
              true,
            canSendToQa:
              false,
            canCloseAssessment:
              true,
          }),
        ).toEqual({
          canStartAssessment:
            true,
          canSendToQa:
            false,
          canCloseAssessment:
            true,
        })
      },
    )
  },
)