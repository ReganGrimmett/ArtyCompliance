import { afterEach, expect, it, vi } from 'vitest'
import { apiClient } from './client'
import { collectAssessmentArtifacts, collectConfiguredArtifact, readArtifactCollection, readAssessmentEvidenceStatuses } from './assessmentArtimationCollection'

afterEach(() => vi.restoreAllMocks())

const signal = new AbortController().signal
const receipt = (assessmentId: string | null) => ({
  admissionId: 'admission',
  job: { targetOrganizationId: 'target', assessmentId, id: 'job', executionId: 'execution' },
})
const readiness = {
  targetOrganizationId: 'target',
  item: {
    artifactId: 'artifact',
    name: 'Saved Artifact',
    collectionMethod: 'Automatic',
    available: true,
    unavailableReason: null,
    latestEvidence: null,
  },
  assessments: [
    {
      assessmentId: 'assessment-one',
      name: 'CMMC Assessment',
      status: 'InProgress',
      available: true,
      unavailableReason: null,
    },
  ],
}

it('accepts a sealed multi-Artifact receipt with one compatible authentication session', async () => {
  const result = {
    targetOrganizationId: 'target', assessmentId: 'assessment-one',
    collectionSessionId: 'session', authenticationReuseEnabled: true,
    sessionExpiresAtUtc: '2026-10-08T18:00:00Z',
    items: [
      { artifactId: 'artifact-one', admission: receipt('assessment-one'), failureCode: null },
      { artifactId: 'artifact-two', admission: { ...receipt('assessment-one'), admissionId: 'admission-two', job: { ...receipt('assessment-one').job, id: 'job-two', executionId: 'execution-two' } }, failureCode: null },
    ],
  }
  const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: result })
  await expect(collectAssessmentArtifacts('target', 'assessment-one',
    { idempotencyKey: 'group', artifactIds: ['artifact-one', 'artifact-two'] }, signal)).resolves.toEqual(result)
  expect(post.mock.calls[0][1]).toEqual({ idempotencyKey: 'group', artifactIds: ['artifact-one', 'artifact-two'] })

  post.mockResolvedValueOnce({ data: { ...result, collectionSessionId: null } })
  await expect(collectAssessmentArtifacts('target', 'assessment-one',
    { idempotencyKey: 'group', artifactIds: ['artifact-one', 'artifact-two'] }, signal)).rejects.toThrow('Unexpected collection receipt')
})
it('sends the selected Assessment and accepts only its exact receipt', async () => {
  const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: receipt('assessment-one') })
  await expect(collectConfiguredArtifact('target', 'artifact', 'original', 'assessment-one', signal))
    .resolves.toEqual(receipt('assessment-one'))
  expect(post.mock.calls[0][1]).toEqual({ idempotencyKey: 'original', assessmentId: 'assessment-one' })
})

it('supports organization evidence when no Assessment matches', async () => {
  const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: receipt(null) })
  await expect(collectConfiguredArtifact('target', 'artifact', 'original', null, signal)).resolves.toEqual(receipt(null))
  expect(post.mock.calls[0][1]).toEqual({ idempotencyKey: 'original', assessmentId: null })
})

it('rejects a receipt scoped to a different Assessment', async () => {
  vi.spyOn(apiClient, 'post').mockResolvedValue({ data: receipt('different') })
  await expect(collectConfiguredArtifact('target', 'artifact', 'original', 'assessment-one', signal))
    .rejects.toThrow('Unexpected Artifact collection receipt')
})

it('accepts validated matching Assessment choices and exact Assessment evidence', async () => {
  vi.spyOn(apiClient, 'get').mockResolvedValue({
    data: {
      ...readiness,
      item: {
        ...readiness.item,
        latestEvidence: {
          artifactVersionId: 'version-one',
          versionNumber: 1,
          storageState: 'Released',
          fileName: 'evidence.json',
          contentType: 'application/json',
          collectedAtUtc: '2026-10-07T12:00:00Z',
          downloadAvailable: true,
          downloadUnavailableReason: null,
        },
      },
    },
  })
  const result = await readArtifactCollection('target', 'artifact', signal)
  expect(result.item.latestEvidence).toMatchObject({ artifactVersionId: 'version-one', storageState: 'Released', downloadAvailable: true })
  expect(result.assessments).toEqual(readiness.assessments)
})

it('accepts only exact read-only Assessment evidence status scope', async () => {
  const status = { targetOrganizationId: 'target', assessmentId: 'assessment-one', items: [{ artifactId: 'artifact', latestEvidence: readiness.item.latestEvidence }] }
  const get = vi.spyOn(apiClient, 'get').mockResolvedValue({ data: status })
  await expect(readAssessmentEvidenceStatuses('target', 'assessment-one', signal)).resolves.toEqual(status)
  expect(get.mock.calls[0][0]).toBe('/api/organizations/target/assessments/assessment-one/artimation-collection/evidence-status')
  get.mockResolvedValueOnce({ data: { ...status, targetOrganizationId: 'foreign' } })
  await expect(readAssessmentEvidenceStatuses('target', 'assessment-one', signal)).rejects.toThrow('Unexpected Assessment evidence status scope')
})
it('rejects foreign targets, duplicate Assessment choices, and malformed evidence', async () => {
  const get = vi.spyOn(apiClient, 'get')
  get.mockResolvedValueOnce({ data: { ...readiness, targetOrganizationId: 'foreign' } })
  await expect(readArtifactCollection('target', 'artifact', signal)).rejects.toThrow('Unexpected Artifact collection scope')
  get.mockResolvedValueOnce({ data: { ...readiness, assessments: [readiness.assessments[0], readiness.assessments[0]] } })
  await expect(readArtifactCollection('target', 'artifact', signal)).rejects.toThrow('Unexpected Artifact collection scope')
  get.mockResolvedValueOnce({ data: { ...readiness, item: { ...readiness.item, latestEvidence: { artifactVersionId: 'version-one' } } } })
  await expect(readArtifactCollection('target', 'artifact', signal)).rejects.toThrow('Unexpected Artifact collection scope')
})
