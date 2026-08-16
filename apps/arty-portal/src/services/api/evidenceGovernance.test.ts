import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  assessmentEvidenceBase,
  artifactVersionEvidenceBase,
} from './evidence'

describe(
  'evidence governance API routes',
  () => {
    const organizationId =
      '11111111-1111-1111-1111-111111111111'

    const assessmentId =
      '22222222-2222-2222-2222-222222222222'

    const artifactId =
      '33333333-3333-3333-3333-333333333333'

    const versionId =
      '44444444-4444-4444-4444-444444444444'

    it(
      'keeps reuse candidates inside the target assessment evidence route',
      () => {
        expect(
          `${assessmentEvidenceBase(
            organizationId,
            assessmentId,
          )}/reuse-candidates`,
        ).toContain(
          `/organizations/${organizationId}/assessments/${assessmentId}/evidence/reuse-candidates`,
        )
      },
    )

    it(
      'keeps reuse mutation inside the target assessment evidence route',
      () => {
        expect(
          `${assessmentEvidenceBase(
            organizationId,
            assessmentId,
          )}/reuse`,
        ).toContain(
          `/assessments/${assessmentId}/evidence/reuse`,
        )
      },
    )

    it(
      'keeps retention inside the exact immutable version route',
      () => {
        expect(
          `${artifactVersionEvidenceBase(
            organizationId,
            assessmentId,
            artifactId,
            versionId,
          )}/retention`,
        ).toContain(
          `/artifacts/${artifactId}/versions/${versionId}/evidence/retention`,
        )
      },
    )

    it(
      'keeps download authorization inside the exact immutable version route',
      () => {
        expect(
          `${artifactVersionEvidenceBase(
            organizationId,
            assessmentId,
            artifactId,
            versionId,
          )}/download-authorization`,
        ).toContain(
          `/artifacts/${artifactId}/versions/${versionId}/evidence/download-authorization`,
        )
      },
    )
  },
)
