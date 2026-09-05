import {
  Alert,
  Box,
  Breadcrumbs,
  CircularProgress,
  Link,
  Stack,
  Typography,
} from '@mui/material'

import {
  useNavigate,
  useSearchParams,
} from 'react-router-dom'

import {
  useEffect,
  useState,
} from 'react'

import {
  useArtySession,
} from '../../../../auth/ArtySessionContext'

import {
  getArtifactDefinitionVersion,
  listArtifactDefinitions,
  listArtifactDefinitionVersions,
  tryGetArtifactDefinitionDraft,
} from '../../../../services/api/artifactDefinitions'

import {
  createArtifactWorkspaceDefinition,
  updateArtifactWorkspaceDefinition,
} from '../../models/artifactWorkspaceCommands'

import {
  mapArtifactDefinitionCreationDraft,
  mapArtifactDefinitionDraftToCreationDraft,
} from '../../models/artifactDefinitionCreationWizardModel'

import type {
  ArtifactDefinitionCreationDraft,
} from '../../models/artifactDefinitionCreationWizardModel'

import ArtifactDefinitionCreationWizard from './creation/ArtifactDefinitionCreationWizard'

type EditState = {
  concurrencyToken: string
  initialValue:
    ArtifactDefinitionCreationDraft
}

export default function ArtifactCreationPage() {
  const navigate =
    useNavigate()

  const [
    searchParams,
  ] =
    useSearchParams()

  const {
    context,
  } =
    useArtySession()

  const targetOrganizationId =
    context?.targetOrganizationId ??
    ''

  const providerActorOrganizationId =
    context?.accessPath ===
      'ProviderDelegated'
      ? (
          context.actorOrganizationId ??
          null
        )
      : null

  const definitionId =
    searchParams
      .get(
        'definitionId',
      )
      ?.trim() ??
    ''

  const editMode =
    Boolean(
      definitionId,
    )

  const [
    editState,
    setEditState,
  ] =
    useState<
      EditState | null
    >(
      null,
    )

  const [
    editLoading,
    setEditLoading,
  ] =
    useState(
      false,
    )

  const [
    editLoadError,
    setEditLoadError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const [
    mutationError,
    setMutationError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  useEffect(
    () => {
      if (
        !editMode ||
        !definitionId ||
        !targetOrganizationId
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
                setEditLoading(
                  true,
                )

                setEditLoadError(
                  null,
                )

                setEditState(
                  null,
                )

                try {
                  const definitions =
                    await listArtifactDefinitions(
                      targetOrganizationId,
                    )

                  if (cancelled) {
                    return
                  }

                  const registry =
                    definitions.find(
                      definition =>
                        definition.id ===
                        definitionId,
                    )

                  if (!registry) {
                    throw new Error(
                      'The Artifact Definition was not found in the active Organization.',
                    )
                  }

                  if (
                    registry.status
                      .trim()
                      .toLowerCase() ===
                    'retired'
                  ) {
                    throw new Error(
                      'Retired Artifact Definitions are historical and cannot be edited.',
                    )
                  }

                  const draftEnvelope =
                    await tryGetArtifactDefinitionDraft(
                      targetOrganizationId,
                      definitionId,
                    )

                  if (cancelled) {
                    return
                  }

                  if (draftEnvelope) {
                    setEditState({
                      concurrencyToken:
                        draftEnvelope
                          .concurrencyToken,

                      initialValue:
                        mapArtifactDefinitionDraftToCreationDraft(
                          draftEnvelope
                            .draft,
                        ),
                    })

                    return
                  }

                  if (
                    !registry
                      .currentPublishedVersionNumber
                  ) {
                    throw new Error(
                      'The Artifact Definition has neither an editable draft nor a published version to use as the edit baseline.',
                    )
                  }

                  const versions =
                    await listArtifactDefinitionVersions(
                      targetOrganizationId,
                      definitionId,
                    )

                  if (cancelled) {
                    return
                  }

                  const currentVersion =
                    versions.find(
                      version =>
                        version.versionNumber ===
                        registry
                          .currentPublishedVersionNumber,
                    )

                  if (!currentVersion) {
                    throw new Error(
                      'The current published Artifact Definition version could not be resolved.',
                    )
                  }

                  const versionEnvelope =
                    await getArtifactDefinitionVersion(
                      targetOrganizationId,
                      definitionId,
                      currentVersion.id,
                    )

                  if (cancelled) {
                    return
                  }

                  setEditState({
                    concurrencyToken:
                      registry
                        .concurrencyToken,

                    initialValue:
                      mapArtifactDefinitionDraftToCreationDraft(
                        versionEnvelope
                          .draft,
                      ),
                  })
                } catch (
                  caught
                ) {
                  if (
                    !cancelled
                  ) {
                    setEditLoadError(
                      caught instanceof
                        Error
                        ? caught.message
                        : 'Unable to load the Artifact Definition for editing.',
                    )
                  }
                } finally {
                  if (
                    !cancelled
                  ) {
                    setEditLoading(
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
      definitionId,
      editMode,
      targetOrganizationId,
    ],
  )

  const title =
    editMode
      ? 'Edit Organization Artifact'
      : 'Create New Organization Artifact'

  return (
    <Box
      sx={{
        width:
          '100%',
        maxWidth:
          1440,
        mx:
          'auto',
        px: {
          xs:
            2,
          md:
            3,
        },
        py:
          3,
      }}
    >
      <Stack spacing={2.5}>
        <Breadcrumbs>
          <Link
            underline="hover"
            color="inherit"
            onClick={() =>
              navigate(
                '/artifacts',
              )
            }
            sx={{
              cursor:
                'pointer',
            }}
          >
            Artifacts
          </Link>

          <Typography color="text.primary">
            {title}
          </Typography>
        </Breadcrumbs>

        <div>
          <Typography
            variant="h4"
            sx={{
              fontWeight:
                800,
            }}
          >
            {title}
          </Typography>

          <Typography
            color="text.secondary"
            sx={{
              mt:
                0.5,
            }}
          >
            {editMode
              ? 'Update the governed Artifact definition, Framework Objective mappings, and collection configuration.'
              : 'Define a governed Artifact, select its Artifact Type, map its Framework Objectives, and configure how evidence will be collected.'}
          </Typography>
        </div>

        {mutationError && (
          <Alert severity="error">
            {mutationError}
          </Alert>
        )}

        {editLoadError && (
          <Alert severity="error">
            {editLoadError}
          </Alert>
        )}

        {!targetOrganizationId && (
          <Alert severity="error">
            No target Organization context is available. Artifact creation and editing are disabled.
          </Alert>
        )}

        {editMode &&
          editLoading && (
          <Stack
            direction="row"
            spacing={1.5}
            sx={{
              alignItems:
                'center',
            }}
          >
            <CircularProgress
              size={20}
            />

            <Typography
              color="text.secondary"
            >
              Loading Artifact Definition...
            </Typography>
          </Stack>
        )}

        {targetOrganizationId &&
          (
            !editMode ||
            editState
          ) && (
          <ArtifactDefinitionCreationWizard
            key={
              editMode
                ? definitionId
                : 'create'
            }
            open
            organizationId={
              targetOrganizationId
            }
            mode={
              editMode
                ? 'edit'
                : 'create'
            }
            initialValue={
              editState
                ?.initialValue
            }
            onClose={() =>
              navigate(
                '/artifacts',
              )
            }
            onSubmit={
              async (
                draft:
                  ArtifactDefinitionCreationDraft,
              ) => {
                setMutationError(
                  null,
                )

                try {
                  const mapped =
                    mapArtifactDefinitionCreationDraft(
                      draft,
                    )

                  if (editMode) {
                    if (
                      !editState
                    ) {
                      throw new Error(
                        'Artifact edit state is unavailable.',
                      )
                    }

                    await updateArtifactWorkspaceDefinition(
                      targetOrganizationId,
                      definitionId,
                      editState
                        .concurrencyToken,
                      mapped,
                    )
                  } else {
                    await createArtifactWorkspaceDefinition(
                      targetOrganizationId,
                      {
                        sourceType:
                          providerActorOrganizationId
                            ? 'Provider'
                            : 'Customer',

                        sourceOrganizationId:
                          providerActorOrganizationId ??
                          targetOrganizationId,

                        draft:
                          mapped,
                      },
                    )
                  }

                  navigate(
                    '/artifacts?refresh=true',
                  )
                } catch (
                  caught
                ) {
                  const message =
                    caught instanceof
                      Error
                      ? caught.message
                      : (
                          editMode
                            ? 'Unable to save the Organization Artifact.'
                            : 'Unable to create the Organization Artifact.'
                        )

                  setMutationError(
                    message,
                  )

                  throw (
                    caught instanceof
                      Error
                      ? caught
                      : new Error(
                          message,
                        )
                  )
                }
              }
            }
          />
        )}
      </Stack>
    </Box>
  )
}