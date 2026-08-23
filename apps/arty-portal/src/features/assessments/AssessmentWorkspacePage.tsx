import {
  useEffect,
  useState,
} from 'react'

import {
  Alert,
  Box,
  CircularProgress,
  Stack,
} from '@mui/material'

import {
  useNavigate,
  useParams,
} from 'react-router-dom'

import {
  getAssessment,
  type AssessmentDetail,
} from '../../services/api/assessments'

import {
  getAssessmentExecution,
  type AssessmentExecutionWorkspace,
} from '../../services/api/assessmentExecution'

import {
  getAssessmentWorkspace,
  type AssessmentWorkspaceReadModel,
} from '../../services/api/assessmentWorkspace'

import {
  useArtySession,
} from '../../auth/ArtySessionContext'

import {
  AssessmentWorkspaceNavigation,
} from './components/workspace/AssessmentWorkspaceNavigation'

import AssessmentWorkspaceHeader from './components/AssessmentWorkspaceHeader'
import AssessmentWorkspaceOverview from './components/workspace/AssessmentWorkspaceOverview'
import AssessmentRequirementsPanel from './components/workspace/AssessmentRequirementsPanel'
import AssessmentWorkspaceSectionPanel from './components/workspace/AssessmentWorkspaceSectionPanel'



export default function AssessmentWorkspacePage() {

  const navigate = useNavigate()

  const {
    assessmentId = '',
  } = useParams<{
    assessmentId: string
  }>()

  const {
    context,
  } = useArtySession()

  const organizationId =
    context?.targetOrganizationId ?? ''

  const [
    assessment,
    setAssessment,
  ] =
    useState<AssessmentDetail | null>(null)

  const [
    execution,
    setExecution,
  ] =
    useState<AssessmentExecutionWorkspace | null>(null)

  const [
    workspace,
    setWorkspace,
  ] =
    useState<AssessmentWorkspaceReadModel | null>(null)

  const [
    section,
    setSection,
  ] =
    useState<
      | 'overview'
      | 'requirements'
      | 'documents'
      | 'ssp'
      | 'evidence'
      | 'findings'
      | 'tasks'
      | 'history'
    >('overview')

  const [
    loading,
    setLoading,
  ] =
    useState(true)

  const [
    error,
    setError,
  ] =
    useState<string | null>(null)


  useEffect(() => {

    if (
      !organizationId ||
      !assessmentId
    ) {
      return
    }

    Promise.all([
      getAssessment(
        organizationId,
        assessmentId,
      ),
      getAssessmentExecution(
        organizationId,
        assessmentId,
      ),
      getAssessmentWorkspace(
        organizationId,
        assessmentId,
      ),
    ])
      .then(
        ([
          assessmentResult,
          executionResult,
          workspaceResult,
        ]) => {

          setAssessment(
            assessmentResult,
          )

          setExecution(
            executionResult,
          )

          setWorkspace(
            workspaceResult,
          )
        },
      )
      .catch(
        () => {
          setError(
            'Unable to load assessment workspace.',
          )
        },
      )
      .finally(
        () => {
          setLoading(false)
        },
      )

  }, [
    organizationId,
    assessmentId,
  ])


  if (loading) {
    return (
      <Box
        sx={{
          display:'flex',
          justifyContent:'center',
          p:5,
        }}
      >
        <CircularProgress />
      </Box>
    )
  }


  if (error) {
    return (
      <Alert severity="error">
        {error}
      </Alert>
    )
  }


  if (
    !assessment ||
    !execution
  ) {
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
        onBack={() =>
          navigate('/assessments')
        }
      />


      <AssessmentWorkspaceNavigation
        value={section}
        onChange={
          setSection
        }
      />


      {
        workspace && (
          <AssessmentWorkspaceOverview
            workspace={workspace}
          />
        )
      }

      {
        section === 'requirements' ||
        section === 'overview'
        ? (
          <AssessmentRequirementsPanel
            execution={execution}
          />
        )
        : (
          <AssessmentWorkspaceSectionPanel
            section={section}
          />
        )
      }
    </Stack>
  )
}
