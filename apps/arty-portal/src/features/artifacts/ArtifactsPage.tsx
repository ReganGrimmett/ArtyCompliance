import {
  useCallback,
  useEffect,
  useMemo,
  useState,
} from 'react'

import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  Chip,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Divider,
  IconButton,
  MenuItem,
  Paper,
  Stack,
  TextField,
  Tooltip,
  Typography,
} from '@mui/material'

import AddRoundedIcon from '@mui/icons-material/AddRounded'
import ArchiveOutlinedIcon from '@mui/icons-material/ArchiveOutlined'
import DeleteOutlineRoundedIcon from '@mui/icons-material/DeleteOutlineRounded'
import Inventory2RoundedIcon from '@mui/icons-material/Inventory2Rounded'
import PublishRoundedIcon from '@mui/icons-material/PublishRounded'
import RefreshRoundedIcon from '@mui/icons-material/RefreshRounded'
import SaveRoundedIcon from '@mui/icons-material/SaveRounded'

import {
  artyPermissions,
  hasPermission,
} from '../../auth/permissions'

import {
  useArtySession,
  type ArtySecurityContext,
} from '../../auth/ArtySessionContext'

import {
  artifactCollectionMethods,
  artifactMappingScopes,
  artifactRequirementLevels,
  createArtifactDefinition,
  getArtifactDefinitionVersion,
  listArtifactDefinitions,
  listArtifactDefinitionVersions,
  publishArtifactDefinition,
  retireArtifactDefinition,
  saveArtifactDefinitionDraft,
  tryGetArtifactDefinitionDraft,
  type ArtifactDefinitionDraft,
  type ArtifactDefinitionFrameworkMapping,
  type ArtifactDefinitionRegistryState,
  type ArtifactDefinitionVersionEnvelope,
  type ArtifactDefinitionVersionSummary,
} from '../../services/api/artifactDefinitions'

import {
  getFramework,
  getFrameworkVersion,
  listFrameworks,
  type FrameworkDetail,
  type FrameworkSummary,
  type FrameworkVersionDetail,
} from '../../services/api/frameworks'

import ArtifactDefinitionApplicabilityEditor from
  './ArtifactDefinitionApplicabilityEditor'

import {
  validateArtifactApplicability,
} from './artifactDefinitionApplicabilityModel'
type DefinitionMode =
  | 'server-draft'
  | 'new-draft'
  | 'published'

const mappableNodeTypes =
  new Set([
    'Control',
    'Requirement',
  ])

function cloneDraft(
  draft: ArtifactDefinitionDraft,
): ArtifactDefinitionDraft {
  return {
    ...draft,
    applicability:
      draft.applicability
        ? {
            ...draft.applicability,
            technologyDefinitionIds: [
              ...draft.applicability
                .technologyDefinitionIds,
            ],
            serviceAgreementDefinitionIds: [
              ...draft.applicability
                .serviceAgreementDefinitionIds,
            ],
          }
        : null,
    frameworkMappings:
      draft.frameworkMappings.map(
        mapping => ({
          ...mapping,
        }),
      ),
    relationships:
      draft.relationships.map(
        relationship => ({
          ...relationship,
        }),
      ),
  }
}

function emptyDraft():
  ArtifactDefinitionDraft {
  return {
    name: '',
    description: null,
    artifactType: '',
    requirementLevel:
      artifactRequirementLevels[0] ?? '',
    collectionMethod:
      artifactCollectionMethods[0] ?? '',
    collectionInstructions: null,
    expectedEvidenceMetadataJson: '{}',
    customFieldSchemaRegistryId: null,
    customFieldSchemaVersionNumber: null,
    artimationDefinitionId: null,
    artimationVersionId: null,
    effectiveFromUtc: null,
    effectiveToUtc: null,
    frameworkMappings: [],
    applicability: {
      technologyMode: 'Unrestricted',
      technologyDefinitionIds: [],
      serviceAgreementMode: 'Unrestricted',
      serviceAgreementDefinitionIds: [],
    },
    relationships: [],
  }
}

function errorMessage(
  caught: unknown,
) {
  if (
    typeof caught === 'object' &&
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
      'The artifact definition operation failed.'
    )
  }

  return caught instanceof Error
    ? caught.message
    : 'The artifact definition operation failed.'
}

function sourceLabel(
  sourceType: string,
) {
  return sourceType === 'Customer'
    ? 'Organization'
    : sourceType
}

function creationSource(
  context: ArtySecurityContext | null,
) {
  if (!context) {
    return null
  }

  if (
    context.accessPath ===
      'DirectMember'
  ) {
    return {
      sourceType: 'Customer',
      sourceOrganizationId:
        context.targetOrganizationId,
    }
  }

  if (
    context.accessPath ===
      'ProviderDelegated' &&
    context.actorOrganizationId
  ) {
    return {
      sourceType: 'Provider',
      sourceOrganizationId:
        context.actorOrganizationId,
    }
  }

  return null
}

function definitionWritable(
  definition:
    ArtifactDefinitionRegistryState,
  context: ArtySecurityContext | null,
) {
  if (
    !context ||
    definition.status === 'Retired' ||
    definition.sourceType === 'Arty' ||
    definition.sourceType === 'Framework'
  ) {
    return false
  }

  if (
    definition.sourceType ===
      'Customer'
  ) {
    return (
      context.accessPath ===
        'DirectMember' &&
      definition.sourceOrganizationId ===
        context.targetOrganizationId
    )
  }

  if (
    definition.sourceType ===
      'Provider'
  ) {
    return (
      context.accessPath ===
        'ProviderDelegated' &&
      Boolean(
        context.actorOrganizationId,
      ) &&
      definition.sourceOrganizationId ===
        context.actorOrganizationId
    )
  }

  return false
}

function toDateTimeLocal(
  value: string | null,
) {
  if (!value) {
    return ''
  }

  const date =
    new Date(value)

  if (
    Number.isNaN(
      date.getTime(),
    )
  ) {
    return value
  }

  const local =
    new Date(
      date.getTime() -
      date.getTimezoneOffset() *
        60_000,
    )

  return local
    .toISOString()
    .slice(0, 16)
}

function toUtc(
  value: string | null,
) {
  if (!value) {
    return null
  }

  const parsed =
    new Date(value)

  return Number.isNaN(
    parsed.getTime(),
  )
    ? value
    : parsed.toISOString()
}

