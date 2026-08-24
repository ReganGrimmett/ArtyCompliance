import {
  Box,
  Card,
  CardContent,
  Grid,
  Typography,
} from "@mui/material"

import type {
  AssessmentWorkspaceReadModel,
} from "../../../../services/api/assessmentWorkspace"

import type {
  AssessmentExecutionWorkspace,
} from "../../../../services/api/assessmentExecution"

import AssessmentWorkspaceMetricCard from "./AssessmentWorkspaceMetricCard"

import AssessmentWorkspaceOverviewActions from "./AssessmentWorkspaceOverviewActions"
import AssessmentExecutionStatusPanel from "./AssessmentExecutionStatusPanel"

import AssessmentHealthSummary from "./AssessmentHealthSummary"

import AssessmentPreparationReadinessPanel from "./AssessmentPreparationReadinessPanel"

import AssessmentQASubmissionPanel from "./AssessmentQASubmissionPanel"

import AssessmentExecutionTimeline from "./AssessmentExecutionTimeline"

import AssessmentClosureReadinessPanel from "./AssessmentClosureReadinessPanel"

import AssessmentClosureSnapshotPanel from "./AssessmentClosureSnapshotPanel"

import AssessmentHistoryPanel from "./AssessmentHistoryPanel"


interface Props {
  workspace: AssessmentWorkspaceReadModel
  execution: AssessmentExecutionWorkspace
}


export default function AssessmentWorkspaceOverview({
  workspace,
  execution,
}: Props) {

  return (
    <Box>

      <Typography
        variant="h6"
        sx={{
          mb: 2,
          fontWeight: 700,
        }}
      >
        Assessment Overview
      </Typography>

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


      <Grid
        container
        spacing={2}
      >

        <Grid
          size={{
            xs: 12,
            md: 3,
          }}
        >
          <AssessmentWorkspaceMetricCard
            label="Progress"
            value={`${workspace.progress}%`}
          />
        </Grid>


        <Grid
          size={{
            xs: 12,
            md: 3,
          }}
        >
          <AssessmentWorkspaceMetricCard
            label="Lifecycle"
            value={workspace.lifecycleStatus}
          />
        </Grid>


        <Grid
          size={{
            xs: 12,
            md: 3,
          }}
        >
          <AssessmentWorkspaceMetricCard
            label="QA Status"
            value={workspace.qaStatus}
          />
        </Grid>


        <Grid
          size={{
            xs: 12,
            md: 3,
          }}
        >
          <AssessmentWorkspaceMetricCard
            label="Requirements"
            value={execution.nodes?.length ?? 0}
            description="Assessment execution nodes"
          />
        </Grid>

      </Grid>


      <Card
        sx={{
          mt: 3,
        }}
        variant="outlined"
      >

        <CardContent>

          <Typography
            variant="subtitle1"
            sx={{
              fontWeight: 700,
            }}
          >
            Assessment Readiness
          </Typography>


          <Typography
            variant="body2"
            color="text.secondary"
          >
            Evidence, findings, work items, and execution readiness will be surfaced here.
          </Typography>


        </CardContent>

      </Card>


    </Box>
  )
}
