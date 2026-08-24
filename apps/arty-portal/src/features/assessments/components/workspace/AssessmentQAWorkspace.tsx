import {
  useEffect,
  useState,
} from "react"

import {
  Alert,
  Card,
  CardContent,
  CircularProgress,
  Stack,
  Typography,
} from "@mui/material"

import {
  getAssessmentWorkspace,
  type AssessmentWorkspaceReadModel,
} from "../../../../services/api/assessmentWorkspace"

import {
  getAssessmentWorkflow,
  getAssessmentWorkflowHistory,
  type AssessmentWorkflowState,
  type AssessmentWorkflowTransition,
} from "../../../../services/api/assessmentWorkflow"

import AssessmentQACommentPanel from "./AssessmentQACommentPanel"
import AssessmentQAReturnPanel from "./AssessmentQAReturnPanel"
import AssessmentQAReviewPanel from "./AssessmentQAReviewPanel"
import AssessmentQASubmissionPanel from "./AssessmentQASubmissionPanel"
import AssessmentQAHistoryPanel from "./AssessmentQAHistoryPanel"


interface Props {
  organizationId: string
  assessmentId: string
}


export default function AssessmentQAWorkspace({
  organizationId,
  assessmentId,
}: Props) {

  const [
    loading,
    setLoading,
  ] = useState(true)


  const [
    error,
    setError,
  ] = useState(false)


  const [
    workspace,
    setWorkspace,
  ] = useState<AssessmentWorkspaceReadModel | null>(null)


  const [
    workflow,
    setWorkflow,
  ] = useState<AssessmentWorkflowState | null>(null)


  const [
    history,
    setHistory,
  ] = useState<AssessmentWorkflowTransition[]>([])


  useEffect(() => {

    setLoading(true)
    setError(false)

    Promise.all([
      getAssessmentWorkspace(
        organizationId,
        assessmentId,
      ),

      getAssessmentWorkflow(
        organizationId,
        assessmentId,
      ),

      getAssessmentWorkflowHistory(
        organizationId,
        assessmentId,
      ),
    ])
      .then(
        ([
          workspaceResult,
          workflowResult,
          historyResult,
        ]) => {

          setWorkspace(
            workspaceResult,
          )

          setWorkflow(
            workflowResult,
          )

          setHistory(
            historyResult,
          )

        },
      )
      .catch(() => {

        setError(true)

      })
      .finally(() => {

        setLoading(false)

      })

  }, [
    organizationId,
    assessmentId,
  ])


  if (loading) {

    return (
      <CircularProgress />

    )

  }


  if (error) {

    return (

      <Alert severity="error">

        Unable to load QA workflow data.

      </Alert>

    )

  }


  return (

    <Stack spacing={2}>

      <Typography
        variant="h6"
        sx={{
          fontWeight: 700,
        }}
      >
        Quality Assurance Workspace
      </Typography>


      <Card
        variant="outlined"
      >

        <CardContent>

          <Stack spacing={1}>

            <Typography>
              QA Workflow Summary
            </Typography>


            <Typography variant="body2">
              Lifecycle:
              {" "}
              {workspace?.lifecycleStatus ?? "Unavailable"}
            </Typography>


            <Typography variant="body2">
              QA Status:
              {" "}
              {workspace?.qaStatus ?? "Unavailable"}
            </Typography>


            <Typography variant="body2">
              Workflow:
              {" "}
              {workflow?.workflowState ?? "Unavailable"}
            </Typography>


            <Typography variant="body2">
              Available Actions:
              {" "}
              {workflow?.availableTransitions.length ?? 0}
            </Typography>


          </Stack>

        </CardContent>

      </Card>


      <AssessmentQASubmissionPanel />

      <AssessmentQAReviewPanel />

      <AssessmentQACommentPanel />

      <AssessmentQAReturnPanel />


      <AssessmentQAHistoryPanel
        history={history}
      />


    </Stack>

  )

}