function prepareDraftForSave(
  draft: ArtifactDefinitionDraft,
): ArtifactDefinitionDraft {
  return {
    ...cloneDraft(draft),
    name:
      draft.name.trim(),
    description:
      draft.description?.trim() ||
      null,
    artifactType:
      draft.artifactType.trim(),
    collectionInstructions:
      draft.collectionInstructions
        ?.trim() ||
      null,
    expectedEvidenceMetadataJson:
      draft.expectedEvidenceMetadataJson
        .trim(),
    artimationDefinitionId:
      draft.artimationDefinitionId
        ?.trim() ||
      null,
    artimationVersionId:
      draft.artimationVersionId
        ?.trim() ||
      null,
    effectiveFromUtc:
      toUtc(
        draft.effectiveFromUtc,
      ),
    effectiveToUtc:
      toUtc(
        draft.effectiveToUtc,
      ),
  }
}

function validateDraft(
  draft: ArtifactDefinitionDraft,
) {
  const errors: string[] = []

  if (!draft.name.trim()) {
    errors.push(
      'Name is required.',
    )
  }

  if (!draft.artifactType.trim()) {
    errors.push(
      'Artifact type is required.',
    )
  }

  if (
    !artifactRequirementLevels
      .includes(
        draft.requirementLevel as never,
      )
  ) {
    errors.push(
      'Requirement level is invalid.',
    )
  }

  if (
    !artifactCollectionMethods
      .includes(
        draft.collectionMethod as never,
      )
  ) {
    errors.push(
      'Collection method is invalid.',
    )
  }

  try {
    JSON.parse(
      draft
        .expectedEvidenceMetadataJson,
    )
  } catch {
    errors.push(
      'Expected evidence metadata must be valid JSON.',
    )
  }

  if (
    draft.collectionMethod ===
      'Automatic' &&
    (
      !draft.artimationDefinitionId ||
      !draft.artimationVersionId
    )
  ) {
    errors.push(
      'Automatic collection requires both an Artimation definition ID and version ID.',
    )
  }

  if (
    draft.effectiveFromUtc &&
    draft.effectiveToUtc
  ) {
    const from =
      new Date(
        draft.effectiveFromUtc,
      )

    const to =
      new Date(
        draft.effectiveToUtc,
      )

    if (
      !Number.isNaN(
        from.getTime(),
      ) &&
      !Number.isNaN(
        to.getTime(),
      ) &&
      to < from
    ) {
      errors.push(
        'Effective-to date cannot precede effective-from date.',
      )
    }
  }

  errors.push(
    ...validateArtifactApplicability(
      draft.applicability,
    ),
  )
  draft.frameworkMappings
    .forEach(
      (mapping, index) => {
        const label =
          `Mapping ${index + 1}`

        if (
          !mapping.frameworkId ||
          !mapping.frameworkVersionId
        ) {
          errors.push(
            `${label} requires a framework and framework version.`,
          )
        }

        if (
          !artifactMappingScopes
            .includes(
              mapping.mappingScope as never,
            )
        ) {
          errors.push(
            `${label} has an invalid mapping scope.`,
          )
        }

        if (
          mapping.mappingScope ===
            'Node' &&
          !mapping.logicalNodeId
        ) {
          errors.push(
            `${label} requires a framework node.`,
          )
        }
      },
    )

  return errors
}

function frameworkVersionCacheKey(
  frameworkId: string,
  versionId: string,
) {
  return `${frameworkId}:${versionId}`
}

