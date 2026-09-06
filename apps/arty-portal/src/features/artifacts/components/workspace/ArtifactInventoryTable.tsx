import {
  Box,
  ButtonBase,
  Chip,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TableSortLabel,
  Typography,
} from '@mui/material'

import ArtifactInventoryActions from './ArtifactInventoryActions'

import {
  createArtifactInventoryCardView,
} from './ArtifactInventoryCardViewModel'

import type {
  ArtifactInventoryItem,
} from './ArtifactInventoryItemModel'

import type {
  ArtifactInventorySort,
  ArtifactInventorySortField,
} from './ArtifactInventoryFilterModel'

import type {
  ArtifactWorkspaceTab,
} from '../../models/artifactWorkspaceRouteModel'

type Props = {
  items: ArtifactInventoryItem[]
  sort: ArtifactInventorySort
  onSortChange:
    (value: ArtifactInventorySort) => void
  onOpen?:
    (item: ArtifactInventoryItem) => void
  onOpenTab?:
    (
      item: ArtifactInventoryItem,
      tab: ArtifactWorkspaceTab,
    ) => void
  onEdit?:
    (item: ArtifactInventoryItem) => void
  onDuplicate?:
    (item: ArtifactInventoryItem) => void
  onArchive?:
    (item: ArtifactInventoryItem) => void
  onRestore?:
    (item: ArtifactInventoryItem) => void
  onDelete?:
    (item: ArtifactInventoryItem) => void
  onRestoreDeleted?:
    (item: ArtifactInventoryItem) => void
  onSelect?:
    (item: ArtifactInventoryItem) => void
}

function SortableHeader(
  props: {
    label: string
    field: ArtifactInventorySortField
    sort: ArtifactInventorySort
    onSortChange:
      (value: ArtifactInventorySort) => void
  },
) {
  const active =
    props.sort.field ===
    props.field

  const direction =
    active
      ? props.sort.direction
      : 'asc'

  return (
    <TableCell
      sortDirection={
        active
          ? direction
          : false
      }
    >
      <TableSortLabel
        active={active}
        direction={direction}
        onClick={() => {
          props.onSortChange({
            field:
              props.field,
            direction:
              active &&
              props.sort.direction ===
                'asc'
                ? 'desc'
                : 'asc',
          })
        }}
      >
        {props.label}
      </TableSortLabel>
    </TableCell>
  )
}

