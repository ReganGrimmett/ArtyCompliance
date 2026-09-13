import type {
  ArtifactEvidenceRequestListResult,
  ArtifactEvidenceRequestRecord,
} from '../../../services/api/artifactEvidenceRequests'

type PageLoader = (page: number, pageSize: number) => Promise<ArtifactEvidenceRequestListResult>

/** Reads every authorized page or fails; partial data must never mean no outstanding requests. */
export async function loadAssessmentControlMapEvidence(
  organizationId: string,
  assessmentId: string,
  loadPage: PageLoader,
  cancelled: () => boolean = () => false,
): Promise<ArtifactEvidenceRequestRecord[]> {
  if (!organizationId.trim() || !assessmentId.trim()) throw new Error('Assessment scope is required.')
  const records: ArtifactEvidenceRequestRecord[] = []
  const ids = new Set<string>()
  let expectedTotal: number | null = null
  for (let page = 1; ; page++) {
    if (cancelled()) throw new Error('Control Map request was superseded.')
    const result = await loadPage(page, 100)
    if (cancelled()) throw new Error('Control Map request was superseded.')
    if (!Number.isSafeInteger(result.totalCount) || result.totalCount < 0 ||
      !Number.isSafeInteger(result.pageSize) || result.pageSize < 1 ||
      result.page !== page || !Array.isArray(result.items) ||
      result.items.length > result.pageSize) throw new Error('Invalid Evidence Request page.')
    if (expectedTotal !== null && result.totalCount !== expectedTotal)
      throw new Error('Evidence Requests changed during pagination. Retry the map refresh.')
    expectedTotal = result.totalCount
    for (const item of result.items) {
      if (item.assessmentId !== assessmentId || item.targetOrganizationId !== organizationId)
        throw new Error('Evidence Request scope mismatch.')
      if (!item.id?.trim() || !item.status?.trim() || ids.has(item.id))
        throw new Error('Invalid or repeated Evidence Request identity.')
      if (item.resolvedAtUtc && !Number.isFinite(Date.parse(item.resolvedAtUtc)))
        throw new Error('Invalid Evidence Request resolution timestamp.')
      ids.add(item.id)
      records.push(item)
    }
    if (records.length > expectedTotal) throw new Error('Evidence Request count mismatch.')
    if (records.length === expectedTotal) return records
    if (result.items.length !== result.pageSize)
      throw new Error('Incomplete Evidence Request page. Retry the map refresh.')
  }
}
