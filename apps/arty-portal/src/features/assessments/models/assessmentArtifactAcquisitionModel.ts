export const assessmentArtifactAcquisitionMethods = [
  {
    id: 'upload',
    label: 'Secure Upload',
    description:
      'Upload a governed Artifact candidate through the secure acquisition workflow.',
  },
  {
    id: 'artimation',
    label: 'Collect Using Artimation',
    description:
      'Generate or collect an Artifact through Artimation.',
  },
  {
    id: 'integration',
    label: 'Import From Integration',
    description:
      'Import an Artifact candidate from an authorized integration source.',
  },
  {
    id: 'complianceOperations',
    label: 'Generate From Compliance Operations',
    description:
      'Generate an Artifact through Compliance Operations workflows.',
  },
] as const

export type AssessmentArtifactAcquisitionMethod =
  typeof assessmentArtifactAcquisitionMethods[number]['id']

export interface AssessmentArtifactAcquisitionCommand {
  readonly method:
    AssessmentArtifactAcquisitionMethod

  readonly organizationId: string

  readonly assessmentId: string

  readonly requirementNodeId: string | null

  readonly objectiveNodeId: string | null

  readonly requestedByUserId: string
}

export const createsTrustedEvidenceImmediately =
  false

export const requiresArtifactLifecyclePromotion =
  true