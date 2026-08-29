import { describe, expect, it } from "vitest"

import {
  activeAssessmentRequirementFilterCount,
  applyAssessmentRequirementFilters,
  conciseObjectiveIdentifier,
  emptyAssessmentRequirementFilters,
  resolveAssessmentRequirementCompletionState,
  resolveAssessmentRequirementEvidenceState,
  searchAssessmentRequirementRecords,
  type AssessmentRequirementFilterRecord,
} from "./assessmentRequirementFiltersModel"

function record(
  overrides:
    Partial<AssessmentRequirementFilterRecord> = {},
): AssessmentRequirementFilterRecord {
  return {
    id: "objective-a",
    level: "objectives",
    code: "AC.L2-3.1.1[a]",
    title: "Verify authorized system access.",
    status: "In Progress",
    workflowState: "InProgress",
    evaluationState: "InProgress",
    progressPercent: 50,
    objectiveCount: 1,
    completedObjectiveCount: 0,
    needsEvidence: true,
    trendingDetermination: "NeedsEvidence",
    finalDetermination: null,
    evidenceRequirementCount: 2,
    collectedEvidenceCount: 1,
    assignedAssessorUserId: "assessor-1",
    assessmentMethods: [
      "Examine",
      "Interview",
    ],
    findingCount: 1,
    workItemCount: 2,
    updatedAtUtc:
      "2026-08-27T12:00:00Z",
    ...overrides,
  }
}

describe(
  "assessmentRequirementFiltersModel",
  () => {
    it(
      "resolves evidence state from canonical counts",
      () => {
        expect(
          resolveAssessmentRequirementEvidenceState(
            record(),
          ),
        ).toBe(
          "partial",
        )

        expect(
          resolveAssessmentRequirementEvidenceState(
            record({
              collectedEvidenceCount:
                2,
            }),
          ),
        ).toBe(
          "complete",
        )

        expect(
          resolveAssessmentRequirementEvidenceState(
            record({
              collectedEvidenceCount:
                0,
            }),
          ),
        ).toBe(
          "missing",
        )
      },
    )

    it(
      "resolves objective completion",
      () => {
        expect(
          resolveAssessmentRequirementCompletionState(
            record(),
          ),
        ).toBe(
          "incomplete",
        )

        expect(
          resolveAssessmentRequirementCompletionState(
            record({
              completedObjectiveCount:
                1,
            }),
          ),
        ).toBe(
          "complete",
        )
      },
    )

    it(
      "composes status trending evidence and method filters with AND semantics",
      () => {
        const filters = {
          ...emptyAssessmentRequirementFilters,
          statuses: [
            "In Progress",
          ],
          trendingDeterminations: [
            "NeedsEvidence",
          ],
          evidenceStates: [
            "partial" as const,
          ],
          assessmentMethods: [
            "Examine",
            "Interview",
          ],
        }

        expect(
          applyAssessmentRequirementFilters(
            [
              record(),
              record({
                id: "other",
                trendingDetermination:
                  "TrendingMet",
              }),
            ],
            filters,
          ).map(
            item =>
              item.id,
          ),
        ).toEqual(
          [
            "objective-a",
          ],
        )
      },
    )

    it(
      "filters assigned assessor findings and tasks",
      () => {
        const filters = {
          ...emptyAssessmentRequirementFilters,
          assignedAssessorUserIds: [
            "assessor-1",
          ],
          findings:
            "has" as const,
          tasks:
            "has" as const,
        }

        expect(
          applyAssessmentRequirementFilters(
            [
              record(),
              record({
                id: "other",
                findingCount:
                  0,
              }),
            ],
            filters,
          ),
        ).toHaveLength(
          1,
        )
      },
    )

    it(
      "filters by update age",
      () => {
        const filters = {
          ...emptyAssessmentRequirementFilters,
          updatedWithinDays:
            7,
        }

        const result =
          applyAssessmentRequirementFilters(
            [
              record(),
              record({
                id: "old",
                updatedAtUtc:
                  "2026-07-01T12:00:00Z",
              }),
            ],
            filters,
            new Date(
              "2026-08-29T00:00:00Z",
            ),
          )

        expect(
          result.map(
            item =>
              item.id,
          ),
        ).toEqual(
          [
            "objective-a",
          ],
        )
      },
    )

    it(
      "searches code and title",
      () => {
        expect(
          searchAssessmentRequirementRecords(
            [
              record(),
            ],
            "authorized system",
          ),
        ).toHaveLength(
          1,
        )

        expect(
          searchAssessmentRequirementRecords(
            [
              record(),
            ],
            "3.1.1",
          ),
        ).toHaveLength(
          1,
        )
      },
    )

    it(
      "counts active filter groups",
      () => {
        expect(
          activeAssessmentRequirementFilterCount(
            {
              ...emptyAssessmentRequirementFilters,
              statuses: [
                "In Progress",
              ],
              needsEvidence:
                true,
              assessmentMethods: [
                "Examine",
              ],
            },
          ),
        ).toBe(
          3,
        )
      },
    )

    it(
      "extracts concise objective identifiers without losing fallback codes",
      () => {
        expect(
          conciseObjectiveIdentifier(
            "AC.L2-3.1.1[a]",
          ),
        ).toBe(
          "[a]",
        )

        expect(
          conciseObjectiveIdentifier(
            "OBJ-01",
          ),
        ).toBe(
          "OBJ-01",
        )
      },
    )
  },
)