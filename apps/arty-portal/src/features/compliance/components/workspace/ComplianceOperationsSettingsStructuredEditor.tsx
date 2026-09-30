// STEP240OBR33CR2B1_STRUCTURED_POLICY_EDITOR
import ComplianceOperationsServiceAccountReviewPolicyEditor
  from './ComplianceOperationsServiceAccountReviewPolicyEditor'
import {
  serviceAccountReviewPolicySaveError,
} from '../../models/complianceOperationsServiceAccountReviewPolicyModel'

import CompliancePendingChangeBannerPolicyControl from './CompliancePendingChangeBannerPolicyControl'
import { requestComplianceWorkspaceRefresh } from '../../models/complianceOperationsWorkspaceEvents'
import {
  useEffect,
  useMemo,
  useState,
} from 'react'

import type {
  ReactNode,
} from 'react'

import {
  Alert,
  Box,
  Button,
  Chip,
  CircularProgress,
  Divider,
  FormControlLabel,
  MenuItem,
  Paper,
  Stack,
  Switch,
  TextField,
  Typography,
} from '@mui/material'

import {
  complianceOperationsSettingsErrorMessage,
  type ComplianceOperationsSettingsSection,
} from '../../../../services/api/complianceOperationsSettings'

import {
  getComplianceSettingsEditorSection,
  listComplianceSettingsInventoryOptions,
  listComplianceSettingsPrincipalOptions,
  listComplianceSettingsSourceConnectionOptions,
  saveComplianceSettingsEditorSection,
  type ComplianceSettingsInventoryOption,
  type ComplianceSettingsPrincipalOption,
  type ComplianceSettingsSourceConnectionOption,
} from '../../../../services/api/complianceOperationsSettingsEditor'

import ComplianceDefenderConnectionOnboardingPanel from './ComplianceDefenderConnectionOnboardingPanel'
import ComplianceAzureConnectionOnboardingPanel
  from './ComplianceAzureConnectionOnboardingPanel'
import ComplianceIntuneConnectionOnboardingPanel from './ComplianceIntuneConnectionOnboardingPanel'

type JsonObject =
  Record<string, unknown>

type PrincipalReference = {
  kind: 'User' | 'Role'
  organizationId: string
  id: string
}

type ReviewTemplateOption = {
  id: string
  name: string
}

type Props = {
  targetKind: string
  targetId: string
  section: ComplianceOperationsSettingsSection
  onSaved?: (
    section:
      ComplianceOperationsSettingsSection,
  ) => void
}

const operationalAreas = [
  'Users',
  'Devices',
  'Groups',
  'PrivilegedAccess',
  'ServiceAccounts',
  'Software',
  'ChangeReviews',
  'ScheduledReviews',
] as const

const reviewScopeKeys = [
  'Users',
  'Devices',
  'Groups',
  'PrivilegedAccess',
  'ServiceAccounts',
  'Software',
] as const

const serviceAccountSignalKeys = [
  'name-pattern',
  'naming-convention-deviation',
  'sign-in-pattern',
  'application-association',
  'privileged-assignment',
  'source-type',
] as const

const privilegeSensitivities = [
  'Critical',
  'High',
  'Elevated',
  'Standard',
] as const

function object(
  value: unknown,
): JsonObject {
  return (
    value !==
      null &&
    typeof value ===
      'object' &&
    !Array.isArray(
      value,
    )
  )
    ? value as JsonObject
    : {}
}

function array(
  value: unknown,
): unknown[] {
  return Array.isArray(
    value,
  )
    ? value
    : []
}

function text(
  value: unknown,
  fallback = '',
) {
  return typeof value ===
    'string'
    ? value
    : fallback
}

function numberValue(
  value: unknown,
  fallback = 0,
) {
  return typeof value ===
      'number' &&
    Number.isFinite(
      value,
    )
    ? value
    : fallback
}

function nullableNumber(
  value: unknown,
) {
  return typeof value ===
      'number' &&
    Number.isFinite(
      value,
    )
    ? value
    : null
}

function booleanValue(
  value: unknown,
  fallback = false,
) {
  return typeof value ===
    'boolean'
    ? value
    : fallback
}

function cloneConfiguration(
  value: unknown,
): JsonObject {
  return JSON.parse(
    JSON.stringify(
      object(
        value,
      ),
    ),
  ) as JsonObject
}

function principalReference(
  value: unknown,
): PrincipalReference | null {
  const candidate =
    object(
      value,
    )

  const kind =
    text(
      candidate.kind,
    )

  const organizationId =
    text(
      candidate.organizationId,
    )

  const id =
    text(
      candidate.id,
    )

  if (
    (
      kind !==
        'User' &&
      kind !==
        'Role'
    ) ||
    !organizationId ||
    !id
  ) {
    return null
  }

  return {
    kind,
    organizationId,
    id,
  }
}

function principalReferences(
  value: unknown,
): PrincipalReference[] {
  return array(
    value,
  )
    .map(
      principalReference,
    )
    .filter(
      (
        item,
      ): item is PrincipalReference =>
        item !==
        null,
    )
}

function stringArray(
  value: unknown,
): string[] {
  return array(
    value,
  )
    .filter(
      (
        item,
      ): item is string =>
        typeof item ===
        'string',
    )
}

function guidArray(
  value: unknown,
): string[] {
  return stringArray(
    value,
  )
}

function integerArray(
  value: unknown,
): number[] {
  return array(
    value,
  )
    .filter(
      (
        item,
      ): item is number =>
        typeof item ===
          'number' &&
        Number.isSafeInteger(
          item,
        ),
    )
}

function keyForPrincipal(
  value: PrincipalReference,
) {
  return (
    `${value.kind}:` +
    `${value.organizationId}:` +
    value.id
  )
}

function formatDate(
  value: string | null | undefined,
) {
  if (!value) {
    return 'Not persisted'
  }

  const parsed =
    new Date(
      value,
    )

  if (
    Number.isNaN(
      parsed.getTime(),
    )
  ) {
    return 'Updated'
  }

  return parsed.toLocaleString()
}

function SectionCard(
  props: Readonly<{
    title: string
    description?: string
    children: ReactNode
  }>,
) {
  return (
    <Paper
      variant="outlined"
      sx={{
        minWidth: 0,
        p: 2,
        borderRadius: 2,
      }}
    >
      <Stack spacing={1.5}>
        <Box>
          <Typography
            variant="subtitle1"
            sx={{ fontWeight: 700 }}
          >
            {props.title}
          </Typography>

          {props.description ? (
            <Typography
              variant="body2"
              color="text.secondary"
            >
              {props.description}
            </Typography>
          ) : null}
        </Box>

        {props.children}
      </Stack>
    </Paper>
  )
}