export default function ArtifactsPage() {
  const {
    context,
  } =
    useArtySession()

  const organizationId =
    context?.targetOrganizationId ??
    ''

  const canViewFrameworks =
    hasPermission(
      context?.permissions,
      artyPermissions.frameworkView,
    )

  const canManage =
    hasPermission(
      context?.permissions,
      artyPermissions.frameworkManage,
    )

  const canPublish =
    hasPermission(
      context?.permissions,
      artyPermissions.frameworkPublish,
    )

  const canViewApplicability =
    hasPermission(
      context?.permissions,
      artyPermissions
        .applicabilityView,
    )
  const source =
    useMemo(
      () =>
        creationSource(context),
      [context],
    )

  const [
    definitions,
    setDefinitions,
  ] =
    useState<
      ArtifactDefinitionRegistryState[]
    >([])

  const [
    selectedDefinition,
    setSelectedDefinition,
  ] =
    useState<
      ArtifactDefinitionRegistryState |
      null
    >(null)

  const [
    versions,
    setVersions,
  ] =
    useState<
      ArtifactDefinitionVersionSummary[]
    >([])

  const [
    viewedVersion,
    setViewedVersion,
  ] =
    useState<
      ArtifactDefinitionVersionEnvelope |
      null
    >(null)

  const [
    draft,
    setDraft,
  ] =
    useState<
      ArtifactDefinitionDraft |
      null
    >(null)

  const [
    mode,
    setMode,
  ] =
    useState<DefinitionMode>(
      'published',
    )

  const [
    dirty,
    setDirty,
  ] =
    useState(false)

  const [
    frameworks,
    setFrameworks,
  ] =
    useState<
      FrameworkSummary[]
    >([])

  const [
    frameworkDetails,
    setFrameworkDetails,
  ] =
    useState<
      Record<string, FrameworkDetail>
    >({})

  const [
    frameworkVersions,
    setFrameworkVersions,
  ] =
    useState<
      Record<
        string,
        FrameworkVersionDetail
      >
    >({})

  const [
    loading,
    setLoading,
  ] =
    useState(true)

  const [
    busy,
    setBusy,
  ] =
    useState(false)

  const [
    error,
    setError,
  ] =
    useState<string | null>(null)

  const [
    notice,
    setNotice,
  ] =
    useState<string | null>(null)

  const [
    createOpen,
    setCreateOpen,
  ] =
    useState(false)

  const [
    newKey,
    setNewKey,
  ] =
    useState('')

  const writable =
    Boolean(
      selectedDefinition &&
      canManage &&
      definitionWritable(
        selectedDefinition,
        context,
      ),
    )

  const editable =
    writable &&
    mode !== 'published'

  const ensureFrameworkDetail =
    useCallback(
      async (
        frameworkId: string,
      ) => {
        if (
          !organizationId ||
          !frameworkId ||
          !canViewFrameworks
        ) {
          return null
        }

        const existing =
          frameworkDetails[
            frameworkId
          ]

        if (existing) {
          return existing
        }

        const detail =
          await getFramework(
            organizationId,
            frameworkId,
          )

        setFrameworkDetails(
          current => ({
            ...current,
            [frameworkId]:
              detail,
          }),
        )

        return detail
      },
      [
        canViewFrameworks,
        frameworkDetails,
        organizationId,
      ],
    )

  const ensureFrameworkVersion =
    useCallback(
      async (
        frameworkId: string,
        versionId: string,
      ) => {
        if (
          !organizationId ||
          !frameworkId ||
          !versionId ||
          !canViewFrameworks
        ) {
          return null
        }

        const key =
          frameworkVersionCacheKey(
            frameworkId,
            versionId,
          )

        const existing =
          frameworkVersions[key]

        if (existing) {
          return existing
        }

        const value =
          await getFrameworkVersion(
            organizationId,
            frameworkId,
            versionId,
          )

        setFrameworkVersions(
          current => ({
            ...current,
            [key]: value,
          }),
        )

        return value
      },
      [
        canViewFrameworks,
        frameworkVersions,
        organizationId,
      ],
    )

  const hydrateMappings =
    useCallback(
      async (
        mappings:
          ArtifactDefinitionFrameworkMapping[],
      ) => {
        if (!canViewFrameworks) {
          return
        }

        const uniqueFrameworkIds =
          [
            ...new Set(
              mappings.map(
                item =>
                  item.frameworkId,
              ),
            ),
          ]

        for (
          const frameworkId
          of uniqueFrameworkIds
        ) {
          await ensureFrameworkDetail(
            frameworkId,
          )
        }

        for (
          const mapping
          of mappings
        ) {
          if (
            mapping.frameworkId &&
            mapping.frameworkVersionId
          ) {
            await ensureFrameworkVersion(
              mapping.frameworkId,
              mapping.frameworkVersionId,
            )
          }
        }
      },
      [
        canViewFrameworks,
        ensureFrameworkDetail,
        ensureFrameworkVersion,
      ],
    )

  const loadDefinition =
    useCallback(
      async (
        definition:
          ArtifactDefinitionRegistryState,
      ) => {
        if (!organizationId) {
          return
        }

        setSelectedDefinition(
          definition,
        )

        setViewedVersion(null)
        setDraft(null)
        setDirty(false)

        const versionItems =
          await listArtifactDefinitionVersions(
            organizationId,
            definition.id,
          )

        setVersions(
          versionItems,
        )

        const canLoadDraft =
          canManage &&
          definitionWritable(
            definition,
            context,
          )

        if (canLoadDraft) {
          const draftEnvelope =
            await tryGetArtifactDefinitionDraft(
              organizationId,
              definition.id,
            )

          if (draftEnvelope) {
            const loadedDraft =
              cloneDraft(
                draftEnvelope.draft,
              )

            setDraft(
              loadedDraft,
            )

            setMode(
              'server-draft',
            )

            await hydrateMappings(
              loadedDraft
                .frameworkMappings,
            )

            return
          }
        }

        const currentVersion =
          versionItems[0]

        if (currentVersion) {
          const version =
            await getArtifactDefinitionVersion(
              organizationId,
              definition.id,
              currentVersion.id,
            )

          const loadedDraft =
            cloneDraft(
              version.draft,
            )

          setViewedVersion(
            version,
          )

          setDraft(
            loadedDraft,
          )

          setMode(
            'published',
          )

          await hydrateMappings(
            loadedDraft
              .frameworkMappings,
          )

          return
        }

        const newDraft =
          emptyDraft()

        setDraft(
          newDraft,
        )

        setMode(
          'new-draft',
        )

        setDirty(true)
      },
      [
        canManage,
        context,
        hydrateMappings,
        organizationId,
      ],
    )

  const load =
    useCallback(
      async (
        preferredId?: string,
      ) => {
        await Promise.resolve()

        if (!organizationId) {
          setLoading(false)
          return
        }

        setLoading(true)
        setError(null)

        try {
          const [
            definitionItems,
            frameworkItems,
          ] =
            await Promise.all([
              listArtifactDefinitions(
                organizationId,
              ),

              canViewFrameworks
                ? listFrameworks(
                    organizationId,
                  )
                : Promise.resolve([]),
            ])

          setDefinitions(
            definitionItems,
          )

          setFrameworks(
            frameworkItems,
          )

          const next =
            definitionItems.find(
              item =>
                item.id ===
                preferredId,
            ) ??
            definitionItems.find(
              item =>
                item.id ===
                selectedDefinition?.id,
            ) ??
            definitionItems[0] ??
            null

          if (next) {
            await loadDefinition(
              next,
            )
          } else {
            setSelectedDefinition(
              null,
            )
            setVersions([])
            setViewedVersion(null)
            setDraft(null)
          }
        } catch (caught) {
          setError(
            errorMessage(caught),
          )
        } finally {
          setLoading(false)
        }
      },
      [
        canViewFrameworks,
        loadDefinition,
        organizationId,
        selectedDefinition?.id,
      ],
    )

  useEffect(() => {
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
  }, [
    load,
  ])

  function updateDraft(
    patch:
      Partial<
        ArtifactDefinitionDraft
      >,
  ) {
    setDraft(
      current =>
        current
          ? {
              ...current,
              ...patch,
            }
          : current,
    )

    setDirty(true)
  }

  async function handleSelect(
    definition:
      ArtifactDefinitionRegistryState,
  ) {
    if (
      busy ||
      definition.id ===
        selectedDefinition?.id
    ) {
      return
    }

    setBusy(true)
    setError(null)

    try {
      await loadDefinition(
        definition,
      )
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  async function handleCreate() {
    if (
      !organizationId ||
      !source ||
      !canManage ||
      !newKey.trim()
    ) {
      return
    }

    setBusy(true)
    setError(null)

    try {
      const created =
        await createArtifactDefinition(
          organizationId,
          {
            key:
              newKey
                .trim()
                .toLowerCase(),

            sourceType:
              source.sourceType,

            sourceOrganizationId:
              source
                .sourceOrganizationId,
          },
        )

      setNewKey('')
      setCreateOpen(false)

      setNotice(
        'Artifact definition created. Complete and save its first draft.',
      )

      await load(
        created.id,
      )
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  async function handleSave() {
    if (
      !organizationId ||
      !selectedDefinition ||
      !draft ||
      !editable
    ) {
      return
    }

    const errors =
      validateDraft(draft)

    if (
      errors.length > 0
    ) {
      setError(
        errors.join(' '),
      )
      return
    }

    setBusy(true)
    setError(null)

    try {
      const saved =
        await saveArtifactDefinitionDraft(
          organizationId,
          selectedDefinition.id,
          selectedDefinition
            .concurrencyToken,
          prepareDraftForSave(
            draft,
          ),
        )

      setDefinitions(
        current =>
          current.map(
            item =>
              item.id ===
                saved.id
                ? saved
                : item,
          ),
      )

      setSelectedDefinition(
        saved,
      )

      setMode(
        'server-draft',
      )

      setDirty(false)

      setNotice(
        'Artifact definition draft saved.',
      )
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  async function handlePublish() {
    if (
      !organizationId ||
      !selectedDefinition ||
      !canPublish ||
      !writable ||
      mode !==
        'server-draft' ||
      dirty
    ) {
      return
    }

    setBusy(true)
    setError(null)

    try {
      await publishArtifactDefinition(
        organizationId,
        selectedDefinition.id,
        selectedDefinition
          .concurrencyToken,
      )

      setNotice(
        'Artifact definition version published.',
      )

      await load(
        selectedDefinition.id,
      )
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  async function handleRetire() {
    if (
      !organizationId ||
      !selectedDefinition ||
      !canManage ||
      !writable
    ) {
      return
    }

    setBusy(true)
    setError(null)

    try {
      await retireArtifactDefinition(
        organizationId,
        selectedDefinition.id,
        selectedDefinition
          .concurrencyToken,
      )

      setNotice(
        'Artifact definition retired.',
      )

      await load(
        selectedDefinition.id,
      )
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  async function viewVersion(
    versionId: string,
  ) {
    if (
      !organizationId ||
      !selectedDefinition
    ) {
      return
    }

    setBusy(true)
    setError(null)

    try {
      const version =
        await getArtifactDefinitionVersion(
          organizationId,
          selectedDefinition.id,
          versionId,
        )

      const versionDraft =
        cloneDraft(
          version.draft,
        )

      setViewedVersion(
        version,
      )

      setDraft(
        versionDraft,
      )

      setMode(
        'published',
      )

      setDirty(false)

      await hydrateMappings(
        versionDraft
          .frameworkMappings,
      )
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  function startNextVersion() {
    if (
      !draft ||
      !writable
    ) {
      return
    }

    setDraft(
      cloneDraft(draft),
    )

    setViewedVersion(null)

    setMode(
      'new-draft',
    )

    setDirty(true)

    setNotice(
      'A new draft has been started from the published version. Save it before publishing.',
    )
  }

  async function addMapping() {
    if (
      !draft ||
      !editable ||
      frameworks.length === 0
    ) {
      return
    }

    const framework =
      frameworks[0]

    const detail =
      await ensureFrameworkDetail(
        framework.id,
      )

    const version =
      detail?.versions.find(
        item =>
          item.id ===
            framework
              .currentPublishedVersionId,
      ) ??
      detail?.versions.find(
        item =>
          item.status ===
            'Published',
      )

    const mapping:
      ArtifactDefinitionFrameworkMapping =
      {
        frameworkId:
          framework.id,
        frameworkVersionId:
          version?.id ?? '',
        logicalNodeId: null,
        mappingScope:
          artifactMappingScopes[0] ??
          'Node',
      }

    if (version) {
      await ensureFrameworkVersion(
        framework.id,
        version.id,
      )
    }

    updateDraft({
      frameworkMappings: [
        ...draft.frameworkMappings,
        mapping,
      ],
    })
  }

  async function updateMappingFramework(
    index: number,
    frameworkId: string,
  ) {
    if (!draft) {
      return
    }

    const detail =
      await ensureFrameworkDetail(
        frameworkId,
      )

    const framework =
      frameworks.find(
        item =>
          item.id ===
            frameworkId,
      )

    const version =
      detail?.versions.find(
        item =>
          item.id ===
            framework
              ?.currentPublishedVersionId,
      ) ??
      detail?.versions.find(
        item =>
          item.status ===
            'Published',
      )

    if (version) {
      await ensureFrameworkVersion(
        frameworkId,
        version.id,
      )
    }

    const next =
      draft.frameworkMappings.map(
        (mapping, mappingIndex) =>
          mappingIndex === index
            ? {
                ...mapping,
                frameworkId,
                frameworkVersionId:
                  version?.id ?? '',
                logicalNodeId: null,
              }
            : mapping,
      )

    updateDraft({
      frameworkMappings:
        next,
    })
  }

  async function updateMappingVersion(
    index: number,
    versionId: string,
  ) {
    if (!draft) {
      return
    }

    const mapping =
      draft.frameworkMappings[
        index
      ]

    await ensureFrameworkVersion(
      mapping.frameworkId,
      versionId,
    )

    const next =
      draft.frameworkMappings.map(
        (item, mappingIndex) =>
          mappingIndex === index
            ? {
                ...item,
                frameworkVersionId:
                  versionId,
                logicalNodeId: null,
              }
            : item,
      )

    updateDraft({
      frameworkMappings:
        next,
    })
  }

  function patchMapping(
    index: number,
    patch:
      Partial<
        ArtifactDefinitionFrameworkMapping
      >,
  ) {
    if (!draft) {
      return
    }

    updateDraft({
      frameworkMappings:
        draft.frameworkMappings.map(
          (mapping, mappingIndex) =>
            mappingIndex === index
              ? {
                  ...mapping,
                  ...patch,
                }
              : mapping,
        ),
    })
  }

  function removeMapping(
    index: number,
  ) {
    if (!draft) {
      return
    }

    updateDraft({
      frameworkMappings:
        draft.frameworkMappings.filter(
          (
            _,
            mappingIndex,
          ) =>
            mappingIndex !== index,
        ),
    })
  }

  if (loading) {
    return (
      <Box
        sx={{
          minHeight: 360,
          display: 'grid',
          placeItems: 'center',
        }}
      >
        <CircularProgress />
      </Box>
    )
  }

  return (
    <Stack spacing={3}>
      <Stack
        direction={{
          xs: 'column',
          md: 'row',
        }}
        spacing={2}
        sx={{
          justifyContent:
            'space-between',
          alignItems: {
            xs: 'stretch',
            md: 'center',
          },
        }}
      >
        <Box>
          <Typography variant="h4">
            Artifact definitions
          </Typography>

          <Typography
            color="text.secondary"
            sx={{ mt: 0.6 }}
          >
            Define the evidence Arty
            expects, map it to framework
            controls and requirements,
            and publish immutable
            definition versions.
          </Typography>
        </Box>

        <Stack
          direction="row"
          spacing={1}
        >
          <Button
            startIcon={
              <RefreshRoundedIcon />
            }
            disabled={busy}
            onClick={() =>
              void load(
                selectedDefinition?.id,
              )
            }
          >
            Refresh
          </Button>

          {canManage &&
            source && (
            <Button
              variant="contained"
              startIcon={
                <AddRoundedIcon />
              }
              disabled={busy}
              onClick={() =>
                setCreateOpen(true)
              }
            >
              New definition
            </Button>
          )}
        </Stack>
      </Stack>

      {error && (
        <Alert
          severity="error"
          onClose={() =>
            setError(null)
          }
        >
          {error}
        </Alert>
      )}

      {notice && (
        <Alert
          severity="success"
          onClose={() =>
            setNotice(null)
          }
        >
          {notice}
        </Alert>
      )}

      {!source &&
        canManage && (
        <Alert severity="info">
          This workspace access path is
          read-only for Artifact Definition
          authoring. Direct organization
          members can author organization
          definitions, and provider users
          can author provider definitions
          while operating through a
          provider-delegated client
          context.
        </Alert>
      )}

      <Box
        sx={{
          display: 'grid',
          gridTemplateColumns: {
            xs: '1fr',
            lg:
              'minmax(280px, 350px) minmax(0, 1fr)',
          },
          gap: 2.5,
          alignItems: 'start',
        }}
      >
        <Card>
          <CardContent
            sx={{ p: 2.2 }}
          >
            <Stack
              direction="row"
              sx={{
                justifyContent:
                  'space-between',
                alignItems:
                  'center',
                mb: 1.5,
              }}
            >
              <Typography variant="h6">
                Registry
              </Typography>

              <Chip
                size="small"
                label={
                  definitions.length
                }
              />
            </Stack>

            {definitions.length ===
              0 && (
              <Alert severity="info">
                No Artifact Definitions
                are available in this
                workspace yet.
              </Alert>
            )}

            <Stack spacing={0.9}>
              {definitions.map(
                definition => (
                  <Paper
                    key={
                      definition.id
                    }
                    variant="outlined"
                    onClick={() =>
                      void handleSelect(
                        definition,
                      )
                    }
                    sx={{
                      p: 1.5,
                      cursor:
                        'pointer',
                      borderColor:
                        definition.id ===
                        selectedDefinition
                          ?.id
                          ? 'primary.main'
                          : 'divider',
                      bgcolor:
                        definition.id ===
                        selectedDefinition
                          ?.id
                          ? 'action.selected'
                          : 'transparent',
                    }}
                  >
                    <Stack
                      direction="row"
                      spacing={1.2}
                    >
                      <Inventory2RoundedIcon
                        color={
                          definition.id ===
                          selectedDefinition
                            ?.id
                            ? 'primary'
                            : 'action'
                        }
                      />

                      <Box
                        sx={{
                          minWidth: 0,
                          flex: 1,
                        }}
                      >
                        <Typography
                          noWrap
                          sx={{
                            fontWeight:
                              700,
                          }}
                        >
                          {
                            definition.key
                          }
                        </Typography>

                        <Stack
                          direction="row"
                          spacing={0.6}
                          sx={{
                            mt: 0.6,
                            flexWrap:
                              'wrap',
                            rowGap: 0.6,
                          }}
                        >
                          <Chip
                            size="small"
                            label={
                              sourceLabel(
                                definition
                                  .sourceType,
                              )
                            }
                          />

                          <Chip
                            size="small"
                            variant="outlined"
                            label={
                              definition
                                .status
                            }
                          />

                          {definition
                            .currentPublishedVersionNumber && (
                            <Chip
                              size="small"
                              variant="outlined"
                              label={`v${definition.currentPublishedVersionNumber}`}
                            />
                          )}
                        </Stack>
                      </Box>
                    </Stack>
                  </Paper>
                ),
              )}
            </Stack>
          </CardContent>
        </Card>

        {!selectedDefinition ||
        !draft ? (
          <Card>
            <CardContent
              sx={{
                minHeight: 360,
                display: 'grid',
                placeItems:
                  'center',
                textAlign:
                  'center',
              }}
            >
              <Box>
                <Inventory2RoundedIcon
                  color="action"
                  sx={{
                    fontSize: 54,
                  }}
                />

                <Typography
                  variant="h6"
                  sx={{ mt: 1 }}
                >
                  Select an Artifact
                  Definition
                </Typography>

                <Typography
                  variant="body2"
                  color="text.secondary"
                  sx={{ mt: 0.5 }}
                >
                  Definitions describe
                  what evidence should
                  exist. Actual evidence
                  is collected within an
                  assessment.
                </Typography>
              </Box>
            </CardContent>
          </Card>
        ) : (
          <Stack spacing={2.5}>
            <Card>
              <CardContent
                sx={{ p: 3 }}
              >
                <Stack
                  direction={{
                    xs: 'column',
                    md: 'row',
                  }}
                  spacing={2}
                  sx={{
                    justifyContent:
                      'space-between',
                    alignItems: {
                      xs: 'stretch',
                      md: 'flex-start',
                    },
                  }}
                >
                  <Box>
                    <Typography variant="h5">
                      {
                        selectedDefinition.key
                      }
                    </Typography>

                    <Stack
                      direction="row"
                      spacing={0.8}
                      sx={{
                        mt: 1,
                        flexWrap: 'wrap',
                        rowGap: 0.8,
                      }}
                    >
                      <Chip
                        size="small"
                        label={
                          sourceLabel(
                            selectedDefinition
                              .sourceType,
                          )
                        }
                      />

                      <Chip
                        size="small"
                        variant="outlined"
                        label={
                          selectedDefinition
                            .status
                        }
                      />

                      {mode ===
                        'server-draft' && (
                        <Chip
                          size="small"
                          color="warning"
                          label="Draft"
                        />
                      )}

                      {mode ===
                        'new-draft' && (
                        <Chip
                          size="small"
                          color="warning"
                          label="Unsaved draft"
                        />
                      )}

                      {mode ===
                        'published' &&
                        viewedVersion && (
                        <Chip
                          size="small"
                          color="success"
                          label={`Published v${viewedVersion.versionNumber}`}
                        />
                      )}
                    </Stack>
                  </Box>

                  <Stack
                    direction="row"
                    spacing={1}
                    sx={{
                      flexWrap:
                        'wrap',
                      rowGap: 1,
                    }}
                  >
                    {mode ===
                      'published' &&
                      writable && (
                      <Button
                        variant="outlined"
                        disabled={busy}
                        onClick={
                          startNextVersion
                        }
                      >
                        Start next version
                      </Button>
                    )}

                    {editable && (
                      <Button
                        variant="outlined"
                        startIcon={
                          <SaveRoundedIcon />
                        }
                        disabled={
                          busy ||
                          !dirty
                        }
                        onClick={() =>
                          void handleSave()
                        }
                      >
                        Save draft
                      </Button>
                    )}

                    {canPublish &&
                      writable &&
                      mode ===
                        'server-draft' && (
                        <Button
                          variant="contained"
                          startIcon={
                            <PublishRoundedIcon />
                          }
                          disabled={
                            busy ||
                            dirty
                          }
                          onClick={() =>
                            void handlePublish()
                          }
                        >
                          Publish
                        </Button>
                      )}

                    {canManage &&
                      writable && (
                        <Button
                          color="warning"
                          startIcon={
                            <ArchiveOutlinedIcon />
                          }
                          disabled={busy}
                          onClick={() =>
                            void handleRetire()
                          }
                        >
                          Retire
                        </Button>
                      )}
                  </Stack>
                </Stack>

                {dirty && (
                  <Alert
                    severity="warning"
                    sx={{ mt: 2 }}
                  >
                    This draft contains
                    unsaved changes.
                  </Alert>
                )}

                {!writable && (
                  <Alert
                    severity="info"
                    sx={{ mt: 2 }}
                  >
                    This definition is
                    read-only in the
                    current security
                    context.
                  </Alert>
                )}
              </CardContent>
            </Card>

            <Card>
              <CardContent
                sx={{ p: 3 }}
              >
                <Typography variant="h6">
                  Definition
                </Typography>

                <Typography
                  variant="body2"
                  color="text.secondary"
                  sx={{ mt: 0.5 }}
                >
                  Define the expected
                  evidence and collection
                  behavior. Published
                  versions remain
                  immutable.
                </Typography>

                <Box
                  sx={{
                    display: 'grid',
                    gridTemplateColumns: {
                      xs: '1fr',
                      md:
                        'repeat(2, minmax(0, 1fr))',
                    },
                    gap: 2,
                    mt: 2.5,
                  }}
                >
                  <TextField
                    label="Name"
                    value={draft.name}
                    disabled={
                      !editable
                    }
                    onChange={event =>
                      updateDraft({
                        name:
                          event.target
                            .value,
                      })
                    }
                  />

                  <TextField
                    label="Artifact type"
                    value={
                      draft.artifactType
                    }
                    disabled={
                      !editable
                    }
                    helperText="Examples: screenshot, configuration export, log, report, API output, inventory, or other evidence type."
                    onChange={event =>
                      updateDraft({
                        artifactType:
                          event.target
                            .value,
                      })
                    }
                  />

                  <TextField
                    select
                    label="Requirement level"
                    value={
                      draft.requirementLevel
                    }
                    disabled={
                      !editable
                    }
                    onChange={event =>
                      updateDraft({
                        requirementLevel:
                          event.target
                            .value,
                      })
                    }
                  >
                    {artifactRequirementLevels.map(
                      value => (
                        <MenuItem
                          key={value}
                          value={value}
                        >
                          {value}
                        </MenuItem>
                      ),
                    )}
                  </TextField>

                  <TextField
                    select
                    label="Collection method"
                    value={
                      draft.collectionMethod
                    }
                    disabled={
                      !editable
                    }
                    onChange={event =>
                      updateDraft({
                        collectionMethod:
                          event.target
                            .value,
                      })
                    }
                  >
                    {artifactCollectionMethods.map(
                      value => (
                        <MenuItem
                          key={value}
                          value={value}
                        >
                          {value}
                        </MenuItem>
                      ),
                    )}
                  </TextField>

                  <TextField
                    label="Effective from"
                    type="datetime-local"
                    value={
                      toDateTimeLocal(
                        draft
                          .effectiveFromUtc,
                      )
                    }
                    disabled={
                      !editable
                    }
                    slotProps={{ inputLabel: { shrink: true } }}
                    onChange={event =>
                      updateDraft({
                        effectiveFromUtc:
                          event.target
                            .value ||
                          null,
                      })
                    }
                  />

                  <TextField
                    label="Effective to"
                    type="datetime-local"
                    value={
                      toDateTimeLocal(
                        draft
                          .effectiveToUtc,
                      )
                    }
                    disabled={
                      !editable
                    }
                    slotProps={{ inputLabel: { shrink: true } }}
                    onChange={event =>
                      updateDraft({
                        effectiveToUtc:
                          event.target
                            .value ||
                          null,
                      })
                    }
                  />
                </Box>

                <TextField
                  fullWidth
                  multiline
                  minRows={3}
                  label="Description"
                  value={
                    draft.description ??
                    ''
                  }
                  disabled={!editable}
                  sx={{ mt: 2 }}
                  onChange={event =>
                    updateDraft({
                      description:
                        event.target
                          .value ||
                        null,
                    })
                  }
                />

                <TextField
                  fullWidth
                  multiline
                  minRows={3}
                  label="Collection instructions"
                  value={
                    draft
                      .collectionInstructions ??
                    ''
                  }
                  disabled={!editable}
                  sx={{ mt: 2 }}
                  onChange={event =>
                    updateDraft({
                      collectionInstructions:
                        event.target
                          .value ||
                        null,
                    })
                  }
                />

                <TextField
                  fullWidth
                  multiline
                  minRows={4}
                  label="Expected evidence metadata JSON"
                  value={
                    draft
                      .expectedEvidenceMetadataJson
                  }
                  disabled={!editable}
                  sx={{
                    mt: 2,
                    fontFamily:
                      'monospace',
                  }}
                  onChange={event =>
                    updateDraft({
                      expectedEvidenceMetadataJson:
                        event.target
                          .value,
                    })
                  }
                />

                {draft.collectionMethod ===
                  'Automatic' && (
                  <Box
                    sx={{
                      display: 'grid',
                      gridTemplateColumns: {
                        xs: '1fr',
                        md:
                          'repeat(2, minmax(0, 1fr))',
                      },
                      gap: 2,
                      mt: 2,
                    }}
                  >
                    <TextField
                      label="Artimation definition ID"
                      value={
                        draft
                          .artimationDefinitionId ??
                        ''
                      }
                      disabled={
                        !editable
                      }
                      onChange={event =>
                        updateDraft({
                          artimationDefinitionId:
                            event.target
                              .value ||
                            null,
                        })
                      }
                    />

                    <TextField
                      label="Artimation version ID"
                      value={
                        draft
                          .artimationVersionId ??
                        ''
                      }
                      disabled={
                        !editable
                      }
                      onChange={event =>
                        updateDraft({
                          artimationVersionId:
                            event.target
                              .value ||
                            null,
                        })
                      }
                    />
                  </Box>
                )}

                {draft
                  .customFieldSchemaRegistryId && (
                  <Alert
                    severity="info"
                    sx={{ mt: 2 }}
                  >
                    This definition is
                    pinned to custom field
                    schema{' '}
                    <strong>
                      {
                        draft
                          .customFieldSchemaRegistryId
                      }
                    </strong>
                    {draft
                      .customFieldSchemaVersionNumber !==
                      null &&
                      ` version ${draft.customFieldSchemaVersionNumber}`}.
                    The binding is
                    preserved while this
                    draft is edited.
                  </Alert>
                )}
              </CardContent>
            </Card>

            <ArtifactDefinitionApplicabilityEditor
              organizationId={
                organizationId
              }
              applicability={
                draft.applicability
              }
              editable={editable}
              canView={
                canViewApplicability
              }
              onChange={
                applicability =>
                  updateDraft({
                    applicability,
                  })
              }
            />

            <Card>
              <CardContent
                sx={{ p: 3 }}
              >
                <Stack
                  direction={{
                    xs: 'column',
                    sm: 'row',
                  }}
                  spacing={1.5}
                  sx={{
                    justifyContent:
                      'space-between',
                    alignItems: {
                      xs: 'stretch',
                      sm: 'center',
                    },
                  }}
                >
                  <Box>
                    <Typography variant="h6">
                      Framework mappings
                    </Typography>

                    <Typography
                      variant="body2"
                      color="text.secondary"
                      sx={{ mt: 0.5 }}
                    >
                      Map this definition directly to one or more assessable controls or requirements. Domain, container, objective, and whole-framework mappings are not valid for new publications.
                    </Typography>
                  </Box>

                  {editable &&
                    canViewFrameworks && (
                    <Button
                      startIcon={
                        <AddRoundedIcon />
                      }
                      disabled={
                        busy ||
                        frameworks.length ===
                          0
                      }
                      onClick={() =>
                        void addMapping()
                      }
                    >
                      Add mapping
                    </Button>
                  )}
                </Stack>

                {!canViewFrameworks && (
                  <Alert
                    severity="info"
                    sx={{ mt: 2 }}
                  >
                    Framework mapping
                    details require
                    framework.view.
                    Existing mapping IDs
                    remain preserved.
                  </Alert>
                )}

                {draft.frameworkMappings
                  .length === 0 && (
                  <Alert
                    severity="info"
                    sx={{ mt: 2 }}
                  >
                    This definition has no
                    framework mappings yet.
                    Unmapped definitions
                    will not automatically
                    materialize into an
                    assessment solely by
                    framework selection.
                  </Alert>
                )}

                <Stack
                  spacing={2}
                  sx={{ mt: 2 }}
                >
                  {draft.frameworkMappings.map(
                    (
                      mapping,
                      index,
                    ) => {
                      const detail =
                        frameworkDetails[
                          mapping
                            .frameworkId
                        ]

                      const availableVersions =
                        detail?.versions.filter(
                          version =>
                            version.status ===
                              'Published',
                        ) ?? []

                      const version =
                        frameworkVersions[
                          frameworkVersionCacheKey(
                            mapping
                              .frameworkId,
                            mapping
                              .frameworkVersionId,
                          )
                        ]

                      const nodes =
                        version?.nodes.filter(
                          node =>
                            node.isAssessable &&
                            mappableNodeTypes.has(
                              node.canonicalType,
                            ),
                        ) ?? []

                        return (
                        <Paper
                          key={`${mapping.frameworkId}-${mapping.frameworkVersionId}-${index}`}
                          variant="outlined"
                          sx={{ p: 2 }}
                        >
                          <Stack
                            direction="row"
                            spacing={1}
                            sx={{
                              justifyContent:
                                'space-between',
                              alignItems:
                                'center',
                              mb: 2,
                            }}
                          >
                            <Typography
                              sx={{
                                fontWeight:
                                  700,
                              }}
                            >
                              Mapping{' '}
                              {index + 1}
                            </Typography>

                            {editable && (
                              <Tooltip title="Remove mapping">
                                <IconButton
                                  size="small"
                                  onClick={() =>
                                    removeMapping(
                                      index,
                                    )
                                  }
                                >
                                  <DeleteOutlineRoundedIcon />
                                </IconButton>
                              </Tooltip>
                            )}
                          </Stack>

                          <Box
                            sx={{
                              display:
                                'grid',
                              gridTemplateColumns:
                                {
                                  xs:
                                    '1fr',
                                  md:
                                    'repeat(2, minmax(0, 1fr))',
                                },
                              gap: 2,
                            }}
                          >
                            <TextField
                              select={
                                canViewFrameworks
                              }
                              label="Framework"
                              value={
                                mapping
                                  .frameworkId
                              }
                              disabled={
                                !editable ||
                                !canViewFrameworks
                              }
                              onChange={event =>
                                void updateMappingFramework(
                                  index,
                                  event
                                    .target
                                    .value,
                                )
                              }
                            >
                              {frameworks.map(
                                framework => (
                                  <MenuItem
                                    key={
                                      framework.id
                                    }
                                    value={
                                      framework.id
                                    }
                                  >
                                    {
                                      framework.name
                                    }
                                  </MenuItem>
                                ),
                              )}
                            </TextField>

                            <TextField
                              select={
                                canViewFrameworks
                              }
                              label="Framework version"
                              value={
                                mapping
                                  .frameworkVersionId
                              }
                              disabled={
                                !editable ||
                                !canViewFrameworks
                              }
                              onChange={event =>
                                void updateMappingVersion(
                                  index,
                                  event
                                    .target
                                    .value,
                                )
                              }
                            >
                              {availableVersions.map(
                                item => (
                                  <MenuItem
                                    key={
                                      item.id
                                    }
                                    value={
                                      item.id
                                    }
                                  >
                                    {
                                      item.versionLabel
                                    }{' '}
                                    ({item.revision})
                                  </MenuItem>
                                ),
                              )}
                            </TextField>

                            <TextField
                              select
                              label="Mapping scope"
                              value={
                                mapping
                                  .mappingScope
                              }
                              disabled={
                                !editable
                              }
                              onChange={event =>
                                patchMapping(
                                  index,
                                  {
                                    mappingScope:
                                      event
                                        .target
                                        .value,

                                    logicalNodeId:
                              mapping.logicalNodeId,
                                  },
                                )
                              }
                            >
                              {artifactMappingScopes.map(
                                scope => (
                                  <MenuItem
                                    key={
                                      scope
                                    }
                                    value={
                                      scope
                                    }
                                  >
                                    {
                                      scope
                                    }
                                  </MenuItem>
                                ),
                              )}
                            </TextField>

                            {mapping.mappingScope ===
                              'Node' && (
                              <TextField
                                select={
                                  canViewFrameworks
                                }
                                label="Control / requirement / objective"
                                value={
                                  mapping
                                    .logicalNodeId ??
                                  ''
                                }
                                disabled={
                                  !editable ||
                                  !canViewFrameworks ||
                                  nodes.length ===
                                    0
                                }
                                onChange={event =>
                                  patchMapping(
                                    index,
                                    {
                                      logicalNodeId:
                                        event
                                          .target
                                          .value ||
                                        null,
                                    },
                                  )
                                }
                              >
                                {nodes.map(
                                  node => (
                                    <MenuItem
                                      key={
                                        node.logicalNodeId
                                      }
                                      value={
                                        node.logicalNodeId
                                      }
                                    >
                                      {
                                        node.code
                                      }{' '}
                                      -{' '}
                                      {
                                        node.title
                                      }{' '}
                                      [
                                      {
                                        node.canonicalType
                                      }
                                      ]
                                    </MenuItem>
                                  ),
                                )}
                              </TextField>
                            )}
                          </Box>
                        </Paper>
                      )
                    },
                  )}
                </Stack>

                <Divider
                  sx={{ my: 2.5 }}
                />

                <Typography variant="subtitle2">
                  Definition relationships
                </Typography>

                <Typography
                  variant="body2"
                  color="text.secondary"
                  sx={{ mt: 0.5 }}
                >
                  {
                    draft
                      .relationships
                      .length
                  }{' '}
                  relationship
                  {draft.relationships
                    .length === 1
                    ? ''
                    : 's'}{' '}
                  are preserved in this
                  version. Relationship
                  authoring remains governed
                  by the existing definition
                  relationship model and
                  will receive its dedicated
                  selector UI rather than
                  exposing raw identifiers.
                </Typography>
              </CardContent>
            </Card>

            <Card>
              <CardContent
                sx={{ p: 3 }}
              >
                <Typography variant="h6">
                  Published versions
                </Typography>

                <Typography
                  variant="body2"
                  color="text.secondary"
                  sx={{ mt: 0.5 }}
                >
                  Historical versions are
                  immutable. Assessments
                  retain the exact
                  definition version
                  materialized into them.
                </Typography>

                <Stack
                  spacing={1}
                  sx={{ mt: 2 }}
                >
                  {versions.length ===
                    0 && (
                    <Alert severity="info">
                      No published versions
                      exist yet.
                    </Alert>
                  )}

                  {versions.map(
                    version => (
                      <Paper
                        key={
                          version.id
                        }
                        variant="outlined"
                        sx={{ p: 1.7 }}
                      >
                        <Stack
                          direction={{
                            xs: 'column',
                            sm: 'row',
                          }}
                          spacing={1}
                          sx={{
                            justifyContent:
                              'space-between',
                            alignItems: {
                              xs:
                                'stretch',
                              sm:
                                'center',
                            },
                          }}
                        >
                          <Box>
                            <Typography
                              sx={{
                                fontWeight:
                                  700,
                              }}
                            >
                              Version{' '}
                              {
                                version.versionNumber
                              }{' '}
                              -{' '}
                              {
                                version.name
                              }
                            </Typography>

                            <Typography
                              variant="caption"
                              color="text.secondary"
                            >
                              {
                                version.artifactType
                              }
                              {' \u00b7 '}
                              {
                                version.requirementLevel
                              }
                              {' \u00b7 '}
                              {
                                version.collectionMethod
                              }
                            </Typography>
                          </Box>

                          <Button
                            size="small"
                            disabled={busy}
                            onClick={() =>
                              void viewVersion(
                                version.id,
                              )
                            }
                          >
                            View
                          </Button>
                        </Stack>
                      </Paper>
                    ),
                  )}
                </Stack>
              </CardContent>
            </Card>
          </Stack>
        )}
      </Box>

      <Dialog
        open={createOpen}
        onClose={() =>
          !busy &&
          setCreateOpen(false)
        }
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>
          Create Artifact Definition
        </DialogTitle>

        <DialogContent>
          <Stack
            spacing={2}
            sx={{ pt: 1 }}
          >
            <TextField
              autoFocus
              label="Stable key"
              value={newKey}
              helperText="Use a durable lowercase key such as entra-access-review-export."
              onChange={event =>
                setNewKey(
                  event.target.value,
                )
              }
            />

            {source && (
              <Alert severity="info">
                This definition will be
                created as a{' '}
                <strong>
                  {sourceLabel(
                    source.sourceType,
                  )}
                </strong>{' '}
                definition based on the
                active actor/target security
                context.
              </Alert>
            )}
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            disabled={busy}
            onClick={() =>
              setCreateOpen(false)
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            disabled={
              busy ||
              !newKey.trim() ||
              !source
            }
            onClick={() =>
              void handleCreate()
            }
          >
            Create definition
          </Button>
        </DialogActions>
      </Dialog>
    </Stack>
  )
}