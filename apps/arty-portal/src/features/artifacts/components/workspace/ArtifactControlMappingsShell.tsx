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
  MenuItem,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TextField,
  Typography,
} from '@mui/material'

import AddRoundedIcon from '@mui/icons-material/AddRounded'
import DeleteOutlineRoundedIcon from '@mui/icons-material/DeleteOutlineRounded'
import EditOutlinedIcon from '@mui/icons-material/EditOutlined'
import FileDownloadRoundedIcon from '@mui/icons-material/FileDownloadRounded'

import {
  useMemo,
  useState,
} from 'react'

import {
  addOrganizationArtifactObjectiveMappings,
  removeOrganizationArtifactObjectiveMapping,
  updateOrganizationArtifactObjectiveMappingRationale,
} from '../../../../services/api/organizationArtifacts'

import type {
  OrganizationArtifactLibraryItem,
  OrganizationArtifactObjectiveMapping,
} from '../../../../services/api/organizationArtifacts'

import {
  getFrameworkVersion,
  listFrameworks,
} from '../../../../services/api/frameworks'

import type {
  FrameworkSummary,
} from '../../../../services/api/frameworks'

import {
  artifactControlMappingAllFamilies,
  buildArtifactControlMappingFamilySummaries,
  downloadArtifactControlMappingsExcel,
  filterArtifactControlMappings,
} from '../../models/artifactControlMappingsModel'

import {
  flattenFrameworkObjectives,
} from './creation/ArtifactObjectiveSelectorModel'

import type {
  ArtifactObjectiveOption,
} from './creation/ArtifactObjectiveSelectorModel'

import ArtifactObjectiveMultiSelect from './creation/ArtifactObjectiveMultiSelect'

type Props = {
  organizationId: string
  artifact:
    OrganizationArtifactLibraryItem
  count: number
  mappings:
    readonly OrganizationArtifactObjectiveMapping[]
  canManage: boolean
  onSaved:
    () =>
      void |
      Promise<void>
}

function mutationMessage(
  caught: unknown,
) {
  if (
    typeof caught ===
      'object' &&
    caught !==
      null &&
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
      'Unable to update Artifact Control Mappings.'
    )
  }

  return caught instanceof
    Error
    ? caught.message
    : 'Unable to update Artifact Control Mappings.'
}

function formatTimestamp(
  value:
    string |
    null |
    undefined,
) {
  if (!value) {
    return '—'
  }

  const parsed =
    new Date(value)

  if (
    Number.isNaN(
      parsed.getTime(),
    )
  ) {
    return value
  }

  return parsed.toLocaleString()
}

function mappingControlName(
  mapping:
    OrganizationArtifactObjectiveMapping,
) {
  return (
    [
      mapping.controlCode,
      mapping.controlTitle,
    ]
      .filter(Boolean)
      .join(' — ') ||
    '—'
  )
}

