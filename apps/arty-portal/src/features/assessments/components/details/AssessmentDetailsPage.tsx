import {
  useCallback,
  useEffect,
  useState,
} from 'react'

import {
  Alert,
  Accordion,
  AccordionSummary,
  AccordionDetails,
  Box,
  CircularProgress,
  Stack,
  Typography,
} from '@mui/material'

import {
  useArtySession,
} from '../../../../auth/ArtySessionContext'

import {
  artyPermissions,
  hasPermission,
} from '../../../../auth/permissions'

import {
  getAssessment,
  type AssessmentDetail,
} from '../../../../services/api/assessments'

import AssessmentArtifactScopePanel from '../../AssessmentArtifactScopePanel'
import AssessmentApplicabilityPanel from '../../AssessmentApplicabilityPanel'
import AssessmentMetadataPanel from './AssessmentMetadataPanel'
import AssessmentConfigurationPanel from './AssessmentConfigurationPanel'
import AssessmentPointOfContactPanel from './AssessmentPointOfContactPanel'
import AssessmentResourcePanel from './AssessmentResourcePanel'

type Props = {
  organizationId: string
  assessmentId: string
  onChanged:
    () => void | Promise<void>
}

export default function AssessmentDetailsPage({
  organizationId,
  assessmentId,
  onChanged,
}: Props) {
  const {
    context,
  } =
    useArtySession()

  const [
    assessment,
    setAssessment,
  ] =
    useState<
      AssessmentDetail | null
    >(null)

  const [
    loading,
    setLoading,
  ] =
    useState(true)

  const [
    error,
    setError,
  ] =
    useState<string | null>(
      null,
    )

  const canManageAssessment =
    hasPermission(
      context?.permissions,
      artyPermissions
        .assessmentManage,
    )

  const canViewResources =
    hasPermission(
      context?.permissions,
      artyPermissions.workView,
    )

  const canAssignResources =
    hasPermission(
      context?.permissions,
      artyPermissions.workAssign,
    )

  const load =
    useCallback(
      async () => {
        setLoading(true)
        setError(null)

        try {
          const result =
            await getAssessment(
              organizationId,
              assessmentId,
            )

          setAssessment(
            result,
          )
        }
        catch {
          setAssessment(null)
          setError(
            'Assessment details could not be loaded.',
          )
        }
        finally {
          setLoading(false)
        }
      },
      [
        assessmentId,
        organizationId,
      ],
    )

  useEffect(
    () => {
      const timer =
        window.setTimeout(
          () => {
            void load()
          },
          0,
        )

      return () =>
        window.clearTimeout(
          timer,
        )
    },
    [
      load,
    ],
  )

  async function changed() {
    await load()
    await onChanged()
  }

  if (loading) {
    return (
      <Box
        sx={{
          display: 'flex',
          justifyContent: 'center',
          py: 8,
        }}
      >
        <CircularProgress />
      </Box>
    )
  }

  if (
    error ||
    !assessment
  ) {
    return (
      <Alert severity="error">
        {error ??
          'Assessment details are unavailable.'}
      </Alert>
    )
  }

  return (
    <Stack spacing={3}>
      <Box>
        <Typography
          variant="overline"
          color="text.secondary"
          sx={{
            fontWeight: 700,
            letterSpacing: 0.8,
          }}
        >
          Assessment Settings
        </Typography>

        <Typography
          variant="h5"
          sx={{
            fontWeight: 700,
          }}
        >
          {assessment.name}
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
          sx={{
            mt: 0.5,
          }}
        >
          Assessment metadata, configuration, provider resources, scope, technologies, and service agreements.
        </Typography>
      </Box>

      <AssessmentArtifactScopePanel
        organizationId={
          organizationId
        }
        assessmentId={
          assessmentId
        }
        assessmentConcurrencyToken={
          assessment
            .concurrencyToken
        }
        isFinalized={
          assessment.isFinalized
        }
        onChanged={
          async () => {
            await changed()
          }
        }
      />

      <Accordion>
        <AccordionSummary><Typography>Advanced: published-definition technology scope</Typography></AccordionSummary>
        <AccordionDetails>
          <Typography color="text.secondary" sx={{mb:2}}>Existing technology environment and Service Agreement selections are retained for immutable published Artifact definitions. Current Organization Artifact scope uses the Artifact Settings dropdowns above.</Typography>
          <AssessmentApplicabilityPanel organizationId={organizationId} assessmentId={assessmentId} assessmentConcurrencyToken={assessment.concurrencyToken} isFinalized={assessment.isFinalized} onChanged={changed}/>
        </AccordionDetails>
      </Accordion>
      <AssessmentMetadataPanel
        key={
          assessment.concurrencyToken
        }
        organizationId={
          organizationId
        }
        assessment={
          assessment
        }
        canManage={
          canManageAssessment
        }
        onSaved={
          async updated => {
            setAssessment(
              updated,
            )

            await onChanged()
          }
        }
      />
      <AssessmentConfigurationPanel
        key={`assessment-configuration-${assessment.concurrencyToken}`}
        organizationId={organizationId}
        assessmentId={assessmentId}
        canManage={canManageAssessment}
        isFinalized={assessment.isFinalized}
        onChanged={changed}
      />
      <AssessmentPointOfContactPanel
        organizationId={organizationId}
        assessmentId={assessmentId}
        canManage={canManageAssessment}
        isFinalized={assessment.isFinalized}
        onChanged={changed}
      />

      <AssessmentResourcePanel
        organizationId={
          organizationId
        }
        assessmentId={
          assessmentId
        }
        isFinalized={
          assessment.isFinalized
        }
        canView={
          canViewResources
        }
        canAssign={
          canAssignResources
        }
        onChanged={
          changed
        }
      />


    </Stack>
  )
}
