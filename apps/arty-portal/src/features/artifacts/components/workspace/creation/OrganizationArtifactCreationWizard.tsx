import {
  useEffect,
  useMemo,
  useRef,
  useState,
} from 'react'

import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  CircularProgress,
  Divider,
  Stack,
  Step,
  StepLabel,
  Stepper,
  Typography,
} from '@mui/material'

import {
  createOrganizationArtifact,
} from '../../../../../services/api/organizationArtifacts'

import {
  getFrameworkVersion,
  listFrameworks,
} from '../../../../../services/api/frameworks'

import type {
  FrameworkSummary,
} from '../../../../../services/api/frameworks'

import {
  listAssessments,
} from '../../../../../services/api/assessments'

import type {
  AssessmentSummary,
} from '../../../../../services/api/assessments'

import type {
  ArtifactApplicabilityDefinition,
} from '../../../../../services/api/artifactApplicabilityConfiguration'

import type {
  ArtifactTypeDefinition,
} from '../../../models/artifactTypeSettingsModel'

import {
  ArtifactTypeSettingsService,
} from '../../../services/artifactTypeSettingsService'

import {
  ArtifactApplicabilitySettingsService,
} from '../../../services/artifactApplicabilitySettingsService'

import {
  buildOrganizationArtifactCreateRequest,
  emptyOrganizationArtifactCreationDraft,
  organizationArtifactCreationStepError,
  organizationArtifactCreationSteps,
} from '../../../models/organizationArtifactCreationModel'

import type {
  OrganizationArtifactCreationDraft,
} from '../../../models/organizationArtifactCreationModel'

import {
  flattenFrameworkObjectives,
} from './ArtifactObjectiveSelectorModel'

import type {
  ArtifactFrameworkOption,
  ArtifactObjectiveOption,
} from './ArtifactObjectiveSelectorModel'

import OrganizationArtifactApplicabilityStep from './OrganizationArtifactApplicabilityStep'
import OrganizationArtifactAssessmentsStep from './OrganizationArtifactAssessmentsStep'
import OrganizationArtifactBasicDetailsStep from './OrganizationArtifactBasicDetailsStep'
import OrganizationArtifactCollectionStep from './OrganizationArtifactCollectionStep'
import OrganizationArtifactMappingsStep from './OrganizationArtifactMappingsStep'
import OrganizationArtifactReviewStep from './OrganizationArtifactReviewStep'

type Props = {
  organizationId: string
  onCancel: () => void
  onCreated: (
    artifactId: string,
  ) => void
}

function mutationMessage(
  caught: unknown,
) {
  if (
    typeof caught ===
      'object' &&
    caught !== null &&
    'response' in caught
  ) {
    const response =
      (
        caught as {
          response?: {
            data?: {
              error?: string
              detail?: string
              title?: string
            }
          }
        }
      ).response

    return (
      response?.data?.error ??
      response?.data?.detail ??
      response?.data?.title ??
      'Unable to create the Organization Artifact.'
    )
  }

  return caught instanceof
    Error
    ? caught.message
    : 'Unable to create the Organization Artifact.'
}

function SummaryCard(
  props: {
    draft:
      OrganizationArtifactCreationDraft
  },
) {
  return (
    <Card
      variant="outlined"
      sx={{
        position: {
          xl:
            'sticky',
        },
        top: {
          xl:
            16,
        },
      }}
    >
      <CardContent>
        <Stack spacing={1.5}>
          <Typography
            variant="overline"
            color="text.secondary"
          >
            Artifact Summary
          </Typography>

          <Typography
            variant="subtitle1"
            sx={{
              fontWeight:
                800,
            }}
          >
            {
              props.draft.name ||
              'New Organization Artifact'
            }
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
          >
            {
              props.draft
                .artifactTypeName ||
              'Artifact Type not selected'
            }
          </Typography>

          <Divider />

          <div>
            <Typography
              variant="caption"
              color="text.secondary"
            >
              Framework
            </Typography>

            <Typography
              variant="body2"
              sx={{
                fontWeight:
                  700,
              }}
            >
              {
                props.draft
                  .frameworkName ||
                'Not selected'
              }
            </Typography>
          </div>

          <div>
            <Typography
              variant="caption"
              color="text.secondary"
            >
              Objectives
            </Typography>

            <Typography
              variant="body2"
              sx={{
                fontWeight:
                  700,
              }}
            >
              {props.draft.objectives.length} mapped
            </Typography>
          </div>

          <div>
            <Typography
              variant="caption"
              color="text.secondary"
            >
              Applicability
            </Typography>

            <Typography
              variant="body2"
              sx={{
                fontWeight:
                  700,
              }}
            >
              {
                Object.keys(
                  props.draft
                    .applicability,
                ).length
              } field(s)
            </Typography>
          </div>

          <div>
            <Typography
              variant="caption"
              color="text.secondary"
            >
              Collection
            </Typography>

            <Typography
              variant="body2"
              sx={{
                fontWeight:
                  700,
              }}
            >
              {
                props.draft
                  .collectionMethod
              }
            </Typography>
          </div>

          <div>
            <Typography
              variant="caption"
              color="text.secondary"
            >
              Assessments
            </Typography>

            <Typography
              variant="body2"
              sx={{
                fontWeight:
                  700,
              }}
            >
              {props.draft.assessmentIds.length} selected
            </Typography>
          </div>
        </Stack>
      </CardContent>
    </Card>
  )
}

