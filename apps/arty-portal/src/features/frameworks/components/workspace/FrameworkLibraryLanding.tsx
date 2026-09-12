import {
  useEffect,
  useMemo,
  useState,
  type MouseEvent,
} from 'react'

import SearchRoundedIcon from '@mui/icons-material/SearchRounded'
import ViewListRoundedIcon from '@mui/icons-material/ViewListRounded'
import ViewModuleRoundedIcon from '@mui/icons-material/ViewModuleRounded'
import AccountTreeRoundedIcon from '@mui/icons-material/AccountTreeRounded'
import BookmarkBorderRoundedIcon from '@mui/icons-material/BookmarkBorderRounded'
import CheckRoundedIcon from '@mui/icons-material/CheckRounded'
import UploadFileRoundedIcon from '@mui/icons-material/UploadFileRounded'
import ViewColumnRoundedIcon from '@mui/icons-material/ViewColumnRounded'

import {
  Box,
  Button,
  Card,
  CardActionArea,
  CardContent,
  Checkbox,
  Chip,
  Divider,
  InputAdornment,
  ListItemIcon,
  ListItemText,
  Menu,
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
  ToggleButton,
  ToggleButtonGroup,
  Typography,
} from '@mui/material'

import type {
  FrameworkSummary,
} from '../../../../services/api/frameworks'

import {
  defaultFrameworkLibraryColumnIds,
  frameworkLibraryColumns,
  frameworkLibrarySavedViews,
  readFrameworkLibraryPresentationPreference,
  writeFrameworkLibraryPresentationPreference,
  type FrameworkLibraryColumnId,
  type FrameworkLibraryLifecycleFilter,
  type FrameworkLibrarySavedView,
  type FrameworkLibrarySort,
  type FrameworkLibrarySourceFilter,
  type FrameworkLibraryViewMode,
  type FrameworkLibraryCardDensity,
} from './FrameworkLibraryViewModel'

type Props = {
  items: FrameworkSummary[]
  search: string
  preferenceScope: string
  canManage: boolean
  onSearchChange:
    (value: string) => void
  onOpen:
    (frameworkId: string) => void
  onImport:
    () => void
}

function sourceLabel(
  item: FrameworkSummary,
) {
  return item.layer ===
    'OrganizationConfiguration'
    ? 'Organization / Provider'
    : 'Arty-managed'
}

function lifecycleLabel(
  item: FrameworkSummary,
) {
  return item.isArchived
    ? 'Archived'
    : 'Active'
}

function timestamp(
  item: FrameworkSummary,
) {
  const raw =
    item.updatedAtUtc ??
    item.createdAtUtc

  const value =
    Date.parse(
      raw,
    )

  return Number.isNaN(
    value,
  )
    ? 0
    : value
}

