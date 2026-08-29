export type AssessmentRequirementFilterLevel =
  | "domains"
  | "controls"
  | "objectives"

export type AssessmentRequirementEvidenceState =
  | "complete"
  | "partial"
  | "missing"
  | "not-required"

export type AssessmentRequirementCompletionState =
  | "complete"
  | "incomplete"

export type AssessmentRequirementPresenceFilter =
  | "has"
  | "none"

export type AssessmentRequirementFilterRecord = {
  id: string
  level: AssessmentRequirementFilterLevel
  code: string
  title: string
  status: string
  workflowState: string
  evaluationState: string
  progressPercent: number
  objectiveCount: number
  completedObjectiveCount: number
  needsEvidence: boolean
  trendingDetermination: string | null
  finalDetermination: string | null
  evidenceRequirementCount: number
  collectedEvidenceCount: number
  assignedAssessorUserId: string | null
  assessmentMethods: string[]
  findingCount: number
  workItemCount: number
  updatedAtUtc: string | null
}

export type AssessmentRequirementFilterState = {
  statuses: string[]
  workflowStates: string[]
  progressMinimum: number | null
  progressMaximum: number | null
  objectiveCompletion:
    AssessmentRequirementCompletionState[]
  needsEvidence: boolean | null
  trendingDeterminations: string[]
  finalDeterminations: string[]
  evidenceStates:
    AssessmentRequirementEvidenceState[]
  assignedAssessorUserIds: string[]
  assessmentMethods: string[]
  findings:
    AssessmentRequirementPresenceFilter | null
  tasks:
    AssessmentRequirementPresenceFilter | null
  updatedWithinDays: number | null
}

export const emptyAssessmentRequirementFilters:
  AssessmentRequirementFilterState = {
    statuses: [],
    workflowStates: [],
    progressMinimum: null,
    progressMaximum: null,
    objectiveCompletion: [],
    needsEvidence: null,
    trendingDeterminations: [],
    finalDeterminations: [],
    evidenceStates: [],
    assignedAssessorUserIds: [],
    assessmentMethods: [],
    findings: null,
    tasks: null,
    updatedWithinDays: null,
  }

function normalized(
  value: string | null | undefined,
) {
  return value?.trim().toLowerCase() ?? ""
}

function containsNormalized(
  values: string[],
  candidate: string | null | undefined,
) {
  const target =
    normalized(candidate)

  return values.some(
    value =>
      normalized(value) ===
      target,
  )
}

export function resolveAssessmentRequirementEvidenceState(
  record: Pick<
    AssessmentRequirementFilterRecord,
    | "evidenceRequirementCount"
    | "collectedEvidenceCount"
  >,
): AssessmentRequirementEvidenceState {
  if (
    record.evidenceRequirementCount <=
    0
  ) {
    return "not-required"
  }

  if (
    record.collectedEvidenceCount <=
    0
  ) {
    return "missing"
  }

  if (
    record.collectedEvidenceCount >=
    record.evidenceRequirementCount
  ) {
    return "complete"
  }

  return "partial"
}

export function resolveAssessmentRequirementCompletionState(
  record: Pick<
    AssessmentRequirementFilterRecord,
    | "objectiveCount"
    | "completedObjectiveCount"
    | "finalDetermination"
  >,
): AssessmentRequirementCompletionState {
  if (
    record.objectiveCount >
    0
  ) {
    return record.completedObjectiveCount >=
      record.objectiveCount
      ? "complete"
      : "incomplete"
  }

  return record.finalDetermination
    ? "complete"
    : "incomplete"
}

export function activeAssessmentRequirementFilterCount(
  filters: AssessmentRequirementFilterState,
) {
  let count = 0

  if (filters.statuses.length > 0) count++
  if (filters.workflowStates.length > 0) count++
  if (filters.progressMinimum !== null) count++
  if (filters.progressMaximum !== null) count++
  if (filters.objectiveCompletion.length > 0) count++
  if (filters.needsEvidence !== null) count++
  if (filters.trendingDeterminations.length > 0) count++
  if (filters.finalDeterminations.length > 0) count++
  if (filters.evidenceStates.length > 0) count++
  if (filters.assignedAssessorUserIds.length > 0) count++
  if (filters.assessmentMethods.length > 0) count++
  if (filters.findings !== null) count++
  if (filters.tasks !== null) count++
  if (filters.updatedWithinDays !== null) count++

  return count
}