function PrincipalMultiPicker(
  props: Readonly<{
    targetKind: string
    targetId: string
    sectionKey: string
    kind: 'User' | 'Role'
    label: string
    value: PrincipalReference[]
    replaceSelection?: boolean
    onChange: (
      value: PrincipalReference[],
    ) => void
  }>,
) {
  const [search, setSearch] =
    useState('')

  const [options, setOptions] =
    useState<
      ComplianceSettingsPrincipalOption[]
    >([])

  const [labels, setLabels] =
    useState<
      Record<string, string>
    >({})

  const [loading, setLoading] =
    useState(false)

  const [error, setError] =
    useState<string | null>(
      null,
    )

  const selected =
    props.value.filter(
      value =>
        value.kind ===
        props.kind,
    )

const selectedResolutionKey =
    selected
      .map(
        keyForPrincipal,
      )
      .sort()
      .join('|')

  useEffect(
    () => {
      const selectedReferences =
        props.value.filter(
          value =>
            value.kind ===
            props.kind,
        )

      if (selectedReferences.length === 0) {
        return
      }

      const controller =
        new AbortController()

      const expected =
        new Set(
          selectedReferences.map(
            keyForPrincipal,
          ),
        )

      void listComplianceSettingsPrincipalOptions(
        props.targetKind,
        props.targetId,
        props.sectionKey,
        props.kind,
        '',
        Math.min(
          50,
          Math.max(
            1,
            selectedReferences.length,
          ),
        ),
        controller.signal,
        selectedReferences.map(
          value =>
            value.id,
        ),
      )
        .then(
          resolved => {
            if (
              controller.signal.aborted
            ) {
              return
            }

            setLabels(
              current => {
                const updated = {
                  ...current,
                }

                for (
                  const item of
                    resolved
                ) {
                  const key =
                    `${item.kind}:` +
                    `${item.organizationId}:` +
                    item.id

                  if (
                    expected.has(
                      key,
                    )
                  ) {
                    updated[key] =
                      item.displayName
                  }
                }

                return updated
              },
            )
          },
        )
        .catch(
          () => {
            // Preserve the non-identifying configured fallback label.
          },
        )

      return () =>
        controller.abort()
    },
    [
      props.kind,
      props.sectionKey,
      props.targetId,
      props.targetKind,
      props.value,
      selectedResolutionKey,
    ],
  )

  const searchOptions =
    async () => {
      setLoading(
        true,
      )
      setError(
        null,
      )

      try {
        const next =
          await listComplianceSettingsPrincipalOptions(
            props.targetKind,
            props.targetId,
            props.sectionKey,
            props.kind,
            search,
            25,
          )

        setOptions(
          next,
        )

        setLabels(
          current => {
            const updated = {
              ...current,
            }

            for (
              const item of
              next
            ) {
              updated[
                `${item.kind}:${item.organizationId}:${item.id}`
              ] =
                item.displayName
            }

            return updated
          },
        )
      } catch (cause) {
        setError(
          complianceOperationsSettingsErrorMessage(
            cause,
          ),
        )
      } finally {
        setLoading(
          false,
        )
      }
    }

  const select =
    (
      option:
        ComplianceSettingsPrincipalOption,
    ) => {
      const reference:
        PrincipalReference = {
          kind:
            option.kind,
          organizationId:
            option.organizationId,
          id:
            option.id,
        }

      const key =
        keyForPrincipal(
          reference,
        )

      setLabels(
        current => ({
          ...current,
          [key]:
            option.displayName,
        }),
      )

      const otherKinds =
        props.value.filter(
          value =>
            value.kind !==
            props.kind,
        )

      const currentKind =
        props.replaceSelection
          ? []
          : selected.filter(
              value =>
                keyForPrincipal(
                  value,
                ) !==
                key,
            )

      props.onChange([
        ...otherKinds,
        ...currentKind,
        reference,
      ])
    }

  const remove =
    (
      reference:
        PrincipalReference,
    ) => {
      const key =
        keyForPrincipal(
          reference,
        )

      props.onChange(
        props.value.filter(
          value =>
            keyForPrincipal(
              value,
            ) !==
            key,
        ),
      )
    }

  return (
    <Stack spacing={1}>
      <Typography
        variant="body2"
        sx={{ fontWeight: 600 }}
      >
        {props.label}
      </Typography>

      <Stack
        direction="row"
        spacing={1}
        useFlexGap
        sx={{ flexWrap: 'wrap' }}
      >
        {selected.map(
          (
            reference,
            index,
          ) => {
            const key =
              keyForPrincipal(
                reference,
              )

            return (
              <Chip
                key={key}
                label={
                  labels[key] ??
                  `${
                    props.kind === 'User'
                      ? 'Configured user'
                      : 'Configured role'
                  } ${index + 1}`
                }
                onDelete={() =>
                  remove(
                    reference,
                  )
                }
              />
            )
          },
        )}

        {selected.length ===
        0 ? (
          <Typography
            variant="body2"
            color="text.secondary"
          >
            None configured
          </Typography>
        ) : null}
      </Stack>

      <Stack
        direction={{
          xs: 'column',
          md: 'row',
        }}
        spacing={1}
      >
        <TextField
          size="small"
          fullWidth
          label={`Search ${
            props.kind ===
            'User'
              ? 'users'
              : 'roles'
          }`}
          value={search}
          onChange={event =>
            setSearch(
              event.target.value,
            )
          }
          onKeyDown={event => {
            if (
              event.key ===
              'Enter'
            ) {
              event.preventDefault()
              void searchOptions()
            }
          }}
        />

        <Button
          variant="outlined"
          onClick={() =>
            void searchOptions()
          }
          disabled={loading}
          aria-busy={loading}
          aria-label={
            loading
              ? 'Searching authorized options'
              : 'Search authorized options'
          }
        >
          {loading
            ? (
                <CircularProgress
                  size={18}
                />
              )
            : 'Search'}
        </Button>
      </Stack>

      {error ? (
        <Alert severity="error">
          {error}
        </Alert>
      ) : null}

      {options.length >
      0 ? (
        <Stack
          spacing={0.5}
          sx={{
            maxHeight: 240,
            overflowY: 'auto',
          }}
        >
          {options.map(
            option => (
              <Button
                key={
                  `${option.kind}:` +
                  `${option.organizationId}:` +
                  option.id
                }
                variant="text"
                sx={{
                  justifyContent:
                    'flex-start',
                  textAlign: 'left',
                }}
                onClick={() =>
                  select(
                    option,
                  )
                }
              >
                <Box>
                  <Typography
                    variant="body2"
                    sx={{ fontWeight: 600 }}
                  >
                    {
                      option.displayName
                    }
                  </Typography>

                  {option.detail ? (
                    <Typography
                      variant="caption"
                      color="text.secondary"
                    >
                      {
                        option.detail
                      }
                    </Typography>
                  ) : null}
                </Box>
              </Button>
            ),
          )}
        </Stack>
      ) : null}
    </Stack>
  )
}

function PrincipalSinglePicker(
  props: Readonly<{
    targetKind: string
    targetId: string
    sectionKey: string
    kind: 'User' | 'Role'
    label: string
    value: PrincipalReference | null
    onChange: (
      value:
        PrincipalReference
        | null,
    ) => void
  }>,
) {
  const selected =
    props.value
      ? [props.value]
      : []

  return (
    <PrincipalMultiPicker
      targetKind={
        props.targetKind
      }
      targetId={
        props.targetId
      }
      sectionKey={
        props.sectionKey
      }
      kind={
        props.kind
      }
      label={
        props.label
      }
      value={selected}
      replaceSelection={true}
      onChange={values =>
        props.onChange(
          values.find(
            value =>
              value.kind ===
              props.kind,
          ) ??
            null,
        )
      }
    />
  )
}

function MixedPrincipalPicker(
  props: Readonly<{
    targetKind: string
    targetId: string
    sectionKey: string
    label: string
    value: PrincipalReference[]
    onChange: (
      value: PrincipalReference[],
    ) => void
  }>,
) {
  return (
    <Stack spacing={2}>
      <Typography
        variant="body2"
        sx={{ fontWeight: 700 }}
      >
        {props.label}
      </Typography>

      <PrincipalMultiPicker
        targetKind={
          props.targetKind
        }
        targetId={
          props.targetId
        }
        sectionKey={
          props.sectionKey
        }
        kind="User"
        label="Users"
        value={
          props.value
        }
        onChange={
          props.onChange
        }
      />

      <PrincipalMultiPicker
        targetKind={
          props.targetKind
        }
        targetId={
          props.targetId
        }
        sectionKey={
          props.sectionKey
        }
        kind="Role"
        label="Roles"
        value={
          props.value
        }
        onChange={
          props.onChange
        }
      />
    </Stack>
  )
}

function InventoryMultiPicker(
  props: Readonly<{
    targetKind: string
    targetId: string
    sectionKey: string
    kind: 'User' | 'Device'
    label: string
    value: string[]
    onChange: (
      value: string[],
    ) => void
  }>,
) {
  const [search, setSearch] =
    useState('')

  const [options, setOptions] =
    useState<
      ComplianceSettingsInventoryOption[]
    >([])

  const [labels, setLabels] =
    useState<
      Record<string, string>
    >({})

  const [loading, setLoading] =
    useState(false)

  const [error, setError] =
    useState<string | null>(
      null,
    )

const selectedResolutionKey =
    [...props.value]
      .sort()
      .join('|')

  useEffect(
    () => {
      if (
        props.value.length === 0
      ) {
        return
      }

      const controller =
        new AbortController()

      const expected =
        new Set(
          props.value,
        )

      void listComplianceSettingsInventoryOptions(
        props.targetKind,
        props.targetId,
        props.sectionKey,
        props.kind,
        '',
        Math.min(
          50,
          Math.max(
            1,
            props.value.length,
          ),
        ),
        controller.signal,
        props.value,
      )
        .then(
          resolved => {
            if (
              controller.signal.aborted
            ) {
              return
            }

            setLabels(
              current => {
                const updated = {
                  ...current,
                }

                for (
                  const item of
                    resolved
                ) {
                  if (
                    expected.has(
                      item.id,
                    )
                  ) {
                    updated[item.id] =
                      item.displayName
                  }
                }

                return updated
              },
            )
          },
        )
        .catch(
          () => {
            // Preserve the non-identifying configured fallback label.
          },
        )

      return () =>
        controller.abort()
    },
    [
      props.kind,
      props.sectionKey,
      props.targetId,
      props.targetKind,
      props.value,
      selectedResolutionKey,
    ],
  )

  const searchOptions =
    async () => {
      setLoading(
        true,
      )
      setError(
        null,
      )

      try {
        const next =
          await listComplianceSettingsInventoryOptions(
            props.targetKind,
            props.targetId,
            props.sectionKey,
            props.kind,
            search,
            25,
          )

        setOptions(
          next,
        )

        setLabels(
          current => {
            const updated = {
              ...current,
            }

            for (
              const item of
              next
            ) {
              updated[item.id] =
                item.displayName
            }

            return updated
          },
        )
      } catch (cause) {
        setError(
          complianceOperationsSettingsErrorMessage(
            cause,
          ),
        )
      } finally {
        setLoading(
          false,
        )
      }
    }

  const select =
    (
      option:
        ComplianceSettingsInventoryOption,
    ) => {
      setLabels(
        current => ({
          ...current,
          [option.id]:
            option.displayName,
        }),
      )

      props.onChange(
        Array.from(
          new Set([
            ...props.value,
            option.id,
          ]),
        ),
      )
    }

  return (
    <Stack spacing={1}>
      <Typography
        variant="body2"
        sx={{ fontWeight: 600 }}
      >
        {props.label}
      </Typography>

      <Stack
        direction="row"
        spacing={1}
        useFlexGap
        sx={{ flexWrap: 'wrap' }}
      >
        {props.value.map(
          (
            id,
            index,
          ) => (
            <Chip
              key={id}
              label={
                labels[id] ??
                `${
                  props.kind === 'User'
                    ? 'Configured user'
                    : 'Configured device'
                } ${index + 1}`
              }
              onDelete={() =>
                props.onChange(
                  props.value.filter(
                    value =>
                      value !==
                      id,
                  ),
                )
              }
            />
          ),
        )}

        {props.value.length ===
        0 ? (
          <Typography
            variant="body2"
            color="text.secondary"
          >
            No exclusions
          </Typography>
        ) : null}
      </Stack>

      <Stack
        direction={{
          xs: 'column',
          md: 'row',
        }}
        spacing={1}
      >
        <TextField
          size="small"
          fullWidth
          label={`Search ${
            props.kind ===
            'User'
              ? 'users'
              : 'devices'
          }`}
          value={search}
          onChange={event =>
            setSearch(
              event.target.value,
            )
          }
          onKeyDown={event => {
            if (
              event.key ===
              'Enter'
            ) {
              event.preventDefault()
              void searchOptions()
            }
          }}
        />

        <Button
          variant="outlined"
          onClick={() =>
            void searchOptions()
          }
          disabled={loading}
          aria-busy={loading}
          aria-label={
            loading
              ? 'Searching authorized options'
              : 'Search authorized options'
          }
        >
          {loading
            ? (
                <CircularProgress
                  size={18}
                />
              )
            : 'Search'}
        </Button>
      </Stack>

      {error ? (
        <Alert severity="error">
          {error}
        </Alert>
      ) : null}

      {options.length >
      0 ? (
        <Stack
          spacing={0.5}
          sx={{
            maxHeight: 240,
            overflowY: 'auto',
          }}
        >
          {options.map(
            option => (
              <Button
                key={option.id}
                variant="text"
                sx={{
                  justifyContent:
                    'flex-start',
                  textAlign: 'left',
                }}
                disabled={
                  props.value.includes(
                    option.id,
                  )
                }
                onClick={() =>
                  select(
                    option,
                  )
                }
              >
                <Box>
                  <Typography
                    variant="body2"
                    sx={{ fontWeight: 600 }}
                  >
                    {
                      option.displayName
                    }
                  </Typography>

                  {option.detail ? (
                    <Typography
                      variant="caption"
                      color="text.secondary"
                    >
                      {
                        option.detail
                      }
                    </Typography>
                  ) : null}
                </Box>
              </Button>
            ),
          )}
        </Stack>
      ) : null}
    </Stack>
  )
}