export default function ArtifactInventoryTable(
  props: Props,
) {
  return (
    <TableContainer
      component={Paper}
      variant="outlined"
    >
      <Table
        size="medium"
        aria-label="Organization Artifact inventory"
      >
        <TableHead>
          <TableRow>
            <SortableHeader
              label="Artifact Name"
              field="name"
              sort={props.sort}
              onSortChange={
                props.onSortChange
              }
            />

            <SortableHeader
              label="Type"
              field="artifactType"
              sort={props.sort}
              onSortChange={
                props.onSortChange
              }
            />

            <SortableHeader
              label="Framework"
              field="framework"
              sort={props.sort}
              onSortChange={
                props.onSortChange
              }
            />

            <SortableHeader
              label="Objectives Mapped"
              field="objectiveMappingCount"
              sort={props.sort}
              onSortChange={
                props.onSortChange
              }
            />

            <SortableHeader
              label="Assessments Using"
              field="assessmentUseCount"
              sort={props.sort}
              onSortChange={
                props.onSortChange
              }
            />

            <SortableHeader
              label="Collection Type"
              field="collectionMethod"
              sort={props.sort}
              onSortChange={
                props.onSortChange
              }
            />

            <SortableHeader
              label="Last Updated"
              field="lastUpdated"
              sort={props.sort}
              onSortChange={
                props.onSortChange
              }
            />

            <SortableHeader
              label="Status"
              field="status"
              sort={props.sort}
              onSortChange={
                props.onSortChange
              }
            />

            <TableCell align="right">
              Actions
            </TableCell>
          </TableRow>
        </TableHead>

        <TableBody>
          {props.items.map(
            item => {
              const view =
                createArtifactInventoryCardView(
                  item,
                )

              const artifact =
                item.kind ===
                  'organizationArtifact'
                  ? item.artifact
                  : null

              const canOpen =
                Boolean(
                  artifact &&
                  !artifact.isDeleted,
                )

              const rowOpen =
                canOpen
                  ? () => {
                      if (props.onOpen) {
                        props.onOpen(
                          item,
                        )

                        return
                      }

                      props.onSelect?.(
                        item,
                      )
                    }
                  : undefined

              const openTab = (
                tab:
                  ArtifactWorkspaceTab,
              ) => {
                if (!canOpen) {
                  return
                }

                props.onOpenTab?.(
                  item,
                  tab,
                )
              }

              const status =
                artifact?.isDeleted
                  ? 'Deleted'
                  : artifact?.isArchived
                    ? 'Archived'
                    : view.status

              return (
                <TableRow
                  key={item.id}
                  hover={canOpen}
                  onClick={rowOpen}
                  sx={{
                    cursor:
                      rowOpen
                        ? 'pointer'
                        : 'default',
                  }}
                >
                  <TableCell>
                    <Box
                      sx={{
                        minWidth:
                          240,
                        maxWidth:
                          390,
                      }}
                    >
                      <Typography
                        variant="body2"
                        sx={{
                          fontWeight:
                            750,
                        }}
                      >
                        {view.name}
                      </Typography>

                      <Typography
                        variant="caption"
                        color="text.secondary"
                        sx={{
                          display:
                            'block',
                          mt:
                            0.25,
                          overflow:
                            'hidden',
                          textOverflow:
                            'ellipsis',
                          whiteSpace:
                            'nowrap',
                        }}
                        title={
                          view.description
                        }
                      >
                        {view.description}
                      </Typography>
                    </Box>
                  </TableCell>

                  <TableCell>
                    <Chip
                      size="small"
                      variant="outlined"
                      label={view.type}
                    />
                  </TableCell>

                  <TableCell>
                    {view.framework}
                  </TableCell>

                  <TableCell>
                    <ButtonBase
                      disabled={
                        !canOpen ||
                        !props.onOpenTab
                      }
                      onClick={
                        event => {
                          event.stopPropagation()

                          openTab(
                            'details',
                          )
                        }
                      }
                      sx={{
                        borderRadius:
                          1,
                        px:
                          0.5,
                        py:
                          0.25,
                      }}
                    >
                      <Typography
                        variant="body2"
                        sx={{
                          fontWeight:
                            700,
                          color:
                            canOpen &&
                            props.onOpenTab
                              ? 'primary.main'
                              : 'text.primary',
                        }}
                      >
                        {
                          view.controlMappings
                        }
                      </Typography>
                    </ButtonBase>
                  </TableCell>

                  <TableCell>
                    <ButtonBase
                      disabled={
                        !canOpen ||
                        !props.onOpenTab
                      }
                      onClick={
                        event => {
                          event.stopPropagation()

                          openTab(
                            'assessments-using',
                          )
                        }
                      }
                      sx={{
                        borderRadius:
                          1,
                        px:
                          0.5,
                        py:
                          0.25,
                      }}
                    >
                      <Typography
                        variant="body2"
                        sx={{
                          fontWeight:
                            750,
                          color:
                            canOpen &&
                            props.onOpenTab
                              ? 'primary.main'
                              : 'text.primary',
                        }}
                      >
                        {
                          view.assessmentsUsing
                        }
                      </Typography>
                    </ButtonBase>
                  </TableCell>

                  <TableCell>
                    {
                      view.collectionType
                    }
                  </TableCell>

                  <TableCell>
                    <Typography
                      variant="body2"
                      color={
                        view.lastUpdated ===
                          'Not available'
                          ? 'text.secondary'
                          : 'text.primary'
                      }
                    >
                      {
                        view.lastUpdated
                      }
                    </Typography>
                  </TableCell>

                  <TableCell>
                    <Chip
                      size="small"
                      variant="outlined"
                      color={
                        artifact?.isDeleted
                          ? 'error'
                          : artifact?.isArchived
                            ? 'warning'
                            : 'default'
                      }
                      label={status}
                    />
                  </TableCell>

                  <TableCell align="right">
                    <Stack
                      direction="row"
                      sx={{
                        justifyContent:
                          'flex-end',
                      }}
                    >
                      <ArtifactInventoryActions
                        onOpen={
                          canOpen &&
                          props.onOpen
                            ? () =>
                                props.onOpen?.(
                                  item,
                                )
                            : undefined
                        }
                        onEdit={
                          artifact &&
                          !artifact.isArchived &&
                          !artifact.isDeleted &&
                          props.onEdit
                            ? () =>
                                props.onEdit?.(
                                  item,
                                )
                            : undefined
                        }
                        onDuplicate={
                          artifact &&
                          !artifact.isDeleted &&
                          props.onDuplicate
                            ? () =>
                                props.onDuplicate?.(
                                  item,
                                )
                            : undefined
                        }
                        onArchive={
                          artifact &&
                          !artifact.isArchived &&
                          !artifact.isDeleted &&
                          props.onArchive
                            ? () =>
                                props.onArchive?.(
                                  item,
                                )
                            : undefined
                        }
                        onRestore={
                          artifact?.isArchived &&
                          !artifact.isDeleted &&
                          props.onRestore
                            ? () =>
                                props.onRestore?.(
                                  item,
                                )
                            : undefined
                        }
                        onDelete={
                          artifact &&
                          !artifact.isDeleted &&
                          props.onDelete
                            ? () =>
                                props.onDelete?.(
                                  item,
                                )
                            : undefined
                        }
                        onRestoreDeleted={
                          artifact?.isDeleted &&
                          props.onRestoreDeleted
                            ? () =>
                                props.onRestoreDeleted?.(
                                  item,
                                )
                            : undefined
                        }
                      />
                    </Stack>
                  </TableCell>
                </TableRow>
              )
            },
          )}
        </TableBody>
      </Table>
    </TableContainer>
  )
}