export function applyAssessmentRequirementFilters(
  records: AssessmentRequirementFilterRecord[],
  filters: AssessmentRequirementFilterState,
  now: Date = new Date(),
) {
  return records.filter(
    record => {
      if (
        filters.statuses.length >
          0 &&
        !containsNormalized(
          filters.statuses,
          record.status,
        )
      ) {
        return false
      }

      if (
        filters.workflowStates.length >
          0 &&
        !containsNormalized(
          filters.workflowStates,
          record.workflowState,
        )
      ) {
        return false
      }

      if (
        filters.progressMinimum !==
          null &&
        record.progressPercent <
          filters.progressMinimum
      ) {
        return false
      }

      if (
        filters.progressMaximum !==
          null &&
        record.progressPercent >
          filters.progressMaximum
      ) {
        return false
      }

      if (
        filters.objectiveCompletion
          .length >
          0 &&
        !filters.objectiveCompletion.includes(
          resolveAssessmentRequirementCompletionState(
            record,
          ),
        )
      ) {
        return false
      }

      if (
        filters.needsEvidence !==
          null &&
        record.needsEvidence !==
          filters.needsEvidence
      ) {
        return false
      }

      if (
        filters.trendingDeterminations
          .length >
          0 &&
        !containsNormalized(
          filters.trendingDeterminations,
          record.trendingDetermination,
        )
      ) {
        return false
      }

      if (
        filters.finalDeterminations
          .length >
          0 &&
        !containsNormalized(
          filters.finalDeterminations,
          record.finalDetermination,
        )
      ) {
        return false
      }

      if (
        filters.evidenceStates.length >
          0 &&
        !filters.evidenceStates.includes(
          resolveAssessmentRequirementEvidenceState(
            record,
          ),
        )
      ) {
        return false
      }

      if (
        filters.assignedAssessorUserIds
          .length >
          0 &&
        !containsNormalized(
          filters.assignedAssessorUserIds,
          record.assignedAssessorUserId,
        )
      ) {
        return false
      }

      if (
        filters.assessmentMethods.length >
        0
      ) {
        const methodMatch =
          filters.assessmentMethods
            .every(
              required =>
                record.assessmentMethods
                  .some(
                    actual =>
                      normalized(actual) ===
                      normalized(required),
                  ),
            )

        if (!methodMatch) {
          return false
        }
      }

      if (
        filters.findings ===
          "has" &&
        record.findingCount <=
          0
      ) {
        return false
      }

      if (
        filters.findings ===
          "none" &&
        record.findingCount >
          0
      ) {
        return false
      }

      if (
        filters.tasks ===
          "has" &&
        record.workItemCount <=
          0
      ) {
        return false
      }

      if (
        filters.tasks ===
          "none" &&
        record.workItemCount >
          0
      ) {
        return false
      }

      if (
        filters.updatedWithinDays !==
          null
      ) {
        if (!record.updatedAtUtc) {
          return false
        }

        const updated =
          new Date(
            record.updatedAtUtc,
          )

        if (
          Number.isNaN(
            updated.getTime(),
          )
        ) {
          return false
        }

        const threshold =
          new Date(
            now.getTime() -
              filters.updatedWithinDays *
                24 *
                60 *
                60 *
                1000,
          )

        if (updated < threshold) {
          return false
        }
      }

      return true
    },
  )
}

export function searchAssessmentRequirementRecords(
  records: AssessmentRequirementFilterRecord[],
  search: string,
) {
  const query =
    normalized(search)

  if (!query) {
    return records
  }

  return records.filter(
    record =>
      normalized(
        record.code,
      ).includes(
        query,
      ) ||
      normalized(
        record.title,
      ).includes(
        query,
      ),
  )
}

export function conciseObjectiveIdentifier(
  code: string,
) {
  const trimmed =
    code.trim()

  const match =
    trimmed.match(
      /(\[[^\]]+\])$/,
    )

  return match?.[1] ??
    trimmed
}

export type AssessmentObjectiveContentTab =
  | "content"
  | "evidence"
  | "documentation"
  | "notes"
  | "findings"
  | "tasks"
  | "history"

export const assessmentObjectiveContentTabs: {
  id: AssessmentObjectiveContentTab
  label: string
}[] = [
  {
    id: "content",
    label: "Objective Content",
  },
  {
    id: "evidence",
    label: "Evidence",
  },
  {
    id: "documentation",
    label: "Documentation",
  },
  {
    id: "notes",
    label: "Notes",
  },
  {
    id: "findings",
    label: "Findings",
  },
  {
    id: "tasks",
    label: "Tasks",
  },
  {
    id: "history",
    label: "History",
  },
]

export type AssessmentObjectiveSaveState =
  | "idle"
  | "saving"
  | "saved"
  | "error"
  | "conflict"