function SourceConnectionPicker(
  props: Readonly<{
    targetKind: string
    targetId: string
    sectionKey: string
    connectionId: string | null
    connectionVersionId: string | null
    onChange: (
      value:
        ComplianceSettingsSourceConnectionOption
        | null,
    ) => void
  }>,
) {
  const [search, setSearch] =
    useState('')

  const [options, setOptions] =
    useState<
      ComplianceSettingsSourceConnectionOption[]
    >([])

  const [loading, setLoading] =
    useState(false)

  const [error, setError] =
    useState<string | null>(
      null,
    )

  const selected =
    options.find(
      option =>
        option.connectionId ===
          props.connectionId &&
        option.connectionVersionId ===
          props.connectionVersionId,
    )

useEffect(
    () => {
      if (
        !props.connectionId ||
        !props.connectionVersionId
      ) {
        return
      }

      const controller =
        new AbortController()

      // Resolve persisted source connection without broad catalog enumeration.
      void listComplianceSettingsSourceConnectionOptions(
        props.targetKind,
        props.targetId,
        props.sectionKey,
        '',
        1,
        controller.signal,
        {
          connectionId:
            props.connectionId,

          connectionVersionId:
            props.connectionVersionId,
        },
      )
        .then(
          resolved => {
            if (
              controller.signal.aborted ||
              resolved.length === 0
            ) {
              return
            }

            setOptions(
              current => {
                const next =
                  resolved[0]

                return [
                  next,
                  ...current.filter(
                    item =>
                      item.connectionId !==
                        next.connectionId ||
                      item.connectionVersionId !==
                        next.connectionVersionId,
                  ),
                ]
              },
            )
          },
        )
        .catch(
          () => {
            // Preserve the configured source connection fallback label.
          },
        )

      return () =>
        controller.abort()
    },
    [
      props.connectionId,
      props.connectionVersionId,
      props.sectionKey,
      props.targetId,
      props.targetKind,
    ],
  )

  const searchOptions =
    async () => {
      setLoading(
        true,
      )
      setError(
        null,
      )

      try {
        setOptions(
          await listComplianceSettingsSourceConnectionOptions(
            props.targetKind,
            props.targetId,
            props.sectionKey,
            search,
            25,
          ),
        )
      } catch (cause) {
        setError(
          complianceOperationsSettingsErrorMessage(
            cause,
          ),
        )
      } finally {
        setLoading(
          false,
        )
      }
    }

  return (
    <Stack spacing={1}>
      <Typography
        variant="body2"
        sx={{ fontWeight: 600 }}
      >
        Source connection
      </Typography>

      {props.connectionId &&
      props.connectionVersionId ? (
        <Chip
          label={
            selected
              ? `${selected.key} · ${selected.serviceType} · v${selected.versionNumber}`
              : 'Configured source connection'
          }
          onDelete={() =>
            props.onChange(
              null,
            )
          }
        />
      ) : (
        <Typography
          variant="body2"
          color="text.secondary"
        >
          No connection bound
        </Typography>
      )}

      <Stack
        direction={{
          xs: 'column',
          md: 'row',
        }}
        spacing={1}
      >
        <TextField
          size="small"
          fullWidth
          label="Search authorized connections"
          value={search}
          onChange={event =>
            setSearch(
              event.target.value,
            )
          }
          onKeyDown={event => {
            if (
              event.key ===
              'Enter'
            ) {
              event.preventDefault()
              void searchOptions()
            }
          }}
        />

        <Button
          variant="outlined"
          onClick={() =>
            void searchOptions()
          }
          disabled={loading}
          aria-busy={loading}
          aria-label={
            loading
              ? 'Searching authorized options'
              : 'Search authorized options'
          }
        >
          {loading
            ? (
                <CircularProgress
                  size={18}
                />
              )
            : 'Search'}
        </Button>
      </Stack>

      {error ? (
        <Alert severity="warning">
          {error}
        </Alert>
      ) : null}

      {options.map(
        option => (
          <Button
            key={
              `${option.connectionId}:` +
              option.connectionVersionId
            }
            variant="text"
            sx={{
              justifyContent:
                'flex-start',
            }}
            onClick={() =>
              props.onChange(
                option,
              )
            }
          >
            {option.key} · {
              option.serviceType
            } · {
              option.cloudEnvironment
            } · v{
              option.versionNumber
            }
          </Button>
        ),
      )}
    </Stack>
  )
}

function IntegerListEditor(
  props: Readonly<{
    label: string
    value: number[]
    minimum?: number
    maximum?: number
    onChange: (
      value: number[],
    ) => void
  }>,
) {
  const [draft, setDraft] =
    useState('')

  const add =
    () => {
      const parsed =
        Number(
          draft,
        )

      if (
        !Number.isSafeInteger(
          parsed,
        )
      ) {
        return
      }

      if (
        props.minimum !==
          undefined &&
        parsed <
          props.minimum
      ) {
        return
      }

      if (
        props.maximum !==
          undefined &&
        parsed >
          props.maximum
      ) {
        return
      }

      props.onChange(
        Array.from(
          new Set([
            ...props.value,
            parsed,
          ]),
        ).sort(
          (
            left,
            right,
          ) =>
            left - right,
        ),
      )

      setDraft(
        '',
      )
    }

  return (
    <Stack spacing={1}>
      <Typography
        variant="body2"
        sx={{ fontWeight: 600 }}
      >
        {props.label}
      </Typography>

      <Stack
        direction="row"
        spacing={1}
        useFlexGap
        sx={{ flexWrap: 'wrap' }}
      >
        {props.value.map(
          value => (
            <Chip
              key={value}
              label={String(
                value,
              )}
              onDelete={() =>
                props.onChange(
                  props.value.filter(
                    item =>
                      item !==
                      value,
                  ),
                )
              }
            />
          ),
        )}
      </Stack>

      <Stack
        direction="row"
        spacing={1}
      >
        <TextField
          size="small"
          type="number"
          label="Add value"
          value={draft}
          onChange={event =>
            setDraft(
              event.target.value,
            )
          }
        />

        <Button
          variant="outlined"
          onClick={add}
        >
          Add
        </Button>
      </Stack>
    </Stack>
  )
}

function StringListEditor(
  props: Readonly<{
    label: string
    value: string[]
    addLabel: string
    onChange: (
      value: string[],
    ) => void
  }>,
) {
  const [draft, setDraft] =
    useState('')

  const add =
    () => {
      const normalized =
        draft.trim()

      if (!normalized) {
        return
      }

      props.onChange(
        Array.from(
          new Set([
            ...props.value,
            normalized,
          ]),
        ),
      )

      setDraft(
        '',
      )
    }

  return (
    <Stack spacing={1}>
      <Typography
        variant="body2"
        sx={{ fontWeight: 600 }}
      >
        {props.label}
      </Typography>

      <Stack spacing={1}>
        {props.value.map(
          (
            value,
            index,
          ) => (
            <Stack
              key={`${value}:${index}`}
              direction={{
                xs: 'column',
                md: 'row',
              }}
              spacing={1}
            >
              <TextField
                size="small"
                fullWidth
                value={value}
                onChange={event => {
                  const next = [
                    ...props.value,
                  ]

                  next[index] =
                    event.target.value

                  props.onChange(
                    next,
                  )
                }}
              />

              <Button
                variant="outlined"
                onClick={() =>
                  props.onChange(
                    props.value.filter(
                      (
                        _,
                        itemIndex,
                      ) =>
                        itemIndex !==
                        index,
                    ),
                  )
                }
              >
                Remove
              </Button>
            </Stack>
          ),
        )}
      </Stack>

      <Stack
        direction={{
          xs: 'column',
          md: 'row',
        }}
        spacing={1}
      >
        <TextField
          size="small"
          fullWidth
          label={
            props.addLabel
          }
          value={draft}
          onChange={event =>
            setDraft(
              event.target.value,
            )
          }
        />

        <Button
          variant="outlined"
          onClick={add}
        >
          Add
        </Button>
      </Stack>
    </Stack>
  )
}

