import {
  describe,
  expect,
  it,
} from "vitest"

import type {
  AssessmentWorkspaceReadModel,
} from "../../../services/api/assessmentWorkspace"

import {
  getAssessmentDatePresentation,
  getAssessmentScoreLabel,
  getAssessmentScoreValue,
} from "./assessmentHomePresentation"


function createWorkspace():
AssessmentWorkspaceReadModel {
  return {
    assessmentId:"assessment-1",

    assessment:{
      name:"2026 Assessment",
      framework:"CMMC",
      level:"2",
      revision:"2.0",
      assessmentType:"Certification",
      status:"In Progress",
      workflowState:"Preparation",
      isFinalized:false,
      progressPercent:42,
      readinessPercent:61,
      currentScore:87,
      maximumScore:110,
      scoringComplete:false,
      assessmentDate:"2026-09-15T00:00:00Z",
      outcome:null,
      determination:null,
      versionNumber:3,
      concurrencyToken:"token-1",
      createdAtUtc:"2026-08-01T00:00:00Z",
      updatedAtUtc:"2026-08-26T12:00:00Z",
    },

    workflow:{
      currentState:"Preparation",
      sequenceNumber:4,
      changedAtUtc:"2026-08-25T12:00:00Z",
      availableTransitions:[],
    },

    requirements:{
      totalDomains:14,
      completedDomains:5,
      totalRequirements:110,
      completedRequirements:40,
      totalObjectives:320,
      completedObjectives:135,
      totalAssessableNodes:320,
      determinedAssessableNodes:135,
    },

    execution:{
      totalNodes:320,
      determinedNodes:135,
      needsEvidenceNodes:22,
      notMetNodes:8,
    },

    evidence:{
      requiredArtifacts:50,
      collectedArtifacts:42,
    },

    documents:{
      totalDocuments:8,
      currentVersions:6,
    },

    findings:{
      openFindings:7,
      closedFindings:3,
    },

    tasks:{
      openTasks:9,
      completedTasks:12,
    },

    assurance:{
      activeReviews:0,
      openObservations:0,
    },

    primaryResources:[
      {
        assignmentId:"assignment-1",
        resourceRoleDefinitionId:"role-1",
        roleKey:"assessment-manager",
        roleName:"Assessment Manager",
        assignedUserId:"user-1",
        effectiveFromUtc:"2026-08-20T12:00:00Z",
        assignedAtUtc:"2026-08-20T12:00:00Z",
      },
    ],

    generatedAtUtc:"2026-08-26T12:01:00Z",

    actions: {
      canStartAssessment: false,
      canSendToQa: false,
      canCloseAssessment: false,
    },    lifecycleStatus:"In Progress",
    qaStatus:"Preparation",
    progress:42,
    score:87,
    evidenceCount:42,
    missingEvidenceCount:8,
    openFindings:7,
    openTasks:9,
    updatedAtUtc:"2026-08-26T12:00:00Z",
  }
}


describe(
  "assessment Home presentation",
  ()=>{
    it(
      "labels incomplete scoring as preliminary",
      ()=>{
        const workspace=
          createWorkspace()

        expect(
          getAssessmentScoreLabel(
            workspace,
          ),
        ).toBe(
          "Preliminary Score",
        )

        expect(
          getAssessmentScoreValue(
            workspace,
          ),
        ).toBe(
          "87 / 110",
        )
      },
    )

    it(
      "labels completed scoring as Score",
      ()=>{
        const workspace=
          createWorkspace()

        workspace.assessment.scoringComplete=
          true

        expect(
          getAssessmentScoreLabel(
            workspace,
          ),
        ).toBe(
          "Score",
        )
      },
    )

    it(
      "calculates a future assessment countdown",
      ()=>{
        const presentation=
          getAssessmentDatePresentation(
            "2026-09-15T00:00:00Z",
            new Date(
              "2026-09-10T18:00:00Z",
            ),
          )

        expect(
          presentation.countdownLabel,
        ).toBe(
          "5 days remaining",
        )
      },
    )

    it(
      "handles an unscheduled assessment",
      ()=>{
        expect(
          getAssessmentDatePresentation(
            null,
          ).dateLabel,
        ).toBe(
          "Not scheduled",
        )
      },
    )
  },
)
