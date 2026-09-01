import {
  useState,
} from 'react'

import {
  Alert,
  Button,
  Snackbar,
  Stack,
} from '@mui/material'

import {
  startAssessment,
} from '../../../../services/api/assessments'

import {
  transitionAssessmentWorkflow,
} from '../../../../services/api/assessmentWorkflow'

import {
  useAssessmentWorkspace,
} from './useAssessmentWorkspace'

import {
  useWorkspaceCapabilities,
} from '../../../shared/enterprise/hooks/useWorkspaceCapabilities'

type PendingAction =
  | 'start'
  | 'qa'
  | null

export default function AssessmentWorkspaceActionToolbar() {
  const {
    workspace,
    organizationId,
    assessmentId,
    setSection,
    refreshWorkspace,
  } =
    useAssessmentWorkspace()

  const {
    can,
  } =
    useWorkspaceCapabilities()


  const [
    pendingAction,
    setPendingAction,
  ] =
    useState<PendingAction>(
      null,
    )

  const [
    error,
    setError,
  ] =
    useState<string | null>(
      null,
    )

  const handleStartAssessment =
    async () => {
      if (
        !workspace.actions
          .canStartAssessment ||
        pendingAction !==
          null
      ) {
        return
      }

      setPendingAction(
        'start',
      )

      setError(
        null,
      )

      try {
        await startAssessment(
          organizationId,
          assessmentId,
          workspace.assessment
            .concurrencyToken,
        )

        refreshWorkspace()
      } catch {
        setError(
          'Unable to start the assessment. Reload the workspace and verify preparation approval before retrying.',
        )
      } finally {
        setPendingAction(
          null,
        )
      }
    }

  const handleSendToQa =
    async () => {
      if (
        !workspace.actions
          .canSendToQa ||
        pendingAction !==
          null
      ) {
        return
      }

      setPendingAction(
        'qa',
      )

      setError(
        null,
      )

      try {
        await transitionAssessmentWorkflow(
          organizationId,
          assessmentId,
          {
            expectedConcurrencyToken:
              workspace.assessment
                .concurrencyToken,
            targetState:
              'UnderReview',
            reason:
              'Submitted to QA from the Assessment workspace.',
            comment:
              null,
          },
        )

        refreshWorkspace()
      } catch {
        setError(
          'Unable to send the assessment to QA. Reload the workspace and retry.',
        )
      } finally {
        setPendingAction(
          null,
        )
      }
    }

  const handleOpenClosure =
    () => {
      if (
        !workspace.actions
          .canCloseAssessment ||
        pendingAction !==
          null
      ) {
        return
      }

      setSection(
        'closure',
      )
    }

  const canManageAssessments =
    can('canManageAssessments')


  return (
    <>
      <Stack
        direction="row"
        spacing={1}
        sx={{
          flexWrap:
            'wrap',
          rowGap:
            1,
        }}
      >
        <Button
          variant="contained"
          disabled={
            !canManageAssessments ||
            !workspace.actions
              .canStartAssessment ||
            pendingAction !==
              null
          }
          aria-busy={
            pendingAction ===
            'start'
          }
          onClick={
            handleStartAssessment
          }
        >
          Start Assessment
        </Button>

        <Button
          variant="outlined"
          disabled={
            !canManageAssessments ||
            !workspace.actions
              .canSendToQa ||
            pendingAction !==
              null
          }
          aria-busy={
            pendingAction ===
            'qa'
          }
          onClick={
            handleSendToQa
          }
        >
          Send to QA
        </Button>

        <Button
          variant="outlined"
          disabled={
            !canManageAssessments ||
            !workspace.actions
              .canCloseAssessment ||
            pendingAction !==
              null
          }
          onClick={
            handleOpenClosure
          }
        >
          Close Assessment
        </Button>
      </Stack>

      <Snackbar
        open={
          error !== null
        }
        autoHideDuration={
          7000
        }
        onClose={() =>
          setError(
            null,
          )
        }
        anchorOrigin={{
          vertical:
            'bottom',
          horizontal:
            'center',
        }}
      >
        <Alert
          severity="error"
          variant="filled"
          onClose={() =>
            setError(
              null,
            )
          }
        >
          {error}
        </Alert>
      </Snackbar>
    </>
  )
}