export default function FrameworkLibraryLanding({
  items,
  search,
  preferenceScope,
  canManage,
  onSearchChange,
  onOpen,
  onImport,
}: Props) {
  const [
    presentation,
    setPresentation,
  ] =
    useState(
      () =>
        readFrameworkLibraryPresentationPreference(
          preferenceScope,
        ),
    )

  const [
    lifecycle,
    setLifecycle,
  ] =
    useState<FrameworkLibraryLifecycleFilter>(
      'active',
    )

  const [
    source,
    setSource,
  ] =
    useState<FrameworkLibrarySourceFilter>(
      'all',
    )

  const [
    sort,
    setSort,
  ] =
    useState<FrameworkLibrarySort>(
      'name-asc',
    )

  const [
    activeSavedViewId,
    setActiveSavedViewId,
  ] =
    useState<string | null>(
      'active',
    )

  const [
    savedViewAnchor,
    setSavedViewAnchor,
  ] =
    useState<HTMLElement | null>(
      null,
    )

  const [
    columnsAnchor,
    setColumnsAnchor,
  ] =
    useState<HTMLElement | null>(
      null,
    )

  const viewMode =
    presentation.viewMode

  const density =
    presentation.density

  const visibleColumns =
    presentation.visibleColumns

  useEffect(
    () => {
      writeFrameworkLibraryPresentationPreference(
        preferenceScope,
        presentation,
      )
    },
    [
      preferenceScope,
      presentation,
    ],
  )

  const filteredItems =
    useMemo(
      () => {
        const normalizedSearch =
          search
            .trim()
            .toLowerCase()

        const filtered =
          items.filter(
            item => {
              if (
                lifecycle ===
                  'active' &&
                item.isArchived
              ) {
                return false
              }

              if (
                lifecycle ===
                  'archived' &&
                !item.isArchived
              ) {
                return false
              }

              if (
                source ===
                  'managed' &&
                item.layer ===
                  'OrganizationConfiguration'
              ) {
                return false
              }

              if (
                source ===
                  'organization' &&
                item.layer !==
                  'OrganizationConfiguration'
              ) {
                return false
              }

              if (
                !normalizedSearch
              ) {
                return true
              }

              return [
                item.name,
                item.code,
                item.layer,
                sourceLabel(
                  item,
                ),
                lifecycleLabel(
                  item,
                ),
              ].some(
                value =>
                  value
                    .toLowerCase()
                    .includes(
                      normalizedSearch,
                    ),
              )
            },
          )
          .slice()

        filtered.sort(
          (
            left,
            right,
          ) => {
            switch (
              sort
            ) {
              case 'name-desc':
                return right.name.localeCompare(
                  left.name,
                )

              case 'updated-desc':
                return (
                  timestamp(
                    right,
                  ) -
                  timestamp(
                    left,
                  )
                )

              case 'updated-asc':
                return (
                  timestamp(
                    left,
                  ) -
                  timestamp(
                    right,
                  )
                )

              default:
                return left.name.localeCompare(
                  right.name,
                )
            }
          },
        )

        return filtered
      },
      [
        items,
        lifecycle,
        search,
        sort,
        source,
      ],
    )

  const cardColumns =
    density ===
      'large'
      ? {
          xs:
            'minmax(0,1fr)',
        }
      : density ===
          'small'
        ? {
            xs:
              '1fr',
            sm:
              'repeat(2,minmax(0,1fr))',
            lg:
              'repeat(3,minmax(0,1fr))',
            xl:
              'repeat(4,minmax(0,1fr))',
          }
        : {
            xs:
              '1fr',
            md:
              'repeat(2,minmax(0,1fr))',
            xl:
              'repeat(3,minmax(0,1fr))',
          }

  function clearSavedViewSelection() {
    setActiveSavedViewId(
      null,
    )
  }

  function changeViewMode(
    value:
      FrameworkLibraryViewMode,
  ) {
    setPresentation(
      current => ({
        ...current,
        viewMode:
          value,
      }),
    )

    clearSavedViewSelection()
  }

  function changeDensity(
    value:
      FrameworkLibraryCardDensity,
  ) {
    setPresentation(
      current => ({
        ...current,
        density:
          value,
      }),
    )

    clearSavedViewSelection()
  }

  function toggleColumn(
    columnId:
      FrameworkLibraryColumnId,
  ) {
    setPresentation(
      current => {
        const selected =
          current.visibleColumns
            .includes(
              columnId,
            )

        if (
          selected &&
          current.visibleColumns
            .length ===
            1
        ) {
          return current
        }

        return {
          ...current,
          visibleColumns:
            selected
              ? current
                  .visibleColumns
                  .filter(
                    value =>
                      value !==
                      columnId,
                  )
              : [
                  ...current.visibleColumns,
                  columnId,
                ],
        }
      },
    )

    clearSavedViewSelection()
  }

  function resetColumns() {
    setPresentation(
      current => ({
        ...current,
        visibleColumns: [
          ...defaultFrameworkLibraryColumnIds,
        ],
      }),
    )

    clearSavedViewSelection()
  }

  function applySavedView(
    view:
      FrameworkLibrarySavedView,
  ) {
    setLifecycle(
      view.lifecycle,
    )

    setSource(
      view.source,
    )

    setSort(
      view.sort,
    )

    setPresentation({
      viewMode:
        view.viewMode,

      density:
        view.density,

      visibleColumns: [
        ...view.visibleColumns,
      ],
    })

    setActiveSavedViewId(
      view.id,
    )

    setSavedViewAnchor(
      null,
    )
  }

  function openSavedViews(
    event:
      MouseEvent<HTMLElement>,
  ) {
    setSavedViewAnchor(
      event.currentTarget,
    )
  }

  function openColumns(
    event:
      MouseEvent<HTMLElement>,
  ) {
    setColumnsAnchor(
      event.currentTarget,
    )
  }

  function shows(
    column:
      FrameworkLibraryColumnId,
  ) {
    return visibleColumns.includes(
      column,
    )
  }

  return (
    <Stack
      spacing={2}
      data-testid="framework-library-landing"
    >
      <Paper
        variant="outlined"
        data-testid="framework-library-toolbar"
        sx={{
          p:
            1.5,
        }}
      >
        <Stack
          direction={{
            xs:
              'column',
            lg:
              'row',
          }}
          spacing={1}
          useFlexGap
          sx={{
            alignItems: {
              lg:
                'center',
            },
            flexWrap:
              'wrap',
          }}
        >
          <TextField
            size="small"
            label="Search Frameworks"
            value={search}
            onChange={
              event => {
                onSearchChange(
                  event.target.value,
                )

                clearSavedViewSelection()
              }
            }
            data-testid="framework-library-search"
            sx={{
              minWidth:
                260,
              flex:
                1,
            }}
            slotProps={{
              input: {
                startAdornment: (
                  <InputAdornment position="start">
                    <SearchRoundedIcon fontSize="small" />
                  </InputAdornment>
                ),
              },
            }}
          />

          <TextField
            select
            size="small"
            label="Lifecycle"
            value={lifecycle}
            onChange={
              event => {
                setLifecycle(
                  event.target.value as
                    FrameworkLibraryLifecycleFilter,
                )

                clearSavedViewSelection()
              }
            }
            sx={{
              minWidth:
                135,
            }}
          >
            <MenuItem value="active">
              Active
            </MenuItem>

            <MenuItem value="archived">
              Archived
            </MenuItem>

            <MenuItem value="all">
              All
            </MenuItem>
          </TextField>

          <TextField
            select
            size="small"
            label="Source"
            value={source}
            onChange={
              event => {
                setSource(
                  event.target.value as
                    FrameworkLibrarySourceFilter,
                )

                clearSavedViewSelection()
              }
            }
            sx={{
              minWidth:
                190,
            }}
          >
            <MenuItem value="all">
              All sources
            </MenuItem>

            <MenuItem value="managed">
              Arty-managed
            </MenuItem>

            <MenuItem value="organization">
              Organization / Provider
            </MenuItem>
          </TextField>

          <TextField
            select
            size="small"
            label="Sort"
            value={sort}
            onChange={
              event => {
                setSort(
                  event.target.value as
                    FrameworkLibrarySort,
                )

                clearSavedViewSelection()
              }
            }
            sx={{
              minWidth:
                165,
            }}
          >
            <MenuItem value="name-asc">
              Name A-Z
            </MenuItem>

            <MenuItem value="name-desc">
              Name Z-A
            </MenuItem>

            <MenuItem value="updated-desc">
              Updated newest
            </MenuItem>

            <MenuItem value="updated-asc">
              Updated oldest
            </MenuItem>
          </TextField>

          <Button
            variant="outlined"
            startIcon={
              <BookmarkBorderRoundedIcon />
            }
            onClick={
              openSavedViews
            }
            data-testid="framework-library-saved-views"
            aria-haspopup="menu"
            aria-expanded={
              savedViewAnchor
                ? 'true'
                : undefined
            }
          >
            Saved Views
          </Button>

          <Menu
            anchorEl={
              savedViewAnchor
            }
            open={
              Boolean(
                savedViewAnchor,
              )
            }
            onClose={() =>
              setSavedViewAnchor(
                null,
              )
            }
            slotProps={{
              paper: {
                sx: {
                  minWidth:
                    240,
                },
              },
            }}
          >
            {frameworkLibrarySavedViews.map(
              view => (
                <MenuItem
                  key={view.id}
                  selected={
                    activeSavedViewId ===
                    view.id
                  }
                  onClick={() =>
                    applySavedView(
                      view,
                    )
                  }
                >
                  <ListItemIcon>
                    {activeSavedViewId ===
                    view.id ? (
                      <CheckRoundedIcon fontSize="small" />
                    ) : (
                      <Box
                        sx={{
                          width:
                            20,
                        }}
                      />
                    )}
                  </ListItemIcon>

                  <ListItemText
                    primary={
                      view.name
                    }
                  />
                </MenuItem>
              ),
            )}
          </Menu>

          <Button
            variant="outlined"
            startIcon={
              <ViewColumnRoundedIcon />
            }
            onClick={
              openColumns
            }
            data-testid="framework-library-columns"
            aria-haspopup="menu"
            aria-expanded={
              columnsAnchor
                ? 'true'
                : undefined
            }
          >
            Columns
          </Button>

          <Menu
            anchorEl={
              columnsAnchor
            }
            open={
              Boolean(
                columnsAnchor,
              )
            }
            onClose={() =>
              setColumnsAnchor(
                null,
              )
            }
            slotProps={{
              paper: {
                sx: {
                  minWidth:
                    220,
                },
              },
            }}
          >
            {frameworkLibraryColumns.map(
              column => {
                const selected =
                  shows(
                    column.id,
                  )

                return (
                  <MenuItem
                    key={
                      column.id
                    }
                    onClick={() =>
                      toggleColumn(
                        column.id,
                      )
                    }
                    disabled={
                      selected &&
                      visibleColumns.length ===
                        1
                    }
                  >
                    <ListItemIcon>
                      <Checkbox
                        size="small"
                        checked={
                          selected
                        }
                        disableRipple
                      />
                    </ListItemIcon>

                    <ListItemText
                      primary={
                        column.label
                      }
                    />
                  </MenuItem>
                )
              },
            )}

            <Divider />

            <MenuItem
              onClick={() => {
                resetColumns()

                setColumnsAnchor(
                  null,
                )
              }}
            >
              Reset columns
            </MenuItem>
          </Menu>

          <ToggleButtonGroup
            exclusive
            size="small"
            value={viewMode}
            onChange={(
              _,
              value:
                FrameworkLibraryViewMode |
                null,
            ) => {
              if (value) {
                changeViewMode(
                  value,
                )
              }
            }}
            aria-label="Framework Library view"
          >
            <ToggleButton
              value="table"
              aria-label="Table view"
            >
              <ViewListRoundedIcon
                fontSize="small"
                sx={{
                  mr:
                    0.5,
                }}
              />
              Table
            </ToggleButton>

            <ToggleButton
              value="card"
              aria-label="Card view"
            >
              <ViewModuleRoundedIcon
                fontSize="small"
                sx={{
                  mr:
                    0.5,
                }}
              />
              Cards
            </ToggleButton>
          </ToggleButtonGroup>

          {viewMode ===
            'card' && (
            <ToggleButtonGroup
              exclusive
              size="small"
              value={density}
              onChange={(
                _,
                value:
                  FrameworkLibraryCardDensity |
                  null,
              ) => {
                if (value) {
                  changeDensity(
                    value,
                  )
                }
              }}
              aria-label="Framework card size"
            >
              <ToggleButton value="small">
                Small
              </ToggleButton>

              <ToggleButton value="medium">
                Medium
              </ToggleButton>

              <ToggleButton value="large">
                Large
              </ToggleButton>
            </ToggleButtonGroup>
          )}

          {canManage && (
            <Button
              variant="outlined"
              startIcon={
                <UploadFileRoundedIcon />
              }
              onClick={
                onImport
              }
              data-testid="import-framework-action"
              sx={{
                whiteSpace:
                  'nowrap',
              }}
            >
              Import Framework
            </Button>
          )}
        </Stack>
      </Paper>

      <Stack
        direction="row"
        spacing={1}
        useFlexGap
        sx={{
          alignItems:
            'center',
          flexWrap:
            'wrap',
        }}
      >
        <Typography
          variant="body2"
          color="text.secondary"
        >
          {filteredItems.length}
          {' '}
          of
          {' '}
          {items.length}
          {' '}
          Frameworks
        </Typography>

        <Chip
          size="small"
          variant="outlined"
          label={
            `${items.filter(
              item =>
                !item.isArchived,
            ).length} active`
          }
        />

        <Chip
          size="small"
          variant="outlined"
          label={
            `${items.filter(
              item =>
                item.isArchived,
            ).length} archived`
          }
        />

        {activeSavedViewId && (
          <Chip
            size="small"
            variant="outlined"
            label={
              frameworkLibrarySavedViews
                .find(
                  view =>
                    view.id ===
                    activeSavedViewId,
                )
                ?.name ??
              'Saved View'
            }
          />
        )}
      </Stack>

      {filteredItems.length ===
        0 ? (
        <Paper
          variant="outlined"
          sx={{
            p:
              5,
            textAlign:
              'center',
          }}
        >
          <AccountTreeRoundedIcon
            color="action"
            sx={{
              fontSize:
                48,
              mb:
                1,
            }}
          />

          <Typography variant="h6">
            No Frameworks match this view
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
            sx={{
              mt:
                0.5,
            }}
          >
            Adjust the search, source, lifecycle, sort, or saved-view controls.
          </Typography>
        </Paper>
      ) : viewMode ===
          'table' ? (
        <TableContainer
          component={Paper}
          variant="outlined"
          data-testid="framework-library-table"
        >
          <Table size="small">
            <TableHead>
              <TableRow>
                {shows(
                  'framework',
                ) && (
                  <TableCell>
                    Framework
                  </TableCell>
                )}

                {shows(
                  'code',
                ) && (
                  <TableCell>
                    Code
                  </TableCell>
                )}

                {shows(
                  'source',
                ) && (
                  <TableCell>
                    Source
                  </TableCell>
                )}

                {shows(
                  'lifecycle',
                ) && (
                  <TableCell>
                    Lifecycle
                  </TableCell>
                )}

                {shows(
                  'updated',
                ) && (
                  <TableCell>
                    Updated
                  </TableCell>
                )}
              </TableRow>
            </TableHead>

            <TableBody>
              {filteredItems.map(
                item => (
                  <TableRow
                    key={item.id}
                    hover
                    tabIndex={0}
                    role="button"
                    onClick={() =>
                      onOpen(
                        item.id,
                      )
                    }
                    onKeyDown={
                      event => {
                        if (
                          event.key ===
                            'Enter' ||
                          event.key ===
                            ' '
                        ) {
                          event.preventDefault()

                          onOpen(
                            item.id,
                          )
                        }
                      }
                    }
                    sx={{
                      cursor:
                        'pointer',
                    }}
                  >
                    {shows(
                      'framework',
                    ) && (
                      <TableCell>
                        <Typography
                          variant="body2"
                          sx={{
                            fontWeight:
                              750,
                          }}
                        >
                          {item.name}
                        </Typography>
                      </TableCell>
                    )}

                    {shows(
                      'code',
                    ) && (
                      <TableCell>
                        {item.code}
                      </TableCell>
                    )}

                    {shows(
                      'source',
                    ) && (
                      <TableCell>
                        <Chip
                          size="small"
                          variant="outlined"
                          label={
                            sourceLabel(
                              item,
                            )
                          }
                        />
                      </TableCell>
                    )}

                    {shows(
                      'lifecycle',
                    ) && (
                      <TableCell>
                        <Chip
                          size="small"
                          color={
                            item.isArchived
                              ? 'default'
                              : 'success'
                          }
                          label={
                            lifecycleLabel(
                              item,
                            )
                          }
                        />
                      </TableCell>
                    )}

                    {shows(
                      'updated',
                    ) && (
                      <TableCell>
                        {new Date(
                          item.updatedAtUtc ??
                          item.createdAtUtc,
                        ).toLocaleString()}
                      </TableCell>
                    )}
                  </TableRow>
                ),
              )}
            </TableBody>
          </Table>
        </TableContainer>
      ) : (
        <Box
          data-testid="framework-library-card-grid"
          sx={{
            display:
              'grid',
            gridTemplateColumns:
              cardColumns,
            gap:
              density ===
                'small'
                ? 1.5
                : 2.5,
          }}
        >
          {filteredItems.map(
            item => (
              <Card
                key={item.id}
                variant="outlined"
                sx={{
                  height:
                    '100%',
                }}
              >
                <CardActionArea
                  onClick={() =>
                    onOpen(
                      item.id,
                    )
                  }
                  sx={{
                    height:
                      '100%',
                    alignItems:
                      'stretch',
                  }}
                >
                  <CardContent
                    sx={{
                      p:
                        density ===
                          'small'
                          ? 1.5
                          : density ===
                              'large'
                            ? 3
                            : 2,
                    }}
                  >
                    <Stack spacing={1}>
                      <Stack
                        direction="row"
                        spacing={1}
                        sx={{
                          alignItems:
                            'flex-start',
                        }}
                      >
                        <AccountTreeRoundedIcon color="primary" />

                        <Box
                          sx={{
                            minWidth:
                              0,
                          }}
                        >
                          <Typography
                            variant={
                              density ===
                                'large'
                                ? 'h6'
                                : 'subtitle1'
                            }
                            sx={{
                              fontWeight:
                                800,
                            }}
                          >
                            {item.name}
                          </Typography>

                          <Typography
                            variant="body2"
                            color="text.secondary"
                          >
                            {item.code}
                          </Typography>
                        </Box>
                      </Stack>

                      <Stack
                        direction="row"
                        spacing={0.75}
                        useFlexGap
                        sx={{
                          flexWrap:
                            'wrap',
                        }}
                      >
                        <Chip
                          size="small"
                          variant="outlined"
                          label={
                            sourceLabel(
                              item,
                            )
                          }
                        />

                        <Chip
                          size="small"
                          color={
                            item.isArchived
                              ? 'default'
                              : 'success'
                          }
                          label={
                            lifecycleLabel(
                              item,
                            )
                          }
                        />
                      </Stack>

                      {density !==
                        'small' && (
                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          Updated
                          {' '}
                          {new Date(
                            item.updatedAtUtc ??
                            item.createdAtUtc,
                          ).toLocaleString()}
                        </Typography>
                      )}
                    </Stack>
                  </CardContent>
                </CardActionArea>
              </Card>
            ),
          )}
        </Box>
      )}
    </Stack>
  )
}