export default function OrganizationArtifactCreationWizard(
  props: Props,
) {
  const [
    draft,
    setDraft,
  ] =
    useState<
      OrganizationArtifactCreationDraft
    >(
      emptyOrganizationArtifactCreationDraft,
    )

  const [
    activeStep,
    setActiveStep,
  ] =
    useState(
      0,
    )

  const [
    artifactTypes,
    setArtifactTypes,
  ] =
    useState<
      ArtifactTypeDefinition[]
    >([])

  const [
    frameworks,
    setFrameworks,
  ] =
    useState<
      FrameworkSummary[]
    >([])

  const [
    applicabilityDefinitions,
    setApplicabilityDefinitions,
  ] =
    useState<
      ArtifactApplicabilityDefinition[]
    >([])

  const [
    assessments,
    setAssessments,
  ] =
    useState<
      AssessmentSummary[]
    >([])

  const [
    objectiveOptions,
    setObjectiveOptions,
  ] =
    useState<
      ArtifactObjectiveOption[]
    >([])

  const [
    catalogLoading,
    setCatalogLoading,
  ] =
    useState(
      false,
    )

  const [
    objectiveLoading,
    setObjectiveLoading,
  ] =
    useState(
      false,
    )

  const [
    loadError,
    setLoadError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const [
    objectiveError,
    setObjectiveError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const [
    stepError,
    setStepError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const [
    submitting,
    setSubmitting,
  ] =
    useState(
      false,
    )

  const operationIdRef =
    useRef(
      crypto.randomUUID(),
    )

  const frameworkLoadSequence =
    useRef(
      0,
    )

  useEffect(
    () => {
      if (
        !props.organizationId
      ) {
        return
      }

      let cancelled =
        false

      const timer =
        window.setTimeout(
          () => {
            const load =
              async () => {
                setCatalogLoading(
                  true,
                )

                setLoadError(
                  null,
                )

                try {
                  const [
                    loadedTypes,
                    loadedFrameworks,
                    loadedApplicability,
                    loadedAssessments,
                  ] =
                    await Promise.all([
                      ArtifactTypeSettingsService
                        .listAvailableArtifactTypes(
                          props.organizationId,
                        ),

                      listFrameworks(
                        props.organizationId,
                      ),

                      ArtifactApplicabilitySettingsService
                        .listDefinitions(
                          props.organizationId,
                          false,
                          false,
                        ),

                      listAssessments(
                        props.organizationId,
                      ),
                    ])

                  if (cancelled) {
                    return
                  }

                  setArtifactTypes(
                    loadedTypes,
                  )

                  setFrameworks(
                    loadedFrameworks.filter(
                      framework =>
                        !framework
                          .isArchived,
                    ),
                  )

                  setApplicabilityDefinitions(
                    loadedApplicability,
                  )

                  setAssessments(
                    loadedAssessments,
                  )
                } catch (
                  caught
                ) {
                  if (!cancelled) {
                    setLoadError(
                      mutationMessage(
                        caught,
                      ),
                    )
                  }
                } finally {
                  if (!cancelled) {
                    setCatalogLoading(
                      false,
                    )
                  }
                }
              }

            void load()
          },
          0,
        )

      return () => {
        cancelled =
          true

        window.clearTimeout(
          timer,
        )
      }
    },
    [
      props.organizationId,
    ],
  )

  const frameworkOptions:
    ArtifactFrameworkOption[] =
    frameworks
      .filter(
        framework =>
          Boolean(
            framework
              .currentPublishedVersionId,
          ),
      )
      .map(
        framework => ({
          id:
            framework.id,

          name:
            framework.name,

          versionId:
            framework
              .currentPublishedVersionId,

          versionLabel:
            null,
        }),
      )
      .sort(
        (
          left,
          right,
        ) =>
          left.name.localeCompare(
            right.name,
          ),
      )

  const eligibleAssessments =
    useMemo(
      () =>
        assessments
          .filter(
            assessment =>
              !assessment
                .isFinalized &&
              Boolean(
                draft.frameworkId,
              ) &&
              Boolean(
                draft.frameworkVersionId,
              ) &&
              assessment.frameworkId ===
                draft.frameworkId &&
              assessment.frameworkVersionId ===
                draft.frameworkVersionId,
          )
          .sort(
            (
              left,
              right,
            ) =>
              left.name.localeCompare(
                right.name,
              ),
          ),
      [
        assessments,
        draft.frameworkId,
        draft.frameworkVersionId,
      ],
    )

  async function changeFramework(
    frameworkId:
      string | null,
  ) {
    const sequence =
      ++frameworkLoadSequence
        .current

    setObjectiveError(
      null,
    )

    setObjectiveOptions(
      [],
    )

    setDraft(
      current => ({
        ...current,

        frameworkId,

        frameworkName:
          frameworkId
            ? (
                frameworks.find(
                  framework =>
                    framework.id ===
                    frameworkId,
                )?.name ??
                ''
              )
            : '',

        frameworkVersionId:
          null,

        frameworkVersionLabel:
          '',

        objectives:
          [],

        assessmentIds:
          [],
      }),
    )

    if (!frameworkId) {
      return
    }

    const framework =
      frameworks.find(
        candidate =>
          candidate.id ===
          frameworkId,
      )

    if (
      !framework
        ?.currentPublishedVersionId
    ) {
      setObjectiveError(
        'The selected Framework does not have a current published version.',
      )

      return
    }

    setObjectiveLoading(
      true,
    )

    try {
      const version =
        await getFrameworkVersion(
          props.organizationId,
          framework.id,
          framework
            .currentPublishedVersionId,
        )

      if (
        sequence !==
        frameworkLoadSequence
          .current
      ) {
        return
      }

      const objectives =
        flattenFrameworkObjectives(
          version,
        )

      if (
        objectives.length ===
        0
      ) {
        setObjectiveError(
          'The selected published Framework Version does not expose assessable Objectives.',
        )
      }

      setObjectiveOptions(
        objectives,
      )

      setDraft(
        current => ({
          ...current,

          frameworkId:
            framework.id,

          frameworkName:
            framework.name,

          frameworkVersionId:
            version.id,

          frameworkVersionLabel:
            version.versionLabel,

          objectives:
            [],

          assessmentIds:
            [],
        }),
      )
    } catch (
      caught
    ) {
      if (
        sequence ===
        frameworkLoadSequence
          .current
      ) {
        setObjectiveError(
          caught instanceof
            Error
            ? caught.message
            : 'Unable to load the selected Framework Version.',
        )
      }
    } finally {
      if (
        sequence ===
        frameworkLoadSequence
          .current
      ) {
        setObjectiveLoading(
          false,
        )
      }
    }
  }

  const currentStep =
    organizationArtifactCreationSteps[
      activeStep
    ]

  function next() {
    const error =
      organizationArtifactCreationStepError(
        draft,
        currentStep,
      )

    if (error) {
      setStepError(
        error,
      )

      return
    }

    if (
      currentStep ===
        'Framework & Objectives' &&
      objectiveError
    ) {
      setStepError(
        objectiveError,
      )

      return
    }

    setStepError(
      null,
    )

    setActiveStep(
      current =>
        Math.min(
          current + 1,
          organizationArtifactCreationSteps.length -
            1,
        ),
    )
  }

  function back() {
    setStepError(
      null,
    )

    setActiveStep(
      current =>
        Math.max(
          0,
          current - 1,
        ),
    )
  }

  async function submit() {
    const error =
      organizationArtifactCreationStepError(
        draft,
        'Review & Create',
      )

    if (error) {
      setStepError(
        error,
      )

      return
    }

    setSubmitting(
      true,
    )

    setStepError(
      null,
    )

    try {
      const created =
        await createOrganizationArtifact(
          props.organizationId,
          buildOrganizationArtifactCreateRequest(
            draft,
            operationIdRef.current,
          ),
        )

      props.onCreated(
        created.artifactId,
      )
    } catch (
      caught
    ) {
      setStepError(
        mutationMessage(
          caught,
        ),
      )
    } finally {
      setSubmitting(
        false,
      )
    }
  }

  function renderCurrentStep() {
    switch (
      currentStep
    ) {
      case 'Basic Details':
        return (
          <OrganizationArtifactBasicDetailsStep
            draft={
              draft
            }
            artifactTypes={
              artifactTypes
            }
            loading={
              catalogLoading
            }
            onChange={
              setDraft
            }
          />
        )

      case 'Framework & Objectives':
        return (
          <OrganizationArtifactMappingsStep
            draft={
              draft
            }
            frameworkOptions={
              frameworkOptions
            }
            objectiveOptions={
              objectiveOptions
            }
            frameworkLoading={
              catalogLoading
            }
            objectiveLoading={
              objectiveLoading
            }
            objectiveError={
              objectiveError
            }
            onFrameworkChange={
              changeFramework
            }
            onChange={
              setDraft
            }
          />
        )

      case 'Applicability':
        return (
          <OrganizationArtifactApplicabilityStep
            draft={
              draft
            }
            definitions={
              applicabilityDefinitions
            }
            onChange={
              setDraft
            }
          />
        )

      case 'Collection':
        return (
          <OrganizationArtifactCollectionStep
            draft={
              draft
            }
            onChange={
              setDraft
            }
          />
        )

      case 'Assessments Using':
        return (
          <OrganizationArtifactAssessmentsStep
            draft={
              draft
            }
            eligibleAssessments={
              eligibleAssessments
            }
            onChange={
              setDraft
            }
          />
        )

      case 'Review & Create':
        return (
          <OrganizationArtifactReviewStep
            draft={
              draft
            }
            applicabilityDefinitions={
              applicabilityDefinitions
            }
            assessments={
              assessments
            }
          />
        )
    }
  }

  return (
    <Stack spacing={2.5}>
      <Stepper
        activeStep={
          activeStep
        }
        alternativeLabel
        sx={{
          display: {
            xs:
              'none',
            md:
              'flex',
          },
        }}
      >
        {organizationArtifactCreationSteps.map(
          step => (
            <Step key={step}>
              <StepLabel>
                {step}
              </StepLabel>
            </Step>
          ),
        )}
      </Stepper>

      <Typography
        variant="caption"
        color="text.secondary"
        sx={{
          display: {
            xs:
              'block',
            md:
              'none',
          },
        }}
      >
        Step {activeStep + 1} of {organizationArtifactCreationSteps.length}: {currentStep}
      </Typography>

      {loadError && (
        <Alert severity="error">
          {loadError}
        </Alert>
      )}

      {stepError && (
        <Alert severity="error">
          {stepError}
        </Alert>
      )}

      <Box
        sx={{
          display:
            'grid',

          gridTemplateColumns: {
            xs:
              'minmax(0,1fr)',
            xl:
              'minmax(0,1fr) 320px',
          },

          gap:
            2.5,

          alignItems:
            'start',
        }}
      >
        <Card variant="outlined">
          <CardContent
            sx={{
              p: {
                xs:
                  2,
                md:
                  3,
              },
            }}
          >
            {renderCurrentStep()}
          </CardContent>
        </Card>

        <SummaryCard
          draft={
            draft
          }
        />
      </Box>

      <Divider />

      <Stack
        direction={{
          xs:
            'column-reverse',
          sm:
            'row',
        }}
        spacing={1}
        sx={{
          alignItems: {
            sm:
              'center',
          },
        }}
      >
        <Button
          disabled={
            submitting
          }
          onClick={
            props.onCancel
          }
        >
          Cancel
        </Button>

        <Box
          sx={{
            flex:
              1,
          }}
        />

        {activeStep >
          0 && (
          <Button
            disabled={
              submitting
            }
            onClick={
              back
            }
          >
            Back
          </Button>
        )}

        {activeStep <
          organizationArtifactCreationSteps.length -
            1 && (
          <Button
            variant="contained"
            disabled={
              submitting ||
              catalogLoading ||
              objectiveLoading ||
              Boolean(loadError)
            }
            onClick={
              next
            }
          >
            Next
          </Button>
        )}

        {activeStep ===
          organizationArtifactCreationSteps.length -
            1 && (
          <Button
            variant="contained"
            disabled={
              submitting ||
              catalogLoading ||
              Boolean(loadError)
            }
            startIcon={
              submitting
                ? (
                    <CircularProgress
                      size={16}
                      color="inherit"
                    />
                  )
                : undefined
            }
            onClick={() =>
              void submit()
            }
          >
            {
              submitting
                ? 'Creating Artifact...'
                : 'Create Organization Artifact'
            }
          </Button>
        )}
      </Stack>
    </Stack>
  )
}
