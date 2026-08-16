import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  artyPermissions,
} from '../auth/permissions'

import {
  assessmentEvidencePath,
} from '../features/evidence/evidenceModel'

describe(
  'assessment evidence route contracts',
  () => {
    it(
      'keeps evidence inside the assessment workspace',
      () => {
        expect(
          assessmentEvidencePath(
            'assessment-123',
          ),
        ).toBe(
          '/assessments/assessment-123/evidence',
        )
      },
    )

    it(
      'uses independent evidence security permissions',
      () => {
        expect(
          artyPermissions.artifactDownload,
        ).toBe(
          'artifact.download',
        )

        expect(
          artyPermissions.artifactReuse,
        ).toBe(
          'artifact.reuse',
        )

        expect(
          artyPermissions
            .artifactGovernanceManage,
        ).toBe(
          'artifact.governance.manage',
        )

        expect(
          artyPermissions
            .artifactRetentionManage,
        ).toBe(
          'artifact.retention.manage',
        )

        expect(
          artyPermissions.artifactFinalize,
        ).toBe(
          'artifact.finalize',
        )
      },
    )
  },
)
