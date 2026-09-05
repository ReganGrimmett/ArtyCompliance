import {
  useEffect,
  useRef,
  useState,
} from 'react'

import {
  Alert,
  Box,
  Button,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Divider,
  Stack,
  Step,
  StepLabel,
  Stepper,
} from '@mui/material'

import {
  getFramework,
  getFrameworkVersion,
  listFrameworks,
} from '../../../../../services/api/frameworks'

import {
  hasAssessmentObjectives,
  resolvePreferredFrameworkVersion,
} from '../../../../frameworks/frameworkCmmcPresentationModel'

import {
  ArtifactTypeSettingsService,
} from '../../../services/artifactTypeSettingsService'

import {
  artifactCreationStepError,
  artifactCreationSubmissionError,
  artifactDefinitionCreationStepsFor,
  emptyArtifactDefinitionCreationDraft,
} from '../../../models/artifactDefinitionCreationWizardModel'

import type {
  ArtifactCollectionMode,
  ArtifactDefinitionCreationDraft,
  ArtifactObjectiveMapping,
} from '../../../models/artifactDefinitionCreationWizardModel'

import type {
  ArtifactTypeDefinition,
} from '../../../models/artifactTypeSettingsModel'

import ArtifactAutomaticCollectionStep from './ArtifactAutomaticCollectionStep'
import ArtifactBasicDetailsStep from './ArtifactBasicDetailsStep'
import ArtifactMappingStep from './ArtifactMappingStep'
import ArtifactReviewCreateStep from './ArtifactReviewCreateStep'
import ArtifactSummaryPanel from './ArtifactSummaryPanel'

import {
  flattenFrameworkObjectives,
} from './ArtifactObjectiveSelectorModel'

import type {
  ArtifactFrameworkOption,
  ArtifactObjectiveOption,
} from './ArtifactObjectiveSelectorModel'

type Props = {
  open: boolean
  organizationId: string
  mode?:
    | 'create'
    | 'edit'
  initialValue?:
    ArtifactDefinitionCreationDraft
  onClose: () => void
  onSubmit: (
    draft:
      ArtifactDefinitionCreationDraft,
  ) => Promise<void>
}

function cloneDraft(
  value?:
    ArtifactDefinitionCreationDraft,
): ArtifactDefinitionCreationDraft {
  const source =
    value ??
    emptyArtifactDefinitionCreationDraft()

  return {
    identity: {
      ...source.identity,
    },

    mappings: {
      frameworkId:
        source.mappings
          .frameworkId,

      objectiveMappings:
        source.mappings
          .objectiveMappings.map(
            mapping => ({
              ...mapping,
            }),
          ),
    },

    collection: {
      mode:
        source.collection.mode,

      manual: {
        ...source.collection.manual,
      },

      automatic: {
        ...source.collection.automatic,
      },
    },

    governance: {
      ...source.governance,
    },
  }
}

function objectiveMappingFromOption(
  objective:
    ArtifactObjectiveOption,
): ArtifactObjectiveMapping {
  return {
    objectiveNodeId:
      objective.id,
    frameworkNodeId:
      objective.frameworkNodeId,
    frameworkVersionId:
      objective.frameworkVersionId,
    code:
      objective.code,
    title:
      objective.title,
    controlCode:
      objective.controlCode ??
      null,
    controlTitle:
      objective.controlTitle ??
      null,
    domainTitle:
      objective.domainTitle ??
      null,
  }
}

