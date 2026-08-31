import type {
  AssessmentArtifactAcquisitionCommand,
  AssessmentArtifactAcquisitionMethod,
} from './assessmentArtifactAcquisitionModel'

export interface AssessmentArtifactAcquisitionRoute {
  readonly method:
    AssessmentArtifactAcquisitionMethod

  readonly title: string

  readonly createsArtifactCandidate: boolean

  readonly requiresLifecyclePromotion: boolean

  readonly route: string
}

export const assessmentArtifactAcquisitionRoutes = [
  {
    method: 'upload',
    title: 'Secure Upload',
    createsArtifactCandidate: true,
    requiresLifecyclePromotion: true,
    route: 'secure-upload',
  },
  {
    method: 'artimation',
    title: 'Collect Using Artimation',
    createsArtifactCandidate: true,
    requiresLifecyclePromotion: true,
    route: 'artimation',
  },
  {
    method: 'integration',
    title: 'Import From Integration',
    createsArtifactCandidate: true,
    requiresLifecyclePromotion: true,
    route: 'integration',
  },
  {
    method: 'complianceOperations',
    title: 'Generate From Compliance Operations',
    createsArtifactCandidate: true,
    requiresLifecyclePromotion: true,
    route: 'compliance-operations',
  },
] as const satisfies readonly AssessmentArtifactAcquisitionRoute[]

export function createAssessmentArtifactAcquisitionRoute(
  command: AssessmentArtifactAcquisitionCommand,
): AssessmentArtifactAcquisitionRoute {
  const route =
    assessmentArtifactAcquisitionRoutes.find(
      item =>
        item.method === command.method,
    )

  if (!route) {
    throw new Error(
      'Unsupported Artifact acquisition method.',
    )
  }

  return route
}

export const acquisitionCreatesTrustedEvidence =
  false