export default function ArtifactControlMappingsShell(
  props: Props,
) {
  const [
    search,
    setSearch,
  ] =
    useState('')

  const [
    family,
    setFamily,
  ] =
    useState(
      artifactControlMappingAllFamilies,
    )

  const [
    message,
    setMessage,
  ] =
    useState<
      string | null
    >(null)

  const [
    error,
    setError,
  ] =
    useState<
      string | null
    >(null)

  const [
    mutationBusy,
    setMutationBusy,
  ] =
    useState(false)

  const [
    addOpen,
    setAddOpen,
  ] =
    useState(false)

  const [
    catalogLoading,
    setCatalogLoading,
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
    selectedFrameworkId,
    setSelectedFrameworkId,
  ] =
    useState('')

  const [
    selectedVersionId,
    setSelectedVersionId,
  ] =
    useState('')

  const [
    objectiveOptions,
    setObjectiveOptions,
  ] =
    useState<
      ArtifactObjectiveOption[]
    >([])

  const [
    selectedObjectives,
    setSelectedObjectives,
  ] =
    useState<
      ArtifactObjectiveOption[]
    >([])

  const [
    rationaleByLogicalId,
    setRationaleByLogicalId,
  ] =
    useState<
      Record<
        string,
        string
      >
    >({})

  const [
    editingMappingId,
    setEditingMappingId,
  ] =
    useState<
      string | null
    >(null)

  const [
    rationaleDraft,
    setRationaleDraft,
  ] =
    useState('')

  const [
    removeTarget,
    setRemoveTarget,
  ] =
    useState<
      OrganizationArtifactObjectiveMapping |
      null
    >(null)

  const canManage =
    props.canManage &&
    !props.artifact.isArchived &&
    !props.artifact.isDeleted

  const familySummaries =
    useMemo(
      () =>
        buildArtifactControlMappingFamilySummaries(
          props.mappings,
        ),
      [
        props.mappings,
      ],
    )

  const filteredMappings =
    useMemo(
      () =>
        filterArtifactControlMappings(
          props.mappings,
          {
            search,
            family,
          },
        ),
      [
        family,
        props.mappings,
        search,
      ],
    )

  const fixedFramework =
    Boolean(
      props.artifact.frameworkId &&
      props.artifact.frameworkVersionId,
    )

  async function loadObjectives(
    frameworkId: string,
    frameworkVersionId: string,
  ) {
    setCatalogLoading(
      true,
    )

    setError(
      null,
    )

    try {
      const version =
        await getFrameworkVersion(
          props.organizationId,
          frameworkId,
          frameworkVersionId,
        )

      const existingLogicalIds =
        new Set(
          props.mappings.map(
            mapping =>
              mapping.logicalNodeId,
          ),
        )

      const available =
        flattenFrameworkObjectives(
          version,
        ).filter(
          objective =>
            !existingLogicalIds.has(
              objective.id,
            ),
        )

      setObjectiveOptions(
        available,
      )

      setSelectedObjectives(
        [],
      )

      setRationaleByLogicalId(
        {},
      )

      setSelectedFrameworkId(
        frameworkId,
      )

      setSelectedVersionId(
        frameworkVersionId,
      )
    } catch (
      caught
    ) {
      setObjectiveOptions(
        [],
      )

      setSelectedObjectives(
        [],
      )

      setError(
        mutationMessage(
          caught,
        ),
      )
    } finally {
      setCatalogLoading(
        false,
      )
    }
  }

  async function openAddDialog() {
    if (!canManage) {
      return
    }

    setMessage(
      null,
    )

    setError(
      null,
    )

    setFrameworks(
      [],
    )

    setObjectiveOptions(
      [],
    )

    setSelectedObjectives(
      [],
    )

    setRationaleByLogicalId(
      {},
    )

    setSelectedFrameworkId(
      props.artifact.frameworkId ??
      '',
    )

    setSelectedVersionId(
      props.artifact.frameworkVersionId ??
      '',
    )

    setAddOpen(
      true,
    )

    if (
      props.artifact.frameworkId &&
      props.artifact.frameworkVersionId
    ) {
      await loadObjectives(
        props.artifact.frameworkId,
        props.artifact.frameworkVersionId,
      )

      return
    }

    setCatalogLoading(
      true,
    )

    try {
      const loaded =
        await listFrameworks(
          props.organizationId,
        )

      setFrameworks(
        loaded.filter(
          framework =>
            !framework.isArchived &&
            Boolean(
              framework.currentPublishedVersionId,
            ),
        ),
      )
    } catch (
      caught
    ) {
      setError(
        mutationMessage(
          caught,
        ),
      )
    } finally {
      setCatalogLoading(
        false,
      )
    }
  }

  async function changeFramework(
    frameworkId: string,
  ) {
    setSelectedFrameworkId(
      frameworkId,
    )

    setSelectedVersionId(
      '',
    )

    setObjectiveOptions(
      [],
    )

    setSelectedObjectives(
      [],
    )

    setRationaleByLogicalId(
      {},
    )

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
      return
    }

    await loadObjectives(
      framework.id,
      framework.currentPublishedVersionId,
    )
  }

  async function saveAddedMappings() {
    if (
      !selectedFrameworkId ||
      !selectedVersionId
    ) {
      setError(
        'Select a Framework with a published version.',
      )

      return
    }

    if (
      selectedObjectives.length ===
      0
    ) {
      setError(
        'Select at least one Objective to map.',
      )

      return
    }

    setMutationBusy(
      true,
    )

    setError(
      null,
    )

    setMessage(
      null,
    )

    try {
      await addOrganizationArtifactObjectiveMappings(
        props.organizationId,
        props.artifact.artifactId,
        props.artifact.concurrencyToken,
        selectedObjectives.map(
          objective => ({
            frameworkId:
              selectedFrameworkId,

            frameworkVersionId:
              selectedVersionId,

            frameworkNodeId:
              objective.frameworkNodeId,

            logicalNodeId:
              objective.id,

            mappingRationale:
              rationaleByLogicalId[
                objective.id
              ]
                ?.trim() ||
              null,
          }),
        ),
      )

      setAddOpen(
        false,
      )

      setMessage(
        `${selectedObjectives.length} Objective mapping${selectedObjectives.length === 1 ? '' : 's'} added.`,
      )

      await props.onSaved()
    } catch (
      caught
    ) {
      setError(
        mutationMessage(
          caught,
        ),
      )
    } finally {
      setMutationBusy(
        false,
      )
    }
  }

  function beginRationaleEdit(
    mapping:
      OrganizationArtifactObjectiveMapping,
  ) {
    if (!canManage) {
      return
    }

    setError(
      null,
    )

    setMessage(
      null,
    )

    setEditingMappingId(
      mapping.mappingId,
    )

    setRationaleDraft(
      mapping.mappingRationale ??
      '',
    )
  }

  async function saveRationale() {
    if (!editingMappingId) {
      return
    }

    setMutationBusy(
      true,
    )

    setError(
      null,
    )

    setMessage(
      null,
    )

    try {
      await updateOrganizationArtifactObjectiveMappingRationale(
        props.organizationId,
        props.artifact.artifactId,
        editingMappingId,
        props.artifact.concurrencyToken,
        rationaleDraft.trim() ||
          null,
      )

      setEditingMappingId(
        null,
      )

      setRationaleDraft(
        '',
      )

      setMessage(
        'Mapping rationale updated.',
      )

      await props.onSaved()
    } catch (
      caught
    ) {
      setError(
        mutationMessage(
          caught,
        ),
      )
    } finally {
      setMutationBusy(
        false,
      )
    }
  }

  async function confirmRemove() {
    if (!removeTarget) {
      return
    }

    setMutationBusy(
      true,
    )

    setError(
      null,
    )

    setMessage(
      null,
    )

    try {
      await removeOrganizationArtifactObjectiveMapping(
        props.organizationId,
        props.artifact.artifactId,
        removeTarget.mappingId,
        props.artifact.concurrencyToken,
      )

      setRemoveTarget(
        null,
      )

      setMessage(
        'Objective mapping removed.',
      )

      await props.onSaved()
    } catch (
      caught
    ) {
      setError(
        mutationMessage(
          caught,
        ),
      )
    } finally {
      setMutationBusy(
        false,
      )
    }
  }

  function exportMappings() {
    if (
      filteredMappings.length ===
      0
    ) {
      return
    }

    downloadArtifactControlMappingsExcel(
      props.artifact.name,
      filteredMappings,
    )
  }

  return (
    <>
      <Stack spacing={2}>
        {error && (
          <Alert
            severity="error"
            onClose={() =>
              setError(
                null,
              )
            }
          >
            {error}
          </Alert>
        )}

        {message && (
          <Alert
            severity="success"
            onClose={() =>
              setMessage(
                null,
              )
            }
          >
            {message}
          </Alert>
        )}

        <Card variant="outlined">
          <CardContent>
            <Stack spacing={2}>
              <Stack
                direction={{
                  xs:
                    'column',
                  md:
                    'row',
                }}
                spacing={1.5}
                sx={{
                  justifyContent:
                    'space-between',
                  alignItems: {
                    md:
                      'center',
                  },
                }}
              >
                <Box>
                  <Typography
                    variant="h6"
                    sx={{
                      fontWeight:
                        800,
                    }}
                  >
                    Control Mappings
                  </Typography>

                  <Typography
                    variant="body2"
                    color="text.secondary"
                    sx={{
                      mt:
                        0.35,
                      maxWidth:
                        900,
                    }}
                  >
                    Govern exact Artifact-to-Objective relationships against the Artifact&apos;s canonical Framework Version.
                  </Typography>
                </Box>

                <Stack
                  direction="row"
                  spacing={1}
                  useFlexGap
                  sx={{
                    flexWrap:
                      'wrap',
                  }}
                >
                  <Button
                    variant="outlined"
                    startIcon={
                      <FileDownloadRoundedIcon />
                    }
                    disabled={
                      filteredMappings.length ===
                      0
                    }
                    onClick={
                      exportMappings
                    }
                  >
                    Export Excel
                  </Button>

                  {canManage && (
                    <Button
                      variant="contained"
                      startIcon={
                        <AddRoundedIcon />
                      }
                      disabled={
                        mutationBusy
                      }
                      onClick={() =>
                        void openAddDialog()
                      }
                    >
                      Add Mapping
                    </Button>
                  )}
                </Stack>
              </Stack>

              {!canManage && (
                <Alert
                  severity="info"
                  variant="outlined"
                >
                  Control Mappings are read-only for this Artifact or current permission context.
                </Alert>
              )}

              <Divider />

              <Box
                sx={{
                  display:
                    'grid',
                  gridTemplateColumns: {
                    xs:
                      '1fr',
                    lg:
                      '260px minmax(0,1fr)',
                  },
                  gap:
                    2,
                  alignItems:
                    'start',
                }}
              >
                <Paper
                  variant="outlined"
                  sx={{
                    p:
                      1.5,
                  }}
                >
                  <Stack spacing={1}>
                    <Typography
                      variant="overline"
                      color="text.secondary"
                    >
                      Mapping Summary
                    </Typography>

                    <Box>
                      <Typography
                        variant="h4"
                        sx={{
                          fontWeight:
                            800,
                        }}
                      >
                        {props.count}
                      </Typography>

                      <Typography
                        variant="caption"
                        color="text.secondary"
                      >
                        Total mapped Objectives
                      </Typography>
                    </Box>

                    <Divider />

                    <Button
                      fullWidth
                      size="small"
                      variant={
                        family ===
                        artifactControlMappingAllFamilies
                          ? 'contained'
                          : 'text'
                      }
                      onClick={() =>
                        setFamily(
                          artifactControlMappingAllFamilies,
                        )
                      }
                      sx={{
                        justifyContent:
                          'space-between',
                      }}
                    >
                      <span>
                        All Families
                      </span>

                      <Chip
                        size="small"
                        label={
                          props.mappings.length
                        }
                      />
                    </Button>

                    {familySummaries.map(
                      summary => (
                        <Button
                          key={
                            summary.name
                          }
                          fullWidth
                          size="small"
                          variant={
                            family ===
                            summary.name
                              ? 'contained'
                              : 'text'
                          }
                          onClick={() =>
                            setFamily(
                              summary.name,
                            )
                          }
                          sx={{
                            justifyContent:
                              'space-between',
                            textAlign:
                              'left',
                          }}
                        >
                          <Typography
                            component="span"
                            variant="body2"
                            sx={{
                              overflow:
                                'hidden',
                              textOverflow:
                                'ellipsis',
                              whiteSpace:
                                'nowrap',
                              mr:
                                1,
                            }}
                          >
                            {
                              summary.name
                            }
                          </Typography>

                          <Chip
                            size="small"
                            label={
                              summary.count
                            }
                          />
                        </Button>
                      ),
                    )}
                  </Stack>
                </Paper>

                <Stack spacing={1.5}>
                  <Stack
                    direction={{
                      xs:
                        'column',
                      md:
                        'row',
                    }}
                    spacing={1.25}
                  >
                    <TextField
                      fullWidth
                      size="small"
                      label="Search mappings"
                      placeholder="Objective, control, family, or rationale"
                      value={
                        search
                      }
                      onChange={
                        event =>
                          setSearch(
                            event.target.value,
                          )
                      }
                    />

                    <TextField
                      select
                      size="small"
                      label="Family"
                      value={
                        family
                      }
                      onChange={
                        event =>
                          setFamily(
                            event.target.value,
                          )
                      }
                      sx={{
                        minWidth: {
                          md:
                            240,
                        },
                      }}
                    >
                      <MenuItem
                        value={
                          artifactControlMappingAllFamilies
                        }
                      >
                        All Families
                      </MenuItem>

                      {familySummaries.map(
                        summary => (
                          <MenuItem
                            key={
                              summary.name
                            }
                            value={
                              summary.name
                            }
                          >
                            {summary.name} ({summary.count})
                          </MenuItem>
                        ),
                      )}
                    </TextField>
                  </Stack>

                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    Showing {filteredMappings.length} of {props.mappings.length} mapping{props.mappings.length === 1 ? '' : 's'}.
                  </Typography>

                  <TableContainer
                    component={Paper}
                    variant="outlined"
                  >
                    <Table
                      size="small"
                      sx={{
                        minWidth:
                          1050,
                      }}
                    >
                      <TableHead>
                        <TableRow>
                          <TableCell>
                            Objective
                          </TableCell>

                          <TableCell>
                            Control Name
                          </TableCell>

                          <TableCell>
                            Family
                          </TableCell>

                          <TableCell
                            sx={{
                              minWidth:
                                280,
                            }}
                          >
                            Rationale
                          </TableCell>

                          <TableCell
                            sx={{
                              minWidth:
                                170,
                            }}
                          >
                            Last Updated
                          </TableCell>

                          <TableCell
                            align="right"
                            sx={{
                              minWidth:
                                210,
                            }}
                          >
                            Actions
                          </TableCell>
                        </TableRow>
                      </TableHead>

                      <TableBody>
                        {filteredMappings.length ===
                          0 && (
                          <TableRow>
                            <TableCell
                              colSpan={6}
                            >
                              <Typography
                                variant="body2"
                                color="text.secondary"
                                sx={{
                                  py:
                                    2,
                                  textAlign:
                                    'center',
                                }}
                              >
                                No Control Mappings match the current search and filter.
                              </Typography>
                            </TableCell>
                          </TableRow>
                        )}

                        {filteredMappings.map(
                          mapping => (
                            <TableRow
                              key={
                                mapping.mappingId
                              }
                              hover
                            >
                              <TableCell
                                sx={{
                                  verticalAlign:
                                    'top',
                                }}
                              >
                                <Typography
                                  variant="body2"
                                  sx={{
                                    fontWeight:
                                      800,
                                  }}
                                >
                                  {
                                    mapping.objectiveCode
                                  }
                                </Typography>

                                <Typography
                                  variant="caption"
                                  color="text.secondary"
                                  sx={{
                                    display:
                                      'block',
                                    mt:
                                      0.35,
                                  }}
                                >
                                  {
                                    mapping.objectiveTitle
                                  }
                                </Typography>
                              </TableCell>

                              <TableCell
                                sx={{
                                  verticalAlign:
                                    'top',
                                }}
                              >
                                <Typography
                                  variant="body2"
                                >
                                  {
                                    mappingControlName(
                                      mapping,
                                    )
                                  }
                                </Typography>
                              </TableCell>

                              <TableCell
                                sx={{
                                  verticalAlign:
                                    'top',
                                }}
                              >
                                <Chip
                                  size="small"
                                  variant="outlined"
                                  label={
                                    mapping.domainTitle
                                      ?.trim() ||
                                    'Other'
                                  }
                                />
                              </TableCell>

                              <TableCell
                                sx={{
                                  verticalAlign:
                                    'top',
                                }}
                              >
                                {editingMappingId ===
                                mapping.mappingId ? (
                                  <Stack spacing={1}>
                                    <TextField
                                      fullWidth
                                      multiline
                                      minRows={3}
                                      label="Mapping Rationale"
                                      value={
                                        rationaleDraft
                                      }
                                      slotProps={{
                                        htmlInput: {
                                          maxLength:
                                            4000,
                                        },
                                      }}
                                      onChange={
                                        event =>
                                          setRationaleDraft(
                                            event.target.value,
                                          )
                                      }
                                    />

                                    <Stack
                                      direction="row"
                                      spacing={1}
                                    >
                                      <Button
                                        size="small"
                                        variant="contained"
                                        disabled={
                                          mutationBusy
                                        }
                                        onClick={() =>
                                          void saveRationale()
                                        }
                                      >
                                        Save
                                      </Button>

                                      <Button
                                        size="small"
                                        disabled={
                                          mutationBusy
                                        }
                                        onClick={() => {
                                          setEditingMappingId(
                                            null,
                                          )

                                          setRationaleDraft(
                                            '',
                                          )
                                        }}
                                      >
                                        Cancel
                                      </Button>
                                    </Stack>
                                  </Stack>
                                ) : (
                                  <Typography
                                    variant="body2"
                                    color={
                                      mapping.mappingRationale
                                        ? 'text.primary'
                                        : 'text.secondary'
                                    }
                                    sx={{
                                      whiteSpace:
                                        'pre-wrap',
                                      lineHeight:
                                        1.55,
                                    }}
                                  >
                                    {
                                      mapping.mappingRationale
                                        ?.trim() ||
                                      'No rationale provided.'
                                    }
                                  </Typography>
                                )}
                              </TableCell>

                              <TableCell
                                sx={{
                                  verticalAlign:
                                    'top',
                                }}
                              >
                                <Typography
                                  variant="body2"
                                >
                                  {
                                    formatTimestamp(
                                      mapping.updatedAtUtc ??
                                      mapping.createdAtUtc,
                                    )
                                  }
                                </Typography>
                              </TableCell>

                              <TableCell
                                align="right"
                                sx={{
                                  verticalAlign:
                                    'top',
                                }}
                              >
                                {canManage ? (
                                  <Stack
                                    direction="row"
                                    spacing={0.5}
                                    sx={{
                                      justifyContent:
                                        'flex-end',
                                    }}
                                  >
                                    <Button
                                      size="small"
                                      startIcon={
                                        <EditOutlinedIcon />
                                      }
                                      disabled={
                                        mutationBusy
                                      }
                                      onClick={() =>
                                        beginRationaleEdit(
                                          mapping,
                                        )
                                      }
                                    >
                                      Edit
                                    </Button>

                                    <Button
                                      size="small"
                                      color="error"
                                      startIcon={
                                        <DeleteOutlineRoundedIcon />
                                      }
                                      disabled={
                                        mutationBusy
                                      }
                                      onClick={() => {
                                        setError(
                                          null,
                                        )

                                        setMessage(
                                          null,
                                        )

                                        setRemoveTarget(
                                          mapping,
                                        )
                                      }}
                                    >
                                      Remove
                                    </Button>
                                  </Stack>
                                ) : (
                                  <Typography
                                    variant="caption"
                                    color="text.secondary"
                                  >
                                    Read only
                                  </Typography>
                                )}
                              </TableCell>
                            </TableRow>
                          ),
                        )}
                      </TableBody>
                    </Table>
                  </TableContainer>
                </Stack>
              </Box>
            </Stack>
          </CardContent>
        </Card>
      </Stack>

      <Dialog
        open={
          addOpen
        }
        onClose={() => {
          if (
            mutationBusy
          ) {
            return
          }

          setAddOpen(
            false,
          )
        }}
        fullWidth
        maxWidth="md"
      >
        <DialogTitle>
          Add Control Mappings
        </DialogTitle>

        <DialogContent dividers>
          <Stack spacing={2}>
            <Typography
              variant="body2"
              color="text.secondary"
            >
              Map this Artifact only to assessable Objectives or SubObjectives from one exact published Framework Version.
            </Typography>

            {fixedFramework ? (
              <Alert
                severity="info"
                variant="outlined"
              >
                New mappings are locked to {
                  props.artifact.frameworkName ??
                  'the Artifact Framework'
                } and its existing exact Framework Version.
              </Alert>
            ) : (
              <TextField
                select
                fullWidth
                label="Framework"
                value={
                  selectedFrameworkId
                }
                disabled={
                  catalogLoading
                }
                onChange={
                  event =>
                    void changeFramework(
                      event.target.value,
                    )
                }
              >
                <MenuItem value="">
                  Select Framework
                </MenuItem>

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
            )}

            {catalogLoading && (
              <Stack
                direction="row"
                spacing={1}
                sx={{
                  alignItems:
                    'center',
                }}
              >
                <CircularProgress
                  size={18}
                />

                <Typography
                  variant="body2"
                  color="text.secondary"
                >
                  Loading Framework Objectives...
                </Typography>
              </Stack>
            )}

            {!catalogLoading &&
              selectedVersionId &&
              objectiveOptions.length ===
                0 && (
                <Alert
                  severity="info"
                  variant="outlined"
                >
                  No additional eligible Objectives are available from this Framework Version.
                </Alert>
              )}

            <ArtifactObjectiveMultiSelect
              value={
                selectedObjectives
              }
              options={
                objectiveOptions
              }
              loading={
                catalogLoading
              }
              disabled={
                !selectedVersionId ||
                catalogLoading
              }
              onChange={
                objectives => {
                  setSelectedObjectives(
                    objectives,
                  )

                  setRationaleByLogicalId(
                    current => {
                      const next:
                        Record<
                          string,
                          string
                        > =
                        {}

                      for (
                        const objective
                        of objectives
                      ) {
                        next[
                          objective.id
                        ] =
                          current[
                            objective.id
                          ] ??
                          ''
                      }

                      return next
                    },
                  )
                }
              }
            />

            {selectedObjectives.length >
              0 && (
              <>
                <Divider />

                <Stack spacing={1.5}>
                  <Typography
                    variant="subtitle2"
                    sx={{
                      fontWeight:
                        800,
                    }}
                  >
                    Mapping Rationale
                  </Typography>

                  {selectedObjectives.map(
                    objective => (
                      <Paper
                        key={
                          objective.id
                        }
                        variant="outlined"
                        sx={{
                          p:
                            1.5,
                        }}
                      >
                        <Stack spacing={1}>
                          <Box>
                            <Typography
                              variant="subtitle2"
                              sx={{
                                fontWeight:
                                  800,
                              }}
                            >
                              {objective.code} — {objective.title}
                            </Typography>

                            <Typography
                              variant="caption"
                              color="text.secondary"
                            >
                              {
                                [
                                  objective.domainTitle,
                                  objective.controlCode,
                                  objective.controlTitle,
                                ]
                                  .filter(Boolean)
                                  .join(' · ') ||
                                'Objective'
                              }
                            </Typography>
                          </Box>

                          <TextField
                            fullWidth
                            multiline
                            minRows={2}
                            label="Why this Artifact supports this Objective"
                            value={
                              rationaleByLogicalId[
                                objective.id
                              ] ??
                              ''
                            }
                            slotProps={{
                              htmlInput: {
                                maxLength:
                                  4000,
                              },
                            }}
                            onChange={
                              event =>
                                setRationaleByLogicalId(
                                  current => ({
                                    ...current,
                                    [
                                      objective.id
                                    ]:
                                      event.target.value,
                                  }),
                                )
                            }
                          />
                        </Stack>
                      </Paper>
                    ),
                  )}
                </Stack>
              </>
            )}
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            disabled={
              mutationBusy
            }
            onClick={() =>
              setAddOpen(
                false,
              )
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            disabled={
              mutationBusy ||
              catalogLoading ||
              selectedObjectives.length ===
                0 ||
              !selectedFrameworkId ||
              !selectedVersionId
            }
            startIcon={
              mutationBusy
                ? (
                    <CircularProgress
                      size={16}
                      color="inherit"
                    />
                  )
                : (
                    <AddRoundedIcon />
                  )
            }
            onClick={() =>
              void saveAddedMappings()
            }
          >
            Add Mapping
          </Button>
        </DialogActions>
      </Dialog>

      <Dialog
        open={
          Boolean(
            removeTarget,
          )
        }
        onClose={() => {
          if (
            mutationBusy
          ) {
            return
          }

          setRemoveTarget(
            null,
          )
        }}
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>
          Remove Mapping
        </DialogTitle>

        <DialogContent dividers>
          <Stack spacing={1.5}>
            <Alert
              severity="warning"
              variant="outlined"
            >
              Removing this mapping changes the Artifact&apos;s canonical Objective relationship and will be recorded in Artifact history.
            </Alert>

            {removeTarget && (
              <Box>
                <Typography
                  variant="subtitle2"
                  sx={{
                    fontWeight:
                      800,
                  }}
                >
                  {
                    removeTarget.objectiveCode
                  } — {
                    removeTarget.objectiveTitle
                  }
                </Typography>

                <Typography
                  variant="body2"
                  color="text.secondary"
                  sx={{
                    mt:
                      0.5,
                  }}
                >
                  {
                    mappingControlName(
                      removeTarget,
                    )
                  }
                </Typography>
              </Box>
            )}
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            disabled={
              mutationBusy
            }
            onClick={() =>
              setRemoveTarget(
                null,
              )
            }
          >
            Cancel
          </Button>

          <Button
            color="error"
            variant="contained"
            disabled={
              mutationBusy
            }
            startIcon={
              mutationBusy
                ? (
                    <CircularProgress
                      size={16}
                      color="inherit"
                    />
                  )
                : (
                    <DeleteOutlineRoundedIcon />
                  )
            }
            onClick={() =>
              void confirmRemove()
            }
          >
            Remove Mapping
          </Button>
        </DialogActions>
      </Dialog>
    </>
  )
}
