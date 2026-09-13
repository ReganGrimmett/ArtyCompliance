import {
  useEffect,
  useState,
} from "react"

import {
  Alert,
  Box,
  CircularProgress,
  Stack,
} from "@mui/material"

import {
  useNavigate,
  useParams,
} from "react-router-dom"

import {
  getAssessment,
  type AssessmentDetail,
} from "../../services/api/assessments"

import {
  getAssessmentExecution,
  type AssessmentExecutionWorkspace,
} from "../../services/api/assessmentExecution"

import {
  useArtySession,
} from "../../auth/ArtySessionContext"

import AssessmentWorkspaceHeader from "./components/AssessmentWorkspaceHeader"
import AssessmentWorkspaceContainer from "./components/workspace/AssessmentWorkspaceContainer"


function AssessmentWorkspaceSession(){
  const navigate=
    useNavigate()

  const {
    assessmentId="",
  }=
    useParams<{
      assessmentId:string
    }>()

  const {
    context,
  }=
    useArtySession()

  const organizationId=
    context?.targetOrganizationId ??
    ""

  const [
    assessment,
    setAssessment,
  ]=
    useState<AssessmentDetail|null>(
      null,
    )

  const [
    execution,
    setExecution,
  ]=
    useState<AssessmentExecutionWorkspace|null>(
      null,
    )

  const [
    loading,
    setLoading,
  ]=
    useState(true)

  const [
    error,
    setError,
  ]=
    useState<string|null>(
      null,
    )


  useEffect(
    ()=>{

      if(
        !organizationId ||
        !assessmentId
      ){
        return
      }

      let active=true

      Promise.all([
        getAssessment(
          organizationId,
          assessmentId,
        ),

        getAssessmentExecution(
          organizationId,
          assessmentId,
        ),
      ])
        .then(
          ([
            assessmentResult,
            executionResult,
          ])=>{

            if(!active){
              return
            }

            setAssessment(
              assessmentResult,
            )

            setExecution(
              executionResult,
            )
          },
        )
        .catch(
          ()=>{

            if(active){
              setError(
                "Unable to load assessment workspace.",
              )
            }
          },
        )
        .finally(
          ()=>{

            if(active){
              setLoading(
                false,
              )
            }
          },
        )

      return ()=>{
        active=false
      }

    },
    [
      assessmentId,
      organizationId,
    ],
  )


  if(
    !organizationId ||
    !assessmentId
  ){
    return (
      <Alert severity="warning">
        An active organization and assessment are required.
      </Alert>
    )
  }


  if(loading){
    return (
      <Box
        sx={{
          display:"flex",
          justifyContent:"center",
          p:5,
        }}
      >
        <CircularProgress />
      </Box>
    )
  }


  if(error){
    return (
      <Alert severity="error">
        {error}
      </Alert>
    )
  }


  if(
    !assessment ||
    !execution
  ){
    return (
      <Alert severity="warning">
        Assessment data unavailable.
      </Alert>
    )
  }


  return (
    <Stack spacing={3}>
      <AssessmentWorkspaceHeader
        assessment={assessment}
        onBack={
          ()=>navigate(
            "/assessments",
          )
        }
      />

      <AssessmentWorkspaceContainer
        organizationId={organizationId}
        assessmentId={assessmentId}
        execution={execution}
      />
    </Stack>
  )
}

export default function AssessmentWorkspacePage() {
  const { context } = useArtySession()
  const { assessmentId = '' } = useParams<{ assessmentId: string }>()
  return <AssessmentWorkspaceSession key={JSON.stringify([assessmentId, context])} />
}
