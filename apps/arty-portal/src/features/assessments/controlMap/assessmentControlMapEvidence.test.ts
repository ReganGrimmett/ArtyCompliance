import { describe, expect, it } from 'vitest'
import { loadAssessmentControlMapEvidence } from './assessmentControlMapEvidence'
import type { ArtifactEvidenceRequestRecord } from '../../../services/api/artifactEvidenceRequests'

function item(id: string): ArtifactEvidenceRequestRecord {
  return { id, requestNumber: id, assessmentId: 'assessment-1', targetOrganizationId: 'org-1',
    title: 'Request', evidenceNeeded: 'Evidence', status: 'Open', priority: 'Normal', concurrencyToken: 'token' }
}
describe('Complete scoped Evidence Request loading', () => {
  it('reads every server page, including a server-capped page size', async () => {
    const pages: number[] = []
    const result = await loadAssessmentControlMapEvidence('org-1', 'assessment-1', async page => {
      pages.push(page)
      return { items: [item(String(page))], totalCount: 3, page, pageSize: 1 }
    })
    expect(pages).toEqual([1, 2, 3])
    expect(result).toHaveLength(3)
  })
  it('accepts a complete empty result', async () => {
    expect(await loadAssessmentControlMapEvidence('org-1', 'assessment-1',
      async page => ({ items: [], totalCount: 0, page, pageSize: 100 }))).toEqual([])
  })
  it('rejects records from another target Organization', async () => {
    await expect(loadAssessmentControlMapEvidence('org-1', 'assessment-1', async page => ({
      items: [{ ...item('a'), targetOrganizationId: 'other' }], totalCount: 1, page, pageSize: 100,
    }))).rejects.toThrow('scope mismatch')
  })
  it('rejects records from another Assessment', async () => {
    await expect(loadAssessmentControlMapEvidence('org-1', 'assessment-1', async page => ({
      items: [{ ...item('a'), assessmentId: 'other' }], totalCount: 1, page, pageSize: 100,
    }))).rejects.toThrow('scope mismatch')
  })
  it('rejects page drift instead of publishing a partial snapshot', async () => {
    await expect(loadAssessmentControlMapEvidence('org-1', 'assessment-1', async page => ({
      items: [item(String(page))], totalCount: page === 1 ? 2 : 3, page, pageSize: 1,
    }))).rejects.toThrow('changed during pagination')
  })
  it('rejects repeated page records instead of looping indefinitely', async () => {
    await expect(loadAssessmentControlMapEvidence('org-1', 'assessment-1', async page => ({
      items: [item('a')], totalCount: 2, page, pageSize: 1,
    }))).rejects.toThrow('repeated')
  })
  it('cancels superseded requests before publishing the result', async () => {
    await expect(loadAssessmentControlMapEvidence('org-1', 'assessment-1',
      async page => ({ items: [], totalCount: 0, page, pageSize: 100 }), () => true))
      .rejects.toThrow('superseded')
  })
})
