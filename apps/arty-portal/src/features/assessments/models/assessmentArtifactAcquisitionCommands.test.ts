import { describe, expect, it } from 'vitest'

import {
  assessmentArtifactAcquisitionRoutes,
  acquisitionCreatesTrustedEvidence,
  createAssessmentArtifactAcquisitionRoute,
} from './assessmentArtifactAcquisitionCommands'

describe(
  'Assessment Artifact acquisition routes',
  () => {
    it(
      'maps approved acquisition methods only',
      () => {
        expect(
          assessmentArtifactAcquisitionRoutes.map(
            route => route.method,
          ),
        ).toEqual([
          'upload',
          'artimation',
          'integration',
          'complianceOperations',
        ])
      },
    )

    it(
      'requires lifecycle promotion before evidence trust',
      () => {
        expect(
          assessmentArtifactAcquisitionRoutes.every(
            route =>
              route.requiresLifecyclePromotion,
          ),
        ).toBe(true)

        expect(
          acquisitionCreatesTrustedEvidence,
        ).toBe(false)
      },
    )

    it(
      'routes an acquisition command without creating trust',
      () => {
        expect(
          createAssessmentArtifactAcquisitionRoute({
            method: 'upload',
            organizationId: 'org',
            assessmentId: 'assessment',
            requirementNodeId: null,
            objectiveNodeId: null,
            requestedByUserId: 'user',
          }).route,
        ).toBe('secure-upload')
      },
    )
  },
)