function ResponsibilitiesEditor(
  props: Readonly<{
    targetKind: string
    targetId: string
    sectionKey: string
    configuration: JsonObject
    onChange: (
      value: JsonObject,
    ) => void
  }>,
) {
  const areas =
    array(
      props.configuration.areas,
    ).map(
      object,
    )

  const updateArea =
    (
      index: number,
      next: JsonObject,
    ) => {
      const updated = [
        ...areas,
      ]

      updated[index] =
        next

      props.onChange({
        ...props.configuration,
        areas:
          updated,
      })
    }

  return (
    <Stack spacing={2}>
      {areas.map(
        (
          area,
          index,
        ) => {
          const name =
            text(
              area.operationalArea,
              `Area ${index + 1}`,
            )

          return (
            <SectionCard
              key={`${name}:${index}`}
              title={name}
              description="Governed operational ownership and escalation routing."
            >
              <PrincipalSinglePicker
                targetKind={
                  props.targetKind
                }
                targetId={
                  props.targetId
                }
                sectionKey={
                  props.sectionKey
                }
                kind="User"
                label="Primary reviewer"
                value={
                  principalReference(
                    area.primaryReviewer,
                  )
                }
                onChange={value =>
                  updateArea(
                    index,
                    {
                      ...area,
                      primaryReviewer:
                        value,
                    },
                  )
                }
              />

              <PrincipalSinglePicker
                targetKind={
                  props.targetKind
                }
                targetId={
                  props.targetId
                }
                sectionKey={
                  props.sectionKey
                }
                kind="User"
                label="Backup reviewer"
                value={
                  principalReference(
                    area.backupReviewer,
                  )
                }
                onChange={value =>
                  updateArea(
                    index,
                    {
                      ...area,
                      backupReviewer:
                        value,
                    },
                  )
                }
              />

              <PrincipalMultiPicker
                targetKind={
                  props.targetKind
                }
                targetId={
                  props.targetId
                }
                sectionKey={
                  props.sectionKey
                }
                kind="Role"
                label="Reviewer roles"
                value={
                  principalReferences(
                    area.reviewerRoles,
                  )
                }
                onChange={value =>
                  updateArea(
                    index,
                    {
                      ...area,
                      reviewerRoles:
                        value,
                    },
                  )
                }
              />

              <PrincipalSinglePicker
                targetKind={
                  props.targetKind
                }
                targetId={
                  props.targetId
                }
                sectionKey={
                  props.sectionKey
                }
                kind="User"
                label="Escalation manager"
                value={
                  principalReference(
                    area.escalationManager,
                  )
                }
                onChange={value =>
                  updateArea(
                    index,
                    {
                      ...area,
                      escalationManager:
                        value,
                    },
                  )
                }
              />

              <PrincipalMultiPicker
                targetKind={
                  props.targetKind
                }
                targetId={
                  props.targetId
                }
                sectionKey={
                  props.sectionKey
                }
                kind="Role"
                label="Escalation roles"
                value={
                  principalReferences(
                    area.escalationRoles,
                  )
                }
                onChange={value =>
                  updateArea(
                    index,
                    {
                      ...area,
                      escalationRoles:
                        value,
                    },
                  )
                }
              />
            </SectionCard>
          )
        },
      )}
    </Stack>
  )
}

