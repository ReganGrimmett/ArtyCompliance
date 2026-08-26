import {
  Box,
  Chip,
  Divider,
  LinearProgress,
  Stack,
  Typography,
} from "@mui/material"

import type {
  AssessmentWorkspaceReadModel,
} from "../../../../services/api/assessmentWorkspace"

import type {
  AssessmentExecutionWorkspace,
} from "../../../../services/api/assessmentExecution"

import {
  getAssessmentDatePresentation,
  getAssessmentScoreLabel,
  getAssessmentScoreValue,
} from "../../models/assessmentHomePresentation"

import AssessmentHomeCard from "./AssessmentHomeCard"
import AssessmentWorkspaceOverviewActions from "./AssessmentWorkspaceOverviewActions"
import AssessmentDetailsLauncher from "../details/AssessmentDetailsLauncher"
import AssessmentExecutionStatusPanel from "./AssessmentExecutionStatusPanel"
import AssessmentHealthSummary from "./AssessmentHealthSummary"
import AssessmentPreparationReadinessPanel from "./AssessmentPreparationReadinessPanel"
import AssessmentQASubmissionPanel from "./AssessmentQASubmissionPanel"
import AssessmentExecutionTimeline from "./AssessmentExecutionTimeline"
import AssessmentClosureReadinessPanel from "./AssessmentClosureReadinessPanel"
import AssessmentClosureSnapshotPanel from "./AssessmentClosureSnapshotPanel"
import AssessmentHistoryPanel from "./AssessmentHistoryPanel"


interface Props {
  workspace:AssessmentWorkspaceReadModel
  execution:AssessmentExecutionWorkspace
}


function RollupLine({
  label,
  completed,
  total,
}:{
  label:string
  completed:number
  total:number
}){
  return (
    <Stack
      direction="row"
      spacing={1}
      sx={{
        justifyContent:"space-between",
        alignItems:"baseline",
      }}
    >
      <Typography
        variant="body2"
        color="text.secondary"
      >
        {label}
      </Typography>

      <Typography
        variant="body2"
        sx={{
          fontWeight:700,
        }}
      >
        {completed} / {total}
      </Typography>
    </Stack>
  )
}


export default function AssessmentWorkspaceOverview({
  workspace,
  execution,
}:Props){
  void execution

  const assessmentDate=
    getAssessmentDatePresentation(
      workspace.assessment.assessmentDate,
    )

  const progress=
    Math.max(
      0,
      Math.min(
        workspace.assessment.progressPercent,
        100,
      ),
    )

  const primaryResources=
    workspace.primaryResources

  return (
    <Stack spacing={3}>
      <Box>
        <Typography
          variant="h6"
          sx={{
            fontWeight:700,
          }}
        >
          Assessment Home
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
          sx={{
            mt:0.5,
          }}
        >
          Current assessment progress, scoring, requirement completion, schedule, and primary resources.
        </Typography>
      </Box>

      <AssessmentDetailsLauncher />

      <Box
        sx={{
          display:"grid",
          gridTemplateColumns:{
            xs:"1fr",
            md:"repeat(2,minmax(0,1fr))",
            lg:"repeat(3,minmax(0,1fr))",
            xl:"repeat(5,minmax(0,1fr))",
          },
          gap:2,
          alignItems:"stretch",
        }}
      >
        <AssessmentHomeCard
          title="Progress"
          value={`${progress}%`}
          description={
            workspace.assessment.readinessPercent === null
              ? "Assessment completion"
              : `Readiness ${workspace.assessment.readinessPercent}%`
          }
        >
          <LinearProgress
            variant="determinate"
            value={progress}
            aria-label="Assessment progress"
            sx={{
              mt:"auto",
              height:8,
              borderRadius:999,
            }}
          />
        </AssessmentHomeCard>

        <AssessmentHomeCard
          title={
            getAssessmentScoreLabel(
              workspace,
            )
          }
          value={
            getAssessmentScoreValue(
              workspace,
            )
          }
          description={
            workspace.assessment.scoringComplete
              ? "Authoritative scoring is complete"
              : "Preliminary value; not the final assessment score"
          }
        />

        <AssessmentHomeCard
          title="Requirements"
          value={
            `${workspace.requirements.determinedAssessableNodes} / ${workspace.requirements.totalAssessableNodes}`
          }
          description="Determined assessable objectives"
        >
          <Divider />

          <Stack spacing={0.75}>
            <RollupLine
              label="Domains"
              completed={
                workspace.requirements.completedDomains
              }
              total={
                workspace.requirements.totalDomains
              }
            />

            <RollupLine
              label="Controls / Requirements"
              completed={
                workspace.requirements.completedRequirements
              }
              total={
                workspace.requirements.totalRequirements
              }
            />

            <RollupLine
              label="Objectives"
              completed={
                workspace.requirements.completedObjectives
              }
              total={
                workspace.requirements.totalObjectives
              }
            />
          </Stack>
        </AssessmentHomeCard>

        <AssessmentHomeCard
          title="Assessment Date"
          value={assessmentDate.dateLabel}
          description={assessmentDate.countdownLabel}
        />

        <AssessmentHomeCard
          title="Assigned Primary Resources"
          value={
            primaryResources.length === 0
              ? "None assigned"
              : `${primaryResources.length} assigned`
          }
          description={
            primaryResources.length === 0
              ? "Primary resource designations have not been configured."
              : "Primary provider resources for this assessment."
          }
        >
          {
            primaryResources.length > 0 && (
              <>
                <Divider />

                <Stack spacing={1}>
                  {
                    primaryResources.map(
                      resource=>(
                        <Stack
                          key={resource.assignmentId}
                          spacing={0.25}
                        >
                          <Typography
                            variant="body2"
                            sx={{
                              fontWeight:700,
                            }}
                          >
                            {resource.roleName}
                          </Typography>

                          <Stack
                            direction="row"
                            spacing={1}
                            sx={{
                              alignItems:"center",
                              flexWrap:"wrap",
                            }}
                          >
                            <Chip
                              size="small"
                              label="Primary"
                            />

                            <Typography
                              variant="caption"
                              color="text.secondary"
                            >
                              Assigned resource
                            </Typography>
                          </Stack>
                        </Stack>
                      ),
                    )
                  }
                </Stack>
              </>
            )
          }
        </AssessmentHomeCard>
      </Box>

      <AssessmentWorkspaceOverviewActions />

      <AssessmentExecutionStatusPanel
        lifecycle={workspace.lifecycleStatus}
        qa={workspace.qaStatus}
        readiness={workspace.progress}
      />

      <AssessmentHealthSummary />

      <AssessmentPreparationReadinessPanel />

      <AssessmentQASubmissionPanel />

      <AssessmentExecutionTimeline />

      <AssessmentClosureReadinessPanel />

      <AssessmentClosureSnapshotPanel />

      <AssessmentHistoryPanel />
    </Stack>
  )
}