export default function ArtifactDefinitionCreationWizard(
  props: Props,
) {
  const [
    values,
    setValues,
  ] =
    useState<
      ArtifactDefinitionCreationDraft
    >(
      () =>
        cloneDraft(
          props.initialValue,
        ),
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
    artifactTypesLoading,
    setArtifactTypesLoading,
  ] =
    useState(
      false,
    )

  const [
    frameworkOptions,
    setFrameworkOptions,
  ] =
    useState<
      ArtifactFrameworkOption[]
    >([])

  const [
    frameworkLoading,
    setFrameworkLoading,
  ] =
    useState(
      false,
    )

  const [
    objectiveOptions,
    setObjectiveOptions,
  ] =
    useState<
      ArtifactObjectiveOption[]
    >([])

  const [
    objectiveLoading,
    setObjectiveLoading,
  ] =
    useState(
      false,
    )

  const [
    objectiveLoadError,
    setObjectiveLoadError,
  ] =
    useState<
      string | null
    >(
      null,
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

  const frameworkLoadSequence =
    useRef(
      0,
    )

  const steps =
    artifactDefinitionCreationStepsFor(
      values,
    )

  useEffect(
    () => {
      if (
        !props.open ||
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
                setLoadError(
                  null,
                )

                setObjectiveLoadError(
                  null,
                )

                setArtifactTypesLoading(
                  true,
                )

                setFrameworkLoading(
                  true,
                )

                const requestedFrameworkId =
                  props.initialValue
                    ?.mappings
                    .frameworkId ??
                  null

                const requestedMappings =
                  props.initialValue
                    ?.mappings
                    .objectiveMappings ??
                  []

                const requestedVersionId =
                  requestedMappings[0]
                    ?.frameworkVersionId ??
                  null

                try {
                  const [
                    loadedArtifactTypes,
                    frameworkSummaries,
                  ] =
                    await Promise.all([
                      ArtifactTypeSettingsService
                        .listAvailableArtifactTypes(
                          props.organizationId,
                        ),

                      listFrameworks(
                        props.organizationId,
                      ),
                    ])

                  if (cancelled) {
                    return
                  }

                  setArtifactTypes(
                    loadedArtifactTypes,
                  )

                  setValues(
                    current => {
                      const matchingType =
                        loadedArtifactTypes.find(
                          artifactType =>
                            artifactType.stableKey ===
                            current.identity
                              .artifactTypeKey,
                        )

                      if (!matchingType) {
                        return current
                      }

                      return {
                        ...current,
                        identity: {
                          ...current.identity,
                          artifactTypeName:
                            matchingType.name,
                        },
                      }
                    },
                  )

                  const availableFrameworks =
                    frameworkSummaries
                      .filter(
                        framework =>
                          !framework.isArchived ||
                          framework.id ===
                            requestedFrameworkId,
                      )

                  const resolved =
                    await Promise.all(
                      availableFrameworks
                        .map(
                          async framework => {
                            try {
                              const detail =
                                await getFramework(
                                  props.organizationId,
                                  framework.id,
                                )

                              if (
                                framework.id ===
                                  requestedFrameworkId &&
                                requestedVersionId
                              ) {
                                const storedVersion =
                                  detail.versions.find(
                                    version =>
                                      version.id ===
                                      requestedVersionId,
                                  )

                                return {
                                  id:
                                    framework.id,
                                  name:
                                    framework.name,
                                  versionId:
                                    requestedVersionId,
                                  versionLabel:
                                    storedVersion
                                      ?.versionLabel ??
                                    'Stored version',
                                } satisfies
                                  ArtifactFrameworkOption
                              }

                              const preferred =
                                await resolvePreferredFrameworkVersion(
                                  detail,
                                  versionId =>
                                    getFrameworkVersion(
                                      props.organizationId,
                                      detail.id,
                                      versionId,
                                    ),
                                )

                              return {
                                id:
                                  framework.id,
                                name:
                                  framework.name,
                                versionId:
                                  preferred?.id ??
                                  null,
                                versionLabel:
                                  preferred
                                    ?.versionLabel ??
                                  null,
                              } satisfies
                                ArtifactFrameworkOption
                            } catch {
                              return {
                                id:
                                  framework.id,
                                name:
                                  framework.name,
                                versionId:
                                  null,
                                versionLabel:
                                  null,
                              } satisfies
                                ArtifactFrameworkOption
                            }
                          },
                        ),
                    )

                  if (cancelled) {
                    return
                  }

                  setFrameworkOptions(
                    resolved.sort(
                      (
                        left,
                        right,
                      ) =>
                        left.name.localeCompare(
                          right.name,
                          undefined,
                          {
                            sensitivity:
                              'base',
                          },
                        ),
                    ),
                  )

                  if (
                    requestedFrameworkId &&
                    requestedVersionId
                  ) {
                    const sequence =
                      ++frameworkLoadSequence
                        .current

                    setObjectiveLoading(
                      true,
                    )

                    try {
                      const version =
                        await getFrameworkVersion(
                          props.organizationId,
                          requestedFrameworkId,
                          requestedVersionId,
                        )

                      if (
                        cancelled ||
                        sequence !==
                          frameworkLoadSequence
                            .current
                      ) {
                        return
                      }

                      if (
                        !hasAssessmentObjectives(
                          version,
                        )
                      ) {
                        setObjectiveLoadError(
                          'The stored Framework version does not expose assessment Objectives.',
                        )

                        return
                      }

                      const objectives =
                        flattenFrameworkObjectives(
                          version,
                        )

                      setObjectiveOptions(
                        objectives,
                      )

                      const missingMappings =
                        requestedMappings
                          .filter(
                            mapping =>
                              !objectives.some(
                                objective =>
                                  objective.id ===
                                  mapping.objectiveNodeId,
                              ),
                          )

                      if (
                        missingMappings.length >
                        0
                      ) {
                        setObjectiveLoadError(
                          `Unable to resolve ${missingMappings.length} stored Objective mapping(s) against the exact Framework version. Remap the Artifact before saving.`,
                        )
                      }

                      setValues(
                        current => ({
                          ...current,

                          mappings: {
                            ...current.mappings,

                            objectiveMappings:
                              current.mappings
                                .objectiveMappings.map(
                                  mapping => {
                                    const objective =
                                      objectives.find(
                                        candidate =>
                                          candidate.id ===
                                          mapping.objectiveNodeId,
                                      )

                                    return objective
                                      ? objectiveMappingFromOption(
                                          objective,
                                        )
                                      : mapping
                                  },
                                ),
                          },
                        }),
                      )
                    } catch (
                      caught
                    ) {
                      if (
                        !cancelled &&
                        sequence ===
                          frameworkLoadSequence
                            .current
                      ) {
                        setObjectiveLoadError(
                          caught instanceof
                            Error
                            ? caught.message
                            : 'Unable to load the stored Framework Objective mappings.',
                        )
                      }
                    } finally {
                      if (
                        !cancelled &&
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
                } catch (
                  caught
                ) {
                  if (
                    !cancelled
                  ) {
                    setLoadError(
                      caught instanceof
                        Error
                        ? caught.message
                        : 'Unable to load Artifact creation catalogs.',
                    )
                  }
                } finally {
                  if (
                    !cancelled
                  ) {
                    setArtifactTypesLoading(
                      false,
                    )

                    setFrameworkLoading(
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
      props.initialValue,
      props.open,
      props.organizationId,
    ],
  )

  const selectedArtifactType =
    artifactTypes.find(
      artifactType =>
        artifactType.stableKey ===
        values.identity
          .artifactTypeKey,
    ) ??
    null

  const selectedFramework =
    frameworkOptions.find(
      framework =>
        framework.id ===
        values.mappings
          .frameworkId,
    ) ??
    null

  async function changeFramework(
    frameworkId:
      string | null,
  ) {
    const sequence =
      ++frameworkLoadSequence
        .current

    setObjectiveLoadError(
      null,
    )

    setObjectiveOptions(
      [],
    )

    setValues(
      current => ({
        ...current,

        mappings: {
          frameworkId,
          objectiveMappings:
            [],
        },
      }),
    )

    if (!frameworkId) {
      setObjectiveLoading(
        false,
      )

      return
    }

    const framework =
      frameworkOptions.find(
        candidate =>
          candidate.id ===
          frameworkId,
      )

    if (
      !framework?.versionId
    ) {
      setObjectiveLoadError(
        'The selected Framework does not have an available published version.',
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
          frameworkId,
          framework.versionId,
        )

      if (
        sequence !==
        frameworkLoadSequence
          .current
      ) {
        return
      }

      if (
        !hasAssessmentObjectives(
          version,
        )
      ) {
        setObjectiveLoadError(
          'The selected Framework version does not expose assessment Objectives.',
        )

        return
      }

      setObjectiveOptions(
        flattenFrameworkObjectives(
          version,
        ),
      )
    } catch (
      caught
    ) {
      if (
        sequence ===
        frameworkLoadSequence
          .current
      ) {
        setObjectiveLoadError(
          caught instanceof
            Error
            ? caught.message
            : 'Unable to load Framework Objectives.',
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

  function requestCollectionMode(
    mode:
      ArtifactCollectionMode,
  ) {
    setStepError(
      null,
    )

    setValues(
      current => ({
        ...current,

        collection: {
          ...current.collection,
          mode,
        },
      }),
    )
  }

  function next() {
    const currentStep =
      steps[
        activeStep
      ]

    if (
      currentStep ===
        'Framework & Objective Mappings' &&
      objectiveLoadError
    ) {
      setStepError(
        objectiveLoadError,
      )

      return
    }

    const error =
      artifactCreationStepError(
        values,
        currentStep,
      )

    if (
      error &&
      currentStep !==
        'Review & Create'
    ) {
      setStepError(
        error,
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
          steps.length -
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
          current - 1,
          0,
        ),
    )
  }

  async function submit() {
    const error =
      artifactCreationSubmissionError(
        values,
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
      await props.onSubmit(
        values,
      )
    } catch (
      caught
    ) {
      setStepError(
        caught instanceof
          Error
          ? caught.message
          : (
              props.mode ===
              'edit'
                ? 'Unable to save the Organization Artifact.'
                : 'Unable to create the Organization Artifact.'
            ),
      )
    } finally {
      setSubmitting(
        false,
      )
    }
  }

  const currentStep =
    steps[
      activeStep
    ]

  const editMode =
    props.mode ===
    'edit'

  return (
    <Dialog
      open={props.open}
      onClose={
        submitting
          ? undefined
          : props.onClose
      }
      fullWidth
      maxWidth="xl"
    >
      <DialogTitle>
        {editMode
          ? 'Edit Organization Artifact'
          : 'Create New Organization Artifact'}
      </DialogTitle>

      <Divider />

      <DialogContent>
        <Stack spacing={2.5}>
          <Stepper
            activeStep={
              activeStep
            }
            alternativeLabel
          >
            {steps.map(
              step => (
                <Step key={step}>
                  <StepLabel>
                    {step}
                  </StepLabel>
                </Step>
              ),
            )}
          </Stepper>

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
                  'minmax(0, 1fr)',
                lg:
                  'minmax(0, 1fr) 300px',
              },
              gap:
                2.5,
              alignItems:
                'start',
            }}
          >
            <Box
              sx={{
                minWidth:
                  0,
              }}
            >
              {currentStep ===
                'Basic Details' && (
                <ArtifactBasicDetailsStep
                  values={
                    values
                  }
                  artifactTypes={
                    artifactTypes
                  }
                  artifactTypesLoading={
                    artifactTypesLoading
                  }
                  onChange={
                    setValues
                  }
                  onCollectionModeRequest={
                    requestCollectionMode
                  }
                />
              )}

              {currentStep ===
                'Framework & Objective Mappings' && (
                <ArtifactMappingStep
                  values={
                    values
                  }
                  frameworkOptions={
                    frameworkOptions
                  }
                  frameworkLoading={
                    frameworkLoading
                  }
                  objectiveOptions={
                    objectiveOptions
                  }
                  objectiveLoading={
                    objectiveLoading
                  }
                  objectiveLoadError={
                    objectiveLoadError
                  }
                  onFrameworkChange={
                    changeFramework
                  }
                  onChange={
                    setValues
                  }
                />
              )}

              {currentStep ===
                'Automatic Collection Setup' && (
                <ArtifactAutomaticCollectionStep
                  values={
                    values
                  }
                  onChange={
                    setValues
                  }
                />
              )}

              {currentStep ===
                'Review & Create' && (
                <ArtifactReviewCreateStep
                  values={
                    values
                  }
                  artifactType={
                    selectedArtifactType
                  }
                  framework={
                    selectedFramework
                  }
                />
              )}
            </Box>

            <ArtifactSummaryPanel
              values={
                values
              }
              framework={
                selectedFramework
              }
            />
          </Box>
        </Stack>
      </DialogContent>

      <Divider />

      <DialogActions>
        <Button
          disabled={
            submitting
          }
          onClick={
            props.onClose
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

        {activeStep > 0 && (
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
          steps.length -
            1 && (
          <Button
            variant="contained"
            disabled={
              submitting ||
              artifactTypesLoading ||
              frameworkLoading ||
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
          steps.length -
            1 && (
          <Button
            variant="contained"
            disabled={
              submitting ||
              Boolean(loadError)
            }
            onClick={() =>
              void submit()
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
          >
            {editMode
              ? 'Save Artifact Changes'
              : 'Create Organization Artifact'}
          </Button>
        )}
      </DialogActions>
    </Dialog>
  )
}