function ReviewSchedulesEditor(
  props: Readonly<{
    configuration: JsonObject
    templates: ReviewTemplateOption[]
    onChange: (
      value: JsonObject,
    ) => void
  }>,
) {
  const schedules =
    array(
      props.configuration.schedules,
    ).map(
      object,
    )

  const update =
    (
      index: number,
      next: JsonObject,
    ) => {
      const values = [
        ...schedules,
      ]

      values[index] =
        next

      props.onChange({
        ...props.configuration,
        schedules:
          values,
      })
    }

  const add =
    () => {
      props.onChange({
        ...props.configuration,
        schedules: [
          ...schedules,
          {
            id:
              crypto.randomUUID(),
            name:
              'New review schedule',
            scopeKey:
              'Users',
            responsibilityArea:
              'Users',
            reviewTemplateId:
              null,
            recurrenceRule:
              'FREQ=MONTHLY;INTERVAL=1',
            recurrenceAnchorUtc:
              null,
            timeZoneId:
              'UTC',
            dueAfterDays:
              14,
            scopeFilterJson:
              '{}',
            isEnabled:
              true,
          },
        ],
      })
    }

  return (
    <Stack spacing={2}>
      {schedules.map(
        (
          schedule,
          index,
        ) => {
          const templateId =
            text(
              schedule.reviewTemplateId,
            )

          const templateKnown =
            props.templates.some(
              option =>
                option.id ===
                templateId,
            )

          return (
            <SectionCard
              key={
                text(
                  schedule.id,
                  String(index),
                )
              }
              title={
                text(
                  schedule.name,
                  `Schedule ${index + 1}`,
                )
              }
            >
              <TextField
                size="small"
                label="Name"
                value={
                  text(
                    schedule.name,
                  )
                }
                onChange={event =>
                  update(
                    index,
                    {
                      ...schedule,
                      name:
                        event.target.value,
                    },
                  )
                }
              />

              <TextField
                select
                size="small"
                label="Review scope"
                value={
                  text(
                    schedule.scopeKey,
                    'Users',
                  )
                }
                onChange={event =>
                  update(
                    index,
                    {
                      ...schedule,
                      scopeKey:
                        event.target.value,
                    },
                  )
                }
              >
                {reviewScopeKeys.map(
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
                size="small"
                label="Responsibility area"
                value={
                  text(
                    schedule.responsibilityArea,
                    'Users',
                  )
                }
                onChange={event =>
                  update(
                    index,
                    {
                      ...schedule,
                      responsibilityArea:
                        event.target.value,
                    },
                  )
                }
              >
                {operationalAreas.map(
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
                size="small"
                label="Review template"
                value={
                  templateId
                }
                onChange={event =>
                  update(
                    index,
                    {
                      ...schedule,
                      reviewTemplateId:
                        event.target.value ||
                        null,
                    },
                  )
                }
              >
                <MenuItem value="">
                  No template
                </MenuItem>

                {templateId &&
                !templateKnown ? (
                  <MenuItem
                    value={
                      templateId
                    }
                  >
                    Configured template
                  </MenuItem>
                ) : null}

                {props.templates.map(
                  option => (
                    <MenuItem
                      key={
                        option.id
                      }
                      value={
                        option.id
                      }
                    >
                      {
                        option.name
                      }
                    </MenuItem>
                  ),
                )}
              </TextField>

              <TextField
                size="small"
                label="Recurrence rule"
                value={
                  text(
                    schedule.recurrenceRule,
                  )
                }
                onChange={event =>
                  update(
                    index,
                    {
                      ...schedule,
                      recurrenceRule:
                        event.target.value,
                    },
                  )
                }
                helperText="Use the governed recurrence grammar already enforced by the server."
              />

              <TextField
                size="small"
                label="Recurrence anchor UTC"
                value={
                  text(
                    schedule.recurrenceAnchorUtc,
                  )
                }
                onChange={event =>
                  update(
                    index,
                    {
                      ...schedule,
                      recurrenceAnchorUtc:
                        event.target.value ||
                        null,
                    },
                  )
                }
              />

              <TextField
                size="small"
                label="Time zone"
                value={
                  text(
                    schedule.timeZoneId,
                    'UTC',
                  )
                }
                onChange={event =>
                  update(
                    index,
                    {
                      ...schedule,
                      timeZoneId:
                        event.target.value,
                    },
                  )
                }
              />

              <TextField
                size="small"
                type="number"
                label="Due after days"
                value={
                  numberValue(
                    schedule.dueAfterDays,
                  )
                }
                onChange={event =>
                  update(
                    index,
                    {
                      ...schedule,
                      dueAfterDays:
                        Number(
                          event.target.value,
                        ),
                    },
                  )
                }
              />

              <Alert severity="info">
                The scope filter is preserved as governed configuration and is not exposed as raw JSON.
              </Alert>

              <FormControlLabel
                control={
                  <Switch
                    checked={
                      booleanValue(
                        schedule.isEnabled,
                        true,
                      )
                    }
                    onChange={event =>
                      update(
                        index,
                        {
                          ...schedule,
                          isEnabled:
                            event.target.checked,
                        },
                      )
                    }
                  />
                }
                label="Enabled"
              />

              <Button
                variant="outlined"
                onClick={() =>
                  props.onChange({
                    ...props.configuration,
                    schedules:
                      schedules.filter(
                        (
                          _,
                          itemIndex,
                        ) =>
                          itemIndex !==
                          index,
                      ),
                  })
                }
              >
                Remove schedule
              </Button>
            </SectionCard>
          )
        },
      )}

      <Button
        variant="outlined"
        onClick={add}
      >
        Add review schedule
      </Button>
    </Stack>
  )
}

function ReviewTemplatesEditor(
  props: Readonly<{
    configuration: JsonObject
    onChange: (
      value: JsonObject,
    ) => void
  }>,
) {
  const templates =
    array(
      props.configuration.templates,
    ).map(
      object,
    )

  const update =
    (
      index: number,
      next: JsonObject,
    ) => {
      const values = [
        ...templates,
      ]

      values[index] =
        next

      props.onChange({
        ...props.configuration,
        templates:
          values,
      })
    }

  return (
    <Stack spacing={2}>
      {templates.map(
        (
          template,
          index,
        ) => (
          <SectionCard
            key={
              text(
                template.id,
                String(index),
              )
            }
            title={
              text(
                template.name,
                `Template ${index + 1}`,
              )
            }
          >
            <TextField
              size="small"
              label="Name"
              value={
                text(
                  template.name,
                )
              }
              onChange={event =>
                update(
                  index,
                  {
                    ...template,
                    name:
                      event.target.value,
                  },
                )
              }
            />

            <TextField
              select
              size="small"
              label="Review scope"
              value={
                text(
                  template.scopeKey,
                  'Users',
                )
              }
              onChange={event =>
                update(
                  index,
                  {
                    ...template,
                    scopeKey:
                      event.target.value,
                  },
                )
              }
            >
              {reviewScopeKeys.map(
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
              size="small"
              label="Responsibility area"
              value={
                text(
                  template.responsibilityArea,
                  'Users',
                )
              }
              onChange={event =>
                update(
                  index,
                  {
                    ...template,
                    responsibilityArea:
                      event.target.value,
                  },
                )
              }
            >
              {operationalAreas.map(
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
              size="small"
              label="Recurrence rule"
              value={
                text(
                  template.recurrenceRule,
                )
              }
              onChange={event =>
                update(
                  index,
                  {
                    ...template,
                    recurrenceRule:
                      event.target.value,
                  },
                )
              }
            />

            <TextField
              size="small"
              label="Recurrence anchor UTC"
              value={
                text(
                  template.recurrenceAnchorUtc,
                )
              }
              onChange={event =>
                update(
                  index,
                  {
                    ...template,
                    recurrenceAnchorUtc:
                      event.target.value ||
                      null,
                  },
                )
              }
            />

            <TextField
              size="small"
              label="Time zone"
              value={
                text(
                  template.timeZoneId,
                  'UTC',
                )
              }
              onChange={event =>
                update(
                  index,
                  {
                    ...template,
                    timeZoneId:
                      event.target.value,
                  },
                )
              }
            />

            <TextField
              size="small"
              type="number"
              label="Due after days"
              value={
                numberValue(
                  template.dueAfterDays,
                )
              }
              onChange={event =>
                update(
                  index,
                  {
                    ...template,
                    dueAfterDays:
                      Number(
                        event.target.value,
                      ),
                  },
                )
              }
            />

            <IntegerListEditor
              label="Reminder offsets, days"
              value={
                integerArray(
                  template.reminderOffsetsDays,
                )
              }
              minimum={0}
              maximum={3650}
              onChange={value =>
                update(
                  index,
                  {
                    ...template,
                    reminderOffsetsDays:
                      value,
                  },
                )
              }
            />

            <Alert severity="info">
              The scope filter is preserved as governed configuration and is not exposed as raw JSON.
            </Alert>

            <FormControlLabel
              control={
                <Switch
                  checked={
                    booleanValue(
                      template.isEnabled,
                      true,
                    )
                  }
                  onChange={event =>
                    update(
                      index,
                      {
                        ...template,
                        isEnabled:
                          event.target.checked,
                      },
                    )
                  }
                />
              }
              label="Enabled"
            />

            <Button
              variant="outlined"
              onClick={() =>
                props.onChange({
                  ...props.configuration,
                  templates:
                    templates.filter(
                      (
                        _,
                        itemIndex,
                      ) =>
                        itemIndex !==
                        index,
                    ),
                })
              }
            >
              Remove template
            </Button>
          </SectionCard>
        ),
      )}

      <Button
        variant="outlined"
        onClick={() =>
          props.onChange({
            ...props.configuration,
            templates: [
              ...templates,
              {
                id:
                  crypto.randomUUID(),
                name:
                  'New review template',
                scopeKey:
                  'Users',
                responsibilityArea:
                  'Users',
                recurrenceRule:
                  'FREQ=MONTHLY;INTERVAL=1',
                recurrenceAnchorUtc:
                  null,
                timeZoneId:
                  'UTC',
                dueAfterDays:
                  14,
                scopeFilterJson:
                  '{}',
                reminderOffsetsDays:
                  [],
                isEnabled:
                  true,
              },
            ],
          })
        }
      >
        Add review template
      </Button>
    </Stack>
  )
}

function AlertRulesEditor(
  props: Readonly<{
    targetKind: string
    targetId: string
    sectionKey: string
    canManage: boolean
    configuration: JsonObject
    onChange: (
      value: JsonObject,
    ) => void
  }>,
) {
  const rules =
    array(
      props.configuration.rules,
    ).map(
      object,
    )

  return (
    <Stack spacing={2}>
      <SectionCard title="Pending change banner">
        <CompliancePendingChangeBannerPolicyControl
          value={props.configuration.pendingChangeBannerScope}
          disabled={!props.canManage}
          onChange={pendingChangeBannerScope => props.onChange({
            ...props.configuration, pendingChangeBannerScope,
          })}
        />
      </SectionCard>
      {rules.map(
        (
          rule,
          index,
        ) => (
          <SectionCard
            key={
              text(
                rule.changeType,
                String(index),
              )
            }
            title={
              text(
                rule.changeType,
                `Rule ${index + 1}`,
              )
            }
          >
            <FormControlLabel
              control={
                <Switch
                  checked={
                    booleanValue(
                      rule.isEnabled,
                      true,
                    )
                  }
                  onChange={event => {
                    const next = [
                      ...rules,
                    ]

                    next[index] = {
                      ...rule,
                      isEnabled:
                        event.target.checked,
                    }

                    props.onChange({
                      ...props.configuration,
                      rules:
                        next,
                    })
                  }}
                />
              }
              label="Enabled"
            />

            <MixedPrincipalPicker
              targetKind={
                props.targetKind
              }
              targetId={
                props.targetId
              }
              sectionKey={
                props.sectionKey
              }
              label="Notification recipients"
              value={
                principalReferences(
                  rule.recipients,
                )
              }
              onChange={value => {
                const next = [
                  ...rules,
                ]

                next[index] = {
                  ...rule,
                  recipients:
                    value,
                }

                props.onChange({
                  ...props.configuration,
                  rules:
                    next,
                })
              }}
            />
          </SectionCard>
        ),
      )}
    </Stack>
  )
}

function DeviceCoverageEditor(
  props: Readonly<{
    configuration: JsonObject
    sourceKeys: string[]
    onChange: (
      value: JsonObject,
    ) => void
  }>,
) {
  const required =
    stringArray(
      props.configuration.requiredSourceKeys,
    )

  const choices =
    Array.from(
      new Set([
        ...props.sourceKeys,
        ...required,
      ]),
    )

  return (
    <SectionCard
      title="Required device sources"
      description="A device must be represented by the selected canonical sources to satisfy coverage policy."
    >
      {choices.length ===
      0 ? (
        <Alert severity="info">
          No additional source catalog is visible in the current security context. Existing configuration is preserved.
        </Alert>
      ) : (
        <Stack spacing={0.5}>
          {choices.map(
            source => (
              <FormControlLabel
                key={source}
                control={
                  <Switch
                    checked={
                      required.includes(
                        source,
                      )
                    }
                    onChange={event => {
                      const next =
                        event.target.checked
                          ? Array.from(
                              new Set([
                                ...required,
                                source,
                              ]),
                            )
                          : required.filter(
                              value =>
                                value !==
                                source,
                            )

                      props.onChange({
                        ...props.configuration,
                        requiredSourceKeys:
                          next,
                      })
                    }}
                  />
                }
                label={source}
              />
            ),
          )}
        </Stack>
      )}
    </SectionCard>
  )
}

function InactivityRulesEditor(
  props: Readonly<{
    targetKind: string
    targetId: string
    sectionKey: string
    configuration: JsonObject
    onChange: (
      value: JsonObject,
    ) => void
  }>,
) {
  return (
    <Stack spacing={2}>
      <SectionCard
        title="Inactivity thresholds"
      >
        <TextField
          size="small"
          type="number"
          label="User inactive days"
          value={
            nullableNumber(
              props.configuration.userInactiveDays,
            ) ??
            ''
          }
          onChange={event =>
            props.onChange({
              ...props.configuration,
              userInactiveDays:
                event.target.value
                  ? Number(
                      event.target.value,
                    )
                  : null,
            })
          }
        />

        <TextField
          size="small"
          type="number"
          label="Device inactive days"
          value={
            nullableNumber(
              props.configuration.deviceInactiveDays,
            ) ??
            ''
          }
          onChange={event =>
            props.onChange({
              ...props.configuration,
              deviceInactiveDays:
                event.target.value
                  ? Number(
                      event.target.value,
                    )
                  : null,
            })
          }
        />

        <FormControlLabel
          control={
            <Switch
              checked={
                booleanValue(
                  props.configuration.requireReview,
                  true,
                )
              }
              onChange={event =>
                props.onChange({
                  ...props.configuration,
                  requireReview:
                    event.target.checked,
                })
              }
            />
          }
          label="Require review"
        />

        <TextField
          size="small"
          label="Excluded account review recurrence rule"
          value={
            text(
              props.configuration.excludedAccountReviewRecurrenceRule,
            )
          }
          onChange={event =>
            props.onChange({
              ...props.configuration,
              excludedAccountReviewRecurrenceRule:
                event.target.value ||
                null,
            })
          }
        />
      </SectionCard>

      <SectionCard
        title="Governed exclusions"
      >
        <InventoryMultiPicker
          targetKind={
            props.targetKind
          }
          targetId={
            props.targetId
          }
          sectionKey={
            props.sectionKey
          }
          kind="User"
          label="Excluded users"
          value={
            guidArray(
              props.configuration.excludedCanonicalUserIds,
            )
          }
          onChange={value =>
            props.onChange({
              ...props.configuration,
              excludedCanonicalUserIds:
                value,
            })
          }
        />

        <InventoryMultiPicker
          targetKind={
            props.targetKind
          }
          targetId={
            props.targetId
          }
          sectionKey={
            props.sectionKey
          }
          kind="Device"
          label="Excluded devices"
          value={
            guidArray(
              props.configuration.excludedCanonicalDeviceIds,
            )
          }
          onChange={value =>
            props.onChange({
              ...props.configuration,
              excludedCanonicalDeviceIds:
                value,
            })
          }
        />
      </SectionCard>
    </Stack>
  )
}

function PrivilegeCatalogEditor(
  props: Readonly<{
    configuration: JsonObject
    onChange: (
      value: JsonObject,
    ) => void
  }>,
) {
  const entries =
    array(
      props.configuration.entries,
    ).map(
      object,
    )

  const update =
    (
      index: number,
      next: JsonObject,
    ) => {
      const values = [
        ...entries,
      ]

      values[index] =
        next

      props.onChange({
        ...props.configuration,
        entries:
          values,
      })
    }

  return (
    <Stack spacing={2}>
      {entries.map(
        (
          entry,
          index,
        ) => (
          <SectionCard
            key={
              `${
                text(
                  entry.stableRoleKey,
                )
              }:${index}`
            }
            title={
              text(
                entry.displayName,
                `Privilege ${index + 1}`,
              )
            }
          >
            <TextField
              size="small"
              label="Stable role key"
              value={
                text(
                  entry.stableRoleKey,
                )
              }
              onChange={event =>
                update(
                  index,
                  {
                    ...entry,
                    stableRoleKey:
                      event.target.value,
                  },
                )
              }
            />

            <TextField
              size="small"
              label="Display name"
              value={
                text(
                  entry.displayName,
                )
              }
              onChange={event =>
                update(
                  index,
                  {
                    ...entry,
                    displayName:
                      event.target.value,
                  },
                )
              }
            />

            <TextField
              select
              size="small"
              label="Sensitivity"
              value={
                text(
                  entry.sensitivity,
                  'Standard',
                )
              }
              onChange={event =>
                update(
                  index,
                  {
                    ...entry,
                    sensitivity:
                      event.target.value,
                  },
                )
              }
            >
              {privilegeSensitivities.map(
                sensitivity => (
                  <MenuItem
                    key={
                      sensitivity
                    }
                    value={
                      sensitivity
                    }
                  >
                    {
                      sensitivity
                    }
                  </MenuItem>
                ),
              )}
            </TextField>

            <TextField
              size="small"
              label="Classification key"
              value={
                text(
                  entry.classificationKey,
                )
              }
              onChange={event =>
                update(
                  index,
                  {
                    ...entry,
                    classificationKey:
                      event.target.value,
                  },
                )
              }
            />

            <FormControlLabel
              control={
                <Switch
                  checked={
                    booleanValue(
                      entry.isEnabled,
                      true,
                    )
                  }
                  onChange={event =>
                    update(
                      index,
                      {
                        ...entry,
                        isEnabled:
                          event.target.checked,
                      },
                    )
                  }
                />
              }
              label="Enabled"
            />

            <Button
              variant="outlined"
              onClick={() =>
                props.onChange({
                  ...props.configuration,
                  entries:
                    entries.filter(
                      (
                        _,
                        itemIndex,
                      ) =>
                        itemIndex !==
                        index,
                    ),
                })
              }
            >
              Remove privilege
            </Button>
          </SectionCard>
        ),
      )}

      <Button
        variant="outlined"
        onClick={() =>
          props.onChange({
            ...props.configuration,
            entries: [
              ...entries,
              {
                stableRoleKey:
                  '',
                displayName:
                  '',
                sensitivity:
                  'Standard',
                classificationKey:
                  '',
                isEnabled:
                  true,
              },
            ],
          })
        }
      >
        Add privilege definition
      </Button>
    </Stack>
  )
}

// STEP240OBR33CR2B2LR1_NAMING_CONVENTION_EDITOR
// STEP240OBR33CR2B2LR1R5_PATTERN_EXCLUSIONS_REMOVED
function serviceAccountNamingConventionSaveError(
  configuration: JsonObject,
): string | null {
  const enabled =
    stringArray(configuration.enabledSignalKeys)
      .includes('naming-convention-deviation')

  const rules =
    array(configuration.namingConventionPatterns)
      .map(object)

  for (const rule of rules) {
    const mode = text(rule.mode, 'Include')
    const pattern = text(rule.pattern).trim()

    if (mode === 'Exclude') {
      return 'Pattern-level naming exclusions are no longer supported. Remove this row and use Governed Exclusions for approved account exceptions.'
    }

    if (mode !== 'Include' || !pattern) {
      return 'Every approved naming-convention row requires a regex pattern.'
    }
  }

  if (
    enabled &&
    !rules.some(rule =>
      text(rule.mode, 'Include') === 'Include' &&
      Boolean(text(rule.pattern).trim()),
    )
  ) {
    return 'Add at least one approved naming-convention pattern before enabling this detection signal.'
  }

  return null
}

function ServiceAccountNamingConventionEditor(
  props: Readonly<{
    configuration: JsonObject
    disabled: boolean
    onChange: (value: JsonObject) => void
  }>,
) {
  const rules =
    array(
      props.configuration.namingConventionPatterns,
    ).map(object)

  const update = (
    index: number,
    next: JsonObject,
  ) => {
    const values = [...rules]
    values[index] = next
    props.onChange({
      ...props.configuration,
      namingConventionPatterns: values,
    })
  }

  const validationError =
    serviceAccountNamingConventionSaveError(
      props.configuration,
    )

  return (
    <Stack spacing={1.5}>
      <Typography variant="body2" color="text.secondary">
        Approved patterns define compliant UPN username formats. Accounts that do not match an approved pattern raise the naming-convention deviation signal. Use Governed Exclusions for approved account exceptions. Patterns evaluate only the UPN value before @. Example: ^[a-z]+\.[a-z][a-z&apos;-]*$
      </Typography>

      {validationError && (
        <Alert severity="warning" variant="outlined">
          {validationError}
        </Alert>
      )}

      {rules.map((rule, index) => (
        <Stack
          key={`${text(rule.pattern)}:${index}`}
          direction={{ xs: 'column', md: 'row' }}
          spacing={1}
          sx={{ alignItems: { xs: 'stretch', md: 'center' } }}
        >
          <TextField
            fullWidth
            size="small"
            label="Approved regex pattern"
            value={text(rule.pattern)}
            disabled={props.disabled}
            onChange={event =>
              update(index, {
                ...rule,
                mode: 'Include',
                pattern: event.target.value,
              })
            }
          />

          <Button
            variant="outlined"
            disabled={props.disabled}
            onClick={() =>
              props.onChange({
                ...props.configuration,
                namingConventionPatterns:
                  rules.filter((_, itemIndex) => itemIndex !== index),
              })
            }
          >
            Remove
          </Button>
        </Stack>
      ))}

      <Button
        variant="outlined"
        disabled={props.disabled}
        onClick={() =>
          props.onChange({
            ...props.configuration,
            namingConventionPatterns: [
              ...rules,
              { mode: 'Include', pattern: '' },
            ],
          })
        }
      >
        Add approved naming pattern
      </Button>
    </Stack>
  )
}
function ServiceAccountRulesEditor(
  props: Readonly<{
    targetKind: string
    targetId: string
    sectionKey: string
    configuration: JsonObject
    disabled: boolean
    onChange: (
      value: JsonObject,
    ) => void
  }>,
) {
  const enabled =
    stringArray(
      props.configuration.enabledSignalKeys,
    )

  return (
    <Stack spacing={2}>
      <SectionCard title="Review cadence policy">
        <ComplianceOperationsServiceAccountReviewPolicyEditor
          configuration={props.configuration}
          disabled={props.disabled}
          onChange={props.onChange}
        />
      </SectionCard>

      <SectionCard
        title="Detection signals"
      >
        {serviceAccountSignalKeys.map(
          signal => (
            <FormControlLabel
              key={signal}
              control={
                <Switch
                  checked={
                    enabled.includes(
                      signal,
                    )
                  }
                  onChange={event => {
                    const next =
                      event.target.checked
                        ? Array.from(
                            new Set([
                              ...enabled,
                              signal,
                            ]),
                          )
                        : enabled.filter(
                            value =>
                              value !==
                              signal,
                          )

                    props.onChange({
                      ...props.configuration,
                      enabledSignalKeys:
                        next,
                    })
                  }}
                />
              }
              label={
                signal === 'naming-convention-deviation'
                  ? 'Naming convention deviation'
                  : signal
              }
            />
          ),
        )}

        <TextField
          size="small"
          type="number"
          label="Candidate threshold"
          value={
            numberValue(
              props.configuration.candidateThreshold,
              1,
            )
          }
          onChange={event =>
            props.onChange({
              ...props.configuration,
              candidateThreshold:
                Number(
                  event.target.value,
                ),
            })
          }
        />
      </SectionCard>

      <SectionCard
        title="Name detection"
      >
        <StringListEditor
          label="Name patterns"
          addLabel="Add detection pattern"
          value={
            stringArray(
              props.configuration.namePatterns,
            )
          }
          onChange={value =>
            props.onChange({
              ...props.configuration,
              namePatterns:
                value,
            })
          }
        />
      </SectionCard>
      <SectionCard
        title="Naming convention deviation"
      >
        <ServiceAccountNamingConventionEditor
          configuration={props.configuration}
          disabled={props.disabled}
          onChange={props.onChange}
        />
      </SectionCard>

      <SectionCard
        title="Governed exclusions"
      >
        <InventoryMultiPicker
          targetKind={
            props.targetKind
          }
          targetId={
            props.targetId
          }
          sectionKey={
            props.sectionKey
          }
          kind="User"
          label="Excluded users"
          value={
            guidArray(
              props.configuration.excludedCanonicalUserIds,
            )
          }
          onChange={value =>
            props.onChange({
              ...props.configuration,
              excludedCanonicalUserIds:
                value,
            })
          }
        />
      </SectionCard>
    </Stack>
  )
}

function SoftwareRulesEditor(
  props: Readonly<{
    configuration: JsonObject
    onChange: (
      value: JsonObject,
    ) => void
  }>,
) {
  return (
    <SectionCard
      title="Software governance"
    >
      <FormControlLabel
        control={
          <Switch
            checked={
              booleanValue(
                props.configuration.reviewNewProducts,
                true,
              )
            }
            onChange={event =>
              props.onChange({
                ...props.configuration,
                reviewNewProducts:
                  event.target.checked,
              })
            }
          />
        }
        label="Review new products"
      />

      <FormControlLabel
        control={
          <Switch
            checked={
              booleanValue(
                props.configuration.versionLevelApprovalEnabled,
              )
            }
            onChange={event =>
              props.onChange({
                ...props.configuration,
                versionLevelApprovalEnabled:
                  event.target.checked,
              })
            }
          />
        }
        label="Version level approval"
      />

      <FormControlLabel
        control={
          <Switch
            checked={
              booleanValue(
                props.configuration.allowExceptions,
                true,
              )
            }
            onChange={event =>
              props.onChange({
                ...props.configuration,
                allowExceptions:
                  event.target.checked,
              })
            }
          />
        }
        label="Allow governed exceptions"
      />
    </SectionCard>
  )
}

function EscalationsEditor(
  props: Readonly<{
    targetKind: string
    targetId: string
    sectionKey: string
    configuration: JsonObject
    onChange: (
      value: JsonObject,
    ) => void
  }>,
) {
  return (
    <Stack spacing={2}>
      <SectionCard
        title="Escalation timing"
      >
        <IntegerListEditor
          label="Reminder days before due"
          value={
            integerArray(
              props.configuration.reminderDaysBeforeDue,
            )
          }
          minimum={0}
          maximum={3650}
          onChange={value =>
            props.onChange({
              ...props.configuration,
              reminderDaysBeforeDue:
                value,
            })
          }
        />

        <TextField
          size="small"
          type="number"
          label="Escalate days past due"
          value={
            nullableNumber(
              props.configuration.escalateDaysPastDue,
            ) ??
            ''
          }
          onChange={event =>
            props.onChange({
              ...props.configuration,
              escalateDaysPastDue:
                event.target.value
                  ? Number(
                      event.target.value,
                    )
                  : null,
            })
          }
        />
      </SectionCard>

      <SectionCard
        title="Escalation recipients"
      >
        <MixedPrincipalPicker
          targetKind={
            props.targetKind
          }
          targetId={
            props.targetId
          }
          sectionKey={
            props.sectionKey
          }
          label="Recipients"
          value={
            principalReferences(
              props.configuration.recipients,
            )
          }
          onChange={value =>
            props.onChange({
              ...props.configuration,
              recipients:
                value,
            })
          }
        />
      </SectionCard>
    </Stack>
  )
}

function AssessmentIntegrationEditor(
  props: Readonly<{
    configuration: JsonObject
  }>,
) {
  return (
    <SectionCard
      title="Assessment integration"
      description="The current Compliance Operations contract supports manual Assessment integration."
    >
      <TextField
        size="small"
        label="Integration mode"
        value={
          text(
            props.configuration.mode,
            'Manual',
          )
        }
        disabled
      />
    </SectionCard>
  )
}

function DataSourcesEditor(
  props: Readonly<{
    targetKind: string
    targetId: string
    sectionKey: string
    disabled: boolean
    onServerMutation: () => void
    configuration: JsonObject
    onChange: (
      value: JsonObject,
    ) => void
  }>,
) {
  const sources =
    array(
      props.configuration.sources,
    ).map(
      object,
    )

  const update =
    (
      index: number,
      next: JsonObject,
    ) => {
      const values = [
        ...sources,
      ]

      values[index] =
        next

      props.onChange({
        ...props.configuration,
        sources:
          values,
      })
    }

  return (
    <Stack spacing={2}>
      {sources.map(
        (
          source,
          index,
        ) => (
          <SectionCard
            key={
              text(
                source.sourceKey,
                String(index),
              )
            }
            title={
              text(
                source.sourceKey,
                `Source ${index + 1}`,
              )
            }
          >
            <FormControlLabel
              control={
                <Switch
                  checked={
                    booleanValue(
                      source.isVisible,
                      true,
                    )
                  }
                  onChange={event =>
                    update(
                      index,
                      {
                        ...source,
                        isVisible:
                          event.target.checked,
                      },
                    )
                  }
                />
              }
              label="Visible"
            />

            <TextField
              size="small"
              type="number"
              label="Stale after hours"
              value={
                nullableNumber(
                  source.staleAfterHours,
                ) ??
                ''
              }
              onChange={event =>
                update(
                  index,
                  {
                    ...source,
                    staleAfterHours:
                      event.target.value
                        ? Number(
                            event.target.value,
                          )
                        : null,
                  },
                )
              }
            />

            <TextField
              size="small"
              type="number"
              label="Reconciliation every hours"
              value={
                numberValue(
                  source.reconciliationEveryHours,
                  24,
                )
              }
              onChange={event =>
                update(
                  index,
                  {
                    ...source,
                    reconciliationEveryHours:
                      Number(
                        event.target.value,
                      ),
                  },
                )
              }
            />

            {text(source.sourceKey, '') === 'Azure' ? (
              <ComplianceAzureConnectionOnboardingPanel
                targetKind={props.targetKind}
                targetId={props.targetId}
                connectionId={
                  text(
                    source.connectionId,
                  ) || null
                }
                connectionVersionId={
                  text(
                    source.connectionVersionId,
                  ) || null
                }
                disabled={props.disabled}
                onServerMutation={props.onServerMutation}
              />
            ) : text(source.sourceKey, '') === 'Intune' ? (
              <ComplianceIntuneConnectionOnboardingPanel
                targetKind={props.targetKind}
                targetId={props.targetId}
                connectionId={
                  text(
                    source.connectionId,
                  ) || null
                }
                connectionVersionId={
                  text(
                    source.connectionVersionId,
                  ) || null
                }
                disabled={props.disabled}
                onServerMutation={props.onServerMutation}
              />
            ) : text(source.sourceKey, '') === 'Defender' ? (
              <ComplianceDefenderConnectionOnboardingPanel
                targetKind={props.targetKind}
                targetId={props.targetId}
                connectionId={
                  text(
                    source.connectionId,
                  ) || null
                }
                connectionVersionId={
                  text(
                    source.connectionVersionId,
                  ) || null
                }
                disabled={props.disabled}
                onServerMutation={props.onServerMutation}
              />
            ) : (
<SourceConnectionPicker
              targetKind={
                props.targetKind
              }
              targetId={
                props.targetId
              }
              sectionKey={
                props.sectionKey
              }
              connectionId={
                text(
                  source.connectionId,
                ) ||
                null
              }
              connectionVersionId={
                text(
                  source.connectionVersionId,
                ) ||
                null
              }
              onChange={value =>
                update(
                  index,
                  {
                    ...source,
                    connectionId:
                      value?.connectionId ??
                      null,
                    connectionVersionId:
                      value?.connectionVersionId ??
                      null,
                  },
                )
              }
            />
            )}
          </SectionCard>
        ),
      )}
    </Stack>
  )
}

function StructuredSection(
  props: Readonly<{
    targetKind: string
    targetId: string
    sectionKey: string
    canManage: boolean
    configuration: JsonObject
    disabled?: boolean
    sourceKeys: string[]
    templates: ReviewTemplateOption[]
    onServerMutation: () => void
    onChange: (
      value: JsonObject,
    ) => void
  }>,
) {
  switch (
    props.sectionKey
  ) {
    case 'responsibilities':
      return (
        <ResponsibilitiesEditor
          targetKind={
            props.targetKind
          }
          targetId={
            props.targetId
          }
          sectionKey={
            props.sectionKey
          }
          configuration={
            props.configuration
          }
          onChange={
            props.onChange
          }
        />
      )

    case 'review-schedules':
      return (
        <ReviewSchedulesEditor
          configuration={
            props.configuration
          }
          templates={
            props.templates
          }
          onChange={
            props.onChange
          }
        />
      )

    case 'review-templates':
      return (
        <ReviewTemplatesEditor
          configuration={
            props.configuration
          }
          onChange={
            props.onChange
          }
        />
      )

    case 'alert-rules':
      return (
        <AlertRulesEditor
          canManage={props.canManage}
          targetKind={
            props.targetKind
          }
          targetId={
            props.targetId
          }
          sectionKey={
            props.sectionKey
          }
          configuration={
            props.configuration
          }
          onChange={
            props.onChange
          }
        />
      )

    case 'device-coverage-rules':
      return (
        <DeviceCoverageEditor
          configuration={
            props.configuration
          }
          sourceKeys={
            props.sourceKeys
          }
          onChange={
            props.onChange
          }
        />
      )

    case 'inactivity-rules':
      return (
        <InactivityRulesEditor
          targetKind={
            props.targetKind
          }
          targetId={
            props.targetId
          }
          sectionKey={
            props.sectionKey
          }
          configuration={
            props.configuration
          }
          onChange={
            props.onChange
          }
        />
      )

    case 'privilege-catalog':
      return (
        <PrivilegeCatalogEditor
          configuration={
            props.configuration
          }
          onChange={
            props.onChange
          }
        />
      )

    case 'service-account-rules':
      return (
        <ServiceAccountRulesEditor
          disabled={props.disabled ?? true}
          targetKind={
            props.targetKind
          }
          targetId={
            props.targetId
          }
          sectionKey={
            props.sectionKey
          }
          configuration={
            props.configuration
          }
          onChange={
            props.onChange
          }
        />
      )

    case 'software-rules':
      return (
        <SoftwareRulesEditor
          configuration={
            props.configuration
          }
          onChange={
            props.onChange
          }
        />
      )

    case 'escalations':
      return (
        <EscalationsEditor
          targetKind={
            props.targetKind
          }
          targetId={
            props.targetId
          }
          sectionKey={
            props.sectionKey
          }
          configuration={
            props.configuration
          }
          onChange={
            props.onChange
          }
        />
      )

    case 'assessment-integration':
      return (
        <AssessmentIntegrationEditor
          configuration={
            props.configuration
          }
        />
      )

    case 'data-sources':
      return (
        <DataSourcesEditor
          targetKind={
            props.targetKind
          }
          targetId={
            props.targetId
          }
          sectionKey={
            props.sectionKey
          }
          disabled={
            props.disabled ?? true
          }
          onServerMutation={
            props.onServerMutation
          }
          configuration={
            props.configuration
          }
          onChange={
            props.onChange
          }
        />
      )

    default:
      return (
        <Alert severity="error">
          This Settings section does not have a governed structured editor.
        </Alert>
      )
  }
}

export default function
ComplianceOperationsSettingsStructuredEditor(
  props: Readonly<Props>,
) {
  const [current, setCurrent] =
    useState(
      props.section,
    )

  const [
    configuration,
    setConfiguration,
  ] =
    useState<JsonObject>(
      () =>
        cloneConfiguration(
          props.section.configuration,
        ),
    )

  const [loading, setLoading] =
    useState(true)

  const [saving, setSaving] =
    useState(false)

  const [error, setError] =
    useState<string | null>(
      null,
    )

  const [notice, setNotice] =
    useState<string | null>(
      null,
    )

  const [
    sourceKeys,
    setSourceKeys,
  ] =
    useState<string[]>(
      [],
    )

  const [
    templates,
    setTemplates,
  ] =
    useState<
      ReviewTemplateOption[]
    >([])

  useEffect(
    () => {
      const controller =
        new AbortController()

      void getComplianceSettingsEditorSection(
        props.targetKind,
        props.targetId,
        props.section.sectionKey,
        props.section.canManage,
        controller.signal,
      )
        .then(
          live => {
            setCurrent(
              live,
            )
            setConfiguration(
              cloneConfiguration(
                live.configuration,
              ),
            )
          },
        )
        .catch(
          cause => {
            if (
              controller.signal.aborted
            ) {
              return
            }

            setError(
              complianceOperationsSettingsErrorMessage(
                cause,
              ),
            )
          },
        )
        .finally(
          () => {
            if (
              !controller.signal.aborted
            ) {
              setLoading(
                false,
              )
            }
          },
        )

      return () =>
        controller.abort()
    },
    [
      props.targetKind,
      props.targetId,
      props.section.sectionKey,
      props.section.canManage,
    ],
  )

  useEffect(
    () => {
      if (
        props.section.sectionKey !==
        'device-coverage-rules'
      ) {
        return
      }

      const controller =
        new AbortController()

      void getComplianceSettingsEditorSection(
        props.targetKind,
        props.targetId,
        'data-sources',
        false,
        controller.signal,
      )
        .then(
          value => {
            const sources =
              array(
                object(
                  value.configuration,
                ).sources,
              )
                .map(
                  object,
                )
                .map(
                  source =>
                    text(
                      source.sourceKey,
                    ),
                )
                .filter(
                  Boolean,
                )

            setSourceKeys(
              Array.from(
                new Set(
                  sources,
                ),
              ),
            )
          },
        )
        .catch(
          () => {
            if (
              !controller.signal.aborted
            ) {
              setSourceKeys(
                [],
              )
            }
          },
        )

      return () =>
        controller.abort()
    },
    [
      props.targetKind,
      props.targetId,
      props.section.sectionKey,
    ],
  )

  useEffect(
    () => {
      if (
        props.section.sectionKey !==
        'review-schedules'
      ) {
        return
      }

      const controller =
        new AbortController()

      void getComplianceSettingsEditorSection(
        props.targetKind,
        props.targetId,
        'review-templates',
        false,
        controller.signal,
      )
        .then(
          value => {
            const next =
              array(
                object(
                  value.configuration,
                ).templates,
              )
                .map(
                  object,
                )
                .map(
                  template => ({
                    id:
                      text(
                        template.id,
                      ),
                    name:
                      text(
                        template.name,
                        'Configured template',
                      ),
                  }),
                )
                .filter(
                  option =>
                    Boolean(
                      option.id,
                    ),
                )

            setTemplates(
              next,
            )
          },
        )
        .catch(
          () => {
            if (
              !controller.signal.aborted
            ) {
              setTemplates(
                [],
              )
            }
          },
        )

      return () =>
        controller.abort()
    },
    [
      props.targetKind,
      props.targetId,
      props.section.sectionKey,
    ],
  )

  // STEP240OBR33CR2B1_REVIEW_POLICY_SAVE_GATE
  const reviewPolicySaveBlocked =
    current.sectionKey === 'service-account-rules' &&
    serviceAccountReviewPolicySaveError(configuration) !== null

  // STEP240OBR33CR2B2LR1_NAMING_CONVENTION_SAVE_GATE
  const namingConventionSaveBlocked =
    current.sectionKey === 'service-account-rules' &&
    serviceAccountNamingConventionSaveError(configuration) !== null

  const dirty =
    useMemo(
      () =>
        JSON.stringify(
          configuration,
        ) !==
        JSON.stringify(
          object(
            current.configuration,
          ),
        ),
      [
        configuration,
        current.configuration,
      ],
    )

  const reload =
    async () => {
      setLoading(
        true,
      )
      setError(
        null,
      )
      setNotice(
        null,
      )

      try {
        const live =
          await getComplianceSettingsEditorSection(
            props.targetKind,
            props.targetId,
            current.sectionKey,
            current.canManage,
          )

        setCurrent(
          live,
        )
        setConfiguration(
          cloneConfiguration(
            live.configuration,
          ),
        )
      } catch (cause) {
        setError(
          complianceOperationsSettingsErrorMessage(
            cause,
          ),
        )
      } finally {
        setLoading(
          false,
        )
      }
    }

  const save =
    async () => {
      if (
        !current.canManage || !dirty || reviewPolicySaveBlocked || namingConventionSaveBlocked
      ) {
        return
      }

      setSaving(
        true,
      )
      setError(
        null,
      )
      setNotice(
        null,
      )

      try {
        const saved =
          await saveComplianceSettingsEditorSection(
            props.targetKind,
            props.targetId,
            current.sectionKey,
            current.concurrencyToken,
            configuration,
            current.canManage,
          )

        setCurrent(
          saved,
        )
        setConfiguration(
          cloneConfiguration(
            saved.configuration,
          ),
        )
        setNotice(
          'Settings saved successfully.',
        )

        props.onSaved?.(
          saved,
        )

        requestComplianceWorkspaceRefresh(
          props.targetKind,
          props.targetId,
        )
      } catch (cause) {
        setError(
          complianceOperationsSettingsErrorMessage(
            cause,
          ),
        )
      } finally {
        setSaving(
          false,
        )
      }
    }

  if (loading) {
    return (
      <Stack
        role="status"
        aria-label="Loading structured Compliance Operations settings"
        sx={{
          alignItems: 'center',
          justifyContent: 'center',
          minHeight: 240,
        }}
      >
        <CircularProgress />
      </Stack>
    )
  }

  return (
    <Stack
      spacing={2}
      sx={{
        pb: {
          xs: 10,
          sm: 8,
        },
      }}
    >
      <Paper
        variant="outlined"
        sx={{
          p: 2,
          borderRadius: 2,
        }}
      >
        <Stack spacing={1.5}>
          <Stack
            direction={{
              xs: 'column',
              md: 'row',
            }}
            spacing={1}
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
              <Typography
                variant="h6"
                sx={{ fontWeight: 700 }}
              >
                {
                  current.displayName
                }
              </Typography>

              <Typography
                variant="body2"
                color="text.secondary"
              >
                Structured governed configuration
              </Typography>
            </Box>

            <Stack
              direction="row"
              spacing={1}
              useFlexGap
              sx={{ flexWrap: 'wrap' }}
            >
              <Chip
                size="small"
                label={
                  current.isDefault
                    ? 'Default'
                    : 'Persisted'
                }
              />

              <Chip
                size="small"
                label={
                  `Schema v${current.schemaVersion}`
                }
              />

              <Chip
                size="small"
                label={
                  `Version ${current.version}`
                }
              />
            </Stack>
          </Stack>

          <Typography
            variant="caption"
            color="text.secondary"
          >
            Last update: {
              formatDate(
                current.updatedAtUtc,
              )
            }
          </Typography>

          <Divider />

          <Alert severity="info">
            References are selected through authorized Arty pickers. Raw user, role, device, connection, and connection version identifiers are never entered manually.
          </Alert>
        </Stack>
      </Paper>

      {error ? (
        <Alert severity="error">
          {error}
        </Alert>
      ) : null}

      {notice ? (
        <Alert severity="success">
          {notice}
        </Alert>
      ) : null}

      <StructuredSection
        disabled={saving || !current.canManage}
        canManage={current.canManage && !saving}
        targetKind={
          props.targetKind
        }
        targetId={
          props.targetId
        }
        sectionKey={
          current.sectionKey
        }
        configuration={
          configuration
        }
        sourceKeys={
          sourceKeys
        }
        templates={
          templates
        }
        onServerMutation={() => {
          void reload()
        }}
        onChange={
          setConfiguration
        }
      />

      <Paper
        variant="outlined"
        role="group"
        aria-label="Settings save actions"
        sx={{
          position: 'sticky',
          bottom: 12,
          zIndex: 2,
          p: 1.5,
          borderRadius: 2,
          bgcolor:
            'background.paper',
        }}
      >
        <Stack
          direction={{
            xs: 'column',
            sm: 'row',
          }}
          spacing={1}
          sx={{
            justifyContent:
              'flex-end',
          }}
        >
          <Button
            variant="outlined"
            onClick={() =>
              void reload()
            }
            disabled={
              saving ||
              loading
            }
          >
            Reload
          </Button>

          <Button
            variant="contained"
            onClick={() =>
              void save()
            }
            disabled={
              saving || !dirty || !current.canManage || reviewPolicySaveBlocked || namingConventionSaveBlocked
            }
          >
            {saving
              ? 'Saving...'
              : 'Save changes'}
          </Button>
        </Stack>
      </Paper>
    </Stack>
  )
}
