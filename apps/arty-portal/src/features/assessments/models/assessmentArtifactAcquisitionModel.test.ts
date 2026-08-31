import { describe, expect, it } from 'vitest'

import {
  assessmentArtifactAcquisitionMethods,
  createsTrustedEvidenceImmediately,
  requiresArtifactLifecyclePromotion,
} from './assessmentArtifactAcquisitionModel'

describe(
  'Assessment Artifact acquisition model',
  () => {
    it(
      'exposes only governed acquisition methods',
      () => {
        expect(
          assessmentArtifactAcquisitionMethods.map(
            method => method.id,
          ),
        ).toEqual([
          'upload',
          'artimation',
          'integration',
          'existing',
          'evidenceRequest',
          'complianceOperations',
        ])
      },
    )

    it(
      'does not immediately create trusted evidence',
      () => {
        expect(
          createsTrustedEvidenceImmediately,
        ).toBe(false)
      },
    )

    it(
      'requires lifecycle promotion',
      () => {
        expect(
          requiresArtifactLifecyclePromotion,
        ).toBe(true)
      },
    )
  },
)