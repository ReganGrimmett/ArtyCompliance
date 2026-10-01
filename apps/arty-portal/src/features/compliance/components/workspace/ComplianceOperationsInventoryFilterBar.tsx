import AddRoundedIcon
  from '@mui/icons-material/AddRounded'
import ExpandMoreRoundedIcon
  from '@mui/icons-material/ExpandMoreRounded'
import FilterAltRoundedIcon
  from '@mui/icons-material/FilterAltRounded'
import SearchRoundedIcon
  from '@mui/icons-material/SearchRounded'

import {
  Box,
  Button,
  Checkbox,
  Divider,
  FormControlLabel,
  FormGroup,
  InputAdornment,
  Paper,
  Popover,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import {
  useMemo,
  useState,
  type FormEvent,
} from 'react'

import type {
  ComplianceOperationsInventoryListResponse,
} from '../../../../services/api/complianceOperationsInventory'

import {
  complianceInventoryAreaDefinition,
  type ComplianceInventoryArea,
  type ComplianceInventoryQueryState,
} from '../../models/complianceOperationsInventoryWorkspaceModel'

type ListArea =
  Exclude<
    ComplianceInventoryArea,
    'overview'
  >

type Row =
  ComplianceOperationsInventoryListResponse[
    'items'
  ][number]

type MultiBlueprint = Readonly<{
  kind:
    'multi'
  label:
    string
  queryKey:
    string
  fields:
    readonly string[]
  defaults?:
    readonly string[]
  allowExact?:
    boolean
}>

type BooleanBlueprint = Readonly<{
  kind:
    'boolean'
  label:
    string
  queryKey:
    string
}>

type FilterBlueprint =
  | MultiBlueprint
  | BooleanBlueprint

type Option = Readonly<{
  value:
    string
  label:
    string
  count:
    number
}>

type Props = {
  areaKey:
    ListArea
  items:
    readonly Row[]
  state:
    ComplianceInventoryQueryState
  placeholder:
    string
  onPatch:
    (
      patch:
        Partial<
          ComplianceInventoryQueryState
        >,
    ) => void
}

const userClassifications = [
  'CUI',
  'SPA',
  'CRMA',
  'OOS',
  'Unclassified',
] as const

const deviceClassifications = [
  'CUI',
  'SPA',
  'CRMA',
  'SA',
  'OT',
  'GFE',
  'OOS',
  'Unclassified',
] as const

const blueprints:
  Readonly<
    Record<
      ListArea,
      readonly FilterBlueprint[]
    >
  > = {
    users: [
      {
        kind:
          'multi',
        label:
          'Status',
        queryKey:
          'statuses',
        fields: [
          'status',
        ],
        defaults: [
          'enabled',
          'disabled',
        ],
        allowExact:
          true,
      },
      {
        kind:
          'multi',
        label:
          'User type',
        queryKey:
          'userTypes',
        fields: [
          'userType',
        ],
        defaults: [
          'Member',
          'Guest',
        ],
        allowExact:
          true,
      },
      {
        kind:
          'multi',
        label:
          'Classification',
        queryKey:
          'classificationKeys',
        fields: [
          'classificationKey',
        ],
        defaults:
          userClassifications,
      },
      {
        kind:
          'multi',
        label:
          'Department',
        queryKey:
          'departments',
        fields: [
          'department',
        ],
        allowExact:
          true,
      },
      {
        kind:
          'boolean',
        label:
          'Privileged only',
        queryKey:
          'privilegedOnly',
      },
    ],

    devices: [
      {
        kind:
          'multi',
        label:
          'Classification',
        queryKey:
          'classificationKeys',
        fields: [
          'classificationKey',
        ],
        defaults:
          deviceClassifications,
      },
      {
        kind:
          'multi',
        label:
          'Operating system',
        queryKey:
          'operatingSystems',
        fields: [
          'operatingSystem',
        ],
        allowExact:
          true,
      },
      {
        kind:
          'multi',
        label:
          'Missing source coverage',
        queryKey:
          'missingSourceKeys',
        fields: [
          'missingSourceKeys',
          'missingRequiredSourceKeys',
        ],
        defaults: [
          'Intune',
          'Defender',
        ],
      },
      {
        kind:
          'boolean',
        label:
          'Managed only',
        queryKey:
          'managedOnly',
      },
    ],

    groups: [
      {
        kind:
          'multi',
        label:
          'Group type',
        queryKey:
          'groupTypes',
        fields: [
          'groupType',
        ],
        allowExact:
          true,
      },
      {
        kind:
          'multi',
        label:
          'Membership',
        queryKey:
          'membershipTypes',
        fields: [
          'membershipType',
        ],
        defaults: [
          'Assigned',
          'Dynamic',
        ],
      },
      {
        kind:
          'boolean',
        label:
          'Role assignable only',
        queryKey:
          'roleAssignableOnly',
      },
      {
        kind:
          'boolean',
        label:
          'Security enabled only',
        queryKey:
          'securityEnabledOnly',
      },
    ],

    'privileged-access': [
      {
        kind:
          'multi',
        label:
          'Assignment state',
        queryKey:
          'assignmentStates',
        fields: [
          'assignmentState',
        ],
        defaults: [
          'Active',
          'Eligible',
        ],
      },
      {
        kind:
          'multi',
        label:
          'Assignment path',
        queryKey:
          'assignmentPaths',
        fields: [
          'assignmentPath',
        ],
        defaults: [
          'Direct',
          'GroupBased',
        ],
      },
    ],

    'service-accounts': [
      {
        kind:
          'multi',
        label:
          'Detection',
        queryKey:
          'detectionStatuses',
        fields: [
          'detectionStatus',
        ],
        defaults: [
          'Possible',
          'Likely',
          'Confirmed',
          'NotServiceAccount',
        ],
      },
      {
        kind:
          'multi',
        label:
          'Subtype',
        queryKey:
          'subtypes',
        fields: [
          'subtype',
        ],
        defaults: [
          'BreakGlass',
          'Automation',
          'Application',
          'Integration',
          'SharedTechnical',
          'Other',
        ],
      },
      {
        kind:
          'boolean',
        label:
          'Privileged only',
        queryKey:
          'privilegedOnly',
      },
      {
        kind:
          'boolean',
        label:
          'Inactive only',
        queryKey:
          'inactiveOnly',
      },
    ],

    software: [
      {
        kind:
          'multi',
        label:
          'Governance',
        queryKey:
          'governanceStatuses',
        fields: [
          'governanceStatus',
        ],
        defaults: [
          'ReviewRequired',
          'Authorized',
          'Unauthorized',
          'Exception',
        ],
      },
      {
        kind:
          'multi',
        label:
          'Publisher',
        queryKey:
          'publishers',
        fields: [
          'publisher',
        ],
        allowExact:
          true,
      },
    ],
  }

function displayValue(
  value:
    string,
) {
  return value
    .replace(
      /([a-z0-9])([A-Z])/g,
      '$1 $2',
    )
    .replace(
      /[-_]+/g,
      ' ',
    )
}

function selectedValues(
  value:
    string |
    undefined,
) {
  return new Set(
    (
      value ??
      ''
    )
      .split(
        ',',
      )
      .map(
        item =>
          item.trim(),
      )
      .filter(
        Boolean,
      ),
  )
}

function rowValues(
  row:
    Row,
  fields:
    readonly string[],
) {
  const values:
    string[] = []

  for (
    const field
    of fields
  ) {
    const candidate =
      row[
        field
      ]

    if (
      typeof candidate ===
        'string' &&
      candidate.trim()
    ) {
      values.push(
        candidate.trim(),
      )

      continue
    }

    if (
      Array.isArray(
        candidate,
      )
    ) {
      for (
        const item
        of candidate
      ) {
        if (
          typeof item ===
            'string' &&
          item.trim()
        ) {
          values.push(
            item.trim(),
          )
        }
      }
    }
  }

  return values
}

function optionsFor(
  blueprint:
    MultiBlueprint,
  items:
    readonly Row[],
  selected:
    ReadonlySet<string>,
) {
  const counts =
    new Map<
      string,
      number
    >()

  for (
    const row
    of items
  ) {
    for (
      const value
      of rowValues(
        row,
        blueprint.fields,
      )
    ) {
      counts.set(
        value,
        (
          counts.get(
            value,
          ) ??
          0
        ) +
        1,
      )
    }
  }

  const values =
    new Set<string>(
      blueprint.defaults ??
      [],
    )

  for (
    const value
    of counts.keys()
  ) {
    values.add(
      value,
    )
  }

  for (
    const value
    of selected
  ) {
    values.add(
      value,
    )
  }

  return [
    ...values,
  ]
    .sort(
      (
        left,
        right,
      ) =>
        displayValue(
          left,
        ).localeCompare(
          displayValue(
            right,
          ),
        ),
    )
    .map(
      (
        value,
      ): Option => ({
        value,
        label:
          displayValue(
            value,
          ),
        count:
          counts.get(
            value,
          ) ??
          0,
      }),
    )
}

function activeFilterCount(
  state:
    ComplianceInventoryQueryState,
) {
  let count =
    0

  for (
    const value
    of Object.values(
      state.filters,
    )
  ) {
    const normalized =
      value.trim()

    if (
      !normalized
    ) {
      continue
    }

    if (
      normalized ===
      'true'
    ) {
      count +=
        1

      continue
    }

    count +=
      normalized
        .split(
          ',',
        )
        .map(
          item =>
            item.trim(),
        )
        .filter(
          Boolean,
        )
        .length
  }

  if (
    state.pendingReviewOnly
  ) {
    count +=
      1
  }

  if (
    state.focusOnly
  ) {
    count +=
      1
  }

  if (
    state.groupBy
  ) {
    count +=
      1
  }

  return count
}

export default function
  ComplianceOperationsInventoryFilterBar(
    props:
      Props,
  ) {
  // STEP240R9A_ASSET_INVENTORY_FILTER_BAR

  const [
    anchorEl,
    setAnchorEl,
  ] =
    useState<
      HTMLElement |
      null
    >(
      null,
    )

  const [
    searchDraft,
    setSearchDraft,
  ] =
    useState(
      props.state.search,
    )

  const [
    exactValues,
    setExactValues,
  ] =
    useState<
      Record<
        string,
        string
      >
    >(
      {},
    )


  const definition =
    complianceInventoryAreaDefinition(
      props.areaKey,
    )

  const sections =
    useMemo(
      () =>
        blueprints[
          props.areaKey
        ],
      [
        props.areaKey,
      ],
    )

  const filterCount =
    activeFilterCount(
      props.state,
    )

  function setFilter(
    queryKey:
      string,
    value:
      string,
  ) {
    const next = {
      ...props
        .state
        .filters,
    }

    if (
      value
    ) {
      next[
        queryKey
      ] =
        value
    }
    else {
      delete next[
        queryKey
      ]
    }

    props.onPatch({
      filters:
        next,
    })
  }

  function toggleBooleanFilter(
    queryKey:
      string,
    checked:
      boolean,
  ) {
    setFilter(
      queryKey,
      checked
        ? 'true'
        : '',
    )
  }

  function toggleMultiValue(
    queryKey:
      string,
    value:
      string,
    checked:
      boolean,
  ) {
    const selected =
      selectedValues(
        props
          .state
          .filters[
            queryKey
          ],
      )

    if (
      checked
    ) {
      selected.add(
        value,
      )
    }
    else {
      selected.delete(
        value,
      )
    }

    setFilter(
      queryKey,
      [
        ...selected,
      ].join(
        ',',
      ),
    )
  }

  function addExactValue(
    queryKey:
      string,
  ) {
    const value =
      (
        exactValues[
          queryKey
        ] ??
        ''
      ).trim()

    if (
      !value
    ) {
      return
    }

    const selected =
      selectedValues(
        props
          .state
          .filters[
            queryKey
          ],
      )

    selected.add(
      value,
    )

    setFilter(
      queryKey,
      [
        ...selected,
      ].join(
        ',',
      ),
    )

    setExactValues(
      current => ({
        ...current,
        [queryKey]:
          '',
      }),
    )
  }

  function submitSearch(
    event:
      FormEvent<HTMLFormElement>,
  ) {
    event.preventDefault()

    const normalized =
      searchDraft.trim()

    if (
      normalized ===
      props.state.search
    ) {
      return
    }

    props.onPatch({
      search:
        normalized,
    })
  }

  function commitSearchOnBlur() {
    const normalized =
      searchDraft.trim()

    if (
      normalized !==
      props.state.search
    ) {
      props.onPatch({
        search:
          normalized,
      })
    }
  }

  function clearFilters() {
    props.onPatch({
      pendingReviewOnly:
        false,
      focusOnly:
        false,
      filters:
        {},
      groupBy:
        '',
    })
  }

  return (
    <Paper
      variant="outlined"
      sx={{
        p:
          1.5,
        borderRadius:
          2.5,
        bgcolor:
          'background.paper',
      }}
    >
      <Stack
        direction={{
          xs:
            'column',
          md:
            'row',
        }}
        spacing={1.25}
        sx={{
          alignItems: {
            xs:
              'stretch',
            md:
              'center',
          },
        }}
      >
        <Box
          component="form"
          onSubmit={
            submitSearch
          }
          sx={{
            minWidth:
              0,
            flex:
              1,
          }}
        >
          <TextField
            fullWidth
            value={
              searchDraft
            }
            onChange={
              event =>
                setSearchDraft(
                  event
                    .target
                    .value,
                )
            }
            onBlur={
              commitSearchOnBlur
            }
            placeholder={
              props.placeholder
            }
            size="small"
            slotProps={{
              input: {
                startAdornment: (
                  <InputAdornment
                    position="start"
                  >
                    <SearchRoundedIcon
                      color="action"
                    />
                  </InputAdornment>
                ),
              },
              htmlInput: {
                maxLength:
                  200,
                'aria-label':
                  props.placeholder,
              },
            }}
            sx={{
              '& .MuiOutlinedInput-root': {
                minHeight:
                  52,
                borderRadius:
                  2.25,
              },
            }}
          />
        </Box>

        <Button
          type="button"
          variant="outlined"
          startIcon={
            <FilterAltRoundedIcon />
          }
          endIcon={
            <ExpandMoreRoundedIcon />
          }
          aria-haspopup="true"
          aria-expanded={
            Boolean(
              anchorEl,
            )
          }
          onClick={
            event =>
              setAnchorEl(
                event.currentTarget,
              )
          }
          sx={{
            minHeight:
              52,
            minWidth:
              176,
            borderRadius:
              2.25,
            px:
              2,
            justifyContent:
              'space-between',
            flex:
              '0 0 auto',
          }}
        >
          Filters ({
            filterCount
          })
        </Button>
      </Stack>

      <Popover
        open={
          Boolean(
            anchorEl,
          )
        }
        anchorEl={
          anchorEl
        }
        onClose={() =>
          setAnchorEl(
            null,
          )
        }
        anchorOrigin={{
          vertical:
            'bottom',
          horizontal:
            'right',
        }}
        transformOrigin={{
          vertical:
            'top',
          horizontal:
            'right',
        }}
        slotProps={{
          paper: {
            sx: {
              width:
                400,
              maxWidth:
                'calc(100vw - 24px)',
              maxHeight:
                'min(720px, 78vh)',
              overflow:
                'auto',
              mt:
                1,
              borderRadius:
                2.5,
            },
          },
        }}
      >
        <Stack
          divider={
            <Divider />
          }
        >
          <Stack
            direction="row"
            spacing={1}
            sx={{
              px:
                2,
              py:
                1.5,
              alignItems:
                'center',
              justifyContent:
                'space-between',
            }}
          >
            <Box>
              <Typography
                variant="subtitle1"
                sx={{
                  fontWeight:
                    800,
                }}
              >
                Filter inventory
              </Typography>

              <Typography
                variant="caption"
                color="text.secondary"
              >
                Filters are applied to the canonical server-backed inventory query.
              </Typography>
            </Box>

            <Button
              size="small"
              onClick={
                clearFilters
              }
            >
              Clear all
            </Button>
          </Stack>

          <Box
            sx={{
              px:
                2,
              py:
                1.25,
            }}
          >
            <Typography
              variant="overline"
              color="text.secondary"
              sx={{
                fontWeight:
                  800,
              }}
            >
              Review
            </Typography>

            <FormGroup>
              <FormControlLabel
                control={
                  <Checkbox
                    checked={
                      props
                        .state
                        .pendingReviewOnly
                    }
                    onChange={
                      event =>
                        props.onPatch({
                          pendingReviewOnly:
                            event
                              .target
                              .checked,
                        })
                    }
                    slotProps={{
                      input: {
                        'aria-label':
                          'Pending review only',
                      },
                    }}
                  />
                }
                label="Pending review only"
              />

              {
                definition
                  .focusFilter && (
                  <FormControlLabel
                    control={
                      <Checkbox
                        checked={
                          props
                            .state
                            .focusOnly
                        }
                        onChange={
                          event =>
                            props.onPatch({
                              focusOnly:
                                event
                                  .target
                                  .checked,
                            })
                        }
                        slotProps={{
                          input: {
                            'aria-label':
                              definition
                                .focusFilter
                                .label,
                          },
                        }}
                      />
                    }
                    label={
                      definition
                        .focusFilter
                        .label
                    }
                  />
                )
              }
            </FormGroup>
          </Box>

          {
            sections.map(
              section => {
                if (
                  section.kind ===
                  'boolean'
                ) {
                  return (
                    <Box
                      key={
                        section.queryKey
                      }
                      sx={{
                        px:
                          2,
                        py:
                          1.25,
                      }}
                    >
                      <Typography
                        variant="overline"
                        color="text.secondary"
                        sx={{
                          fontWeight:
                            800,
                        }}
                      >
                        {
                          section.label
                        }
                      </Typography>

                      <FormControlLabel
                        control={
                          <Checkbox
                            checked={
                              props
                                .state
                                .filters[
                                  section
                                    .queryKey
                                ] ===
                              'true'
                            }
                            onChange={
                              event =>
                                toggleBooleanFilter(
                                  section
                                    .queryKey,
                                  event
                                    .target
                                    .checked,
                                )
                            }
                            slotProps={{
                              input: {
                                'aria-label':
                                  section.label,
                              },
                            }}
                          />
                        }
                        label={
                          section.label
                        }
                      />
                    </Box>
                  )
                }

                const selected =
                  selectedValues(
                    props
                      .state
                      .filters[
                        section
                          .queryKey
                      ],
                  )

                const options =
                  optionsFor(
                    section,
                    props.items,
                    selected,
                  )

                return (
                  <Box
                    key={
                      section.queryKey
                    }
                    sx={{
                      px:
                        2,
                      py:
                        1.25,
                    }}
                  >
                    <Typography
                      variant="overline"
                      color="text.secondary"
                      sx={{
                        display:
                          'block',
                        mb:
                          0.5,
                        fontWeight:
                          800,
                      }}
                    >
                      {
                        section.label
                      }
                    </Typography>

                    <FormGroup>
                      {
                        options.map(
                          option => (
                            <FormControlLabel
                              key={
                                option.value
                              }
                              control={
                                <Checkbox
                                  checked={
                                    selected.has(
                                      option.value,
                                    )
                                  }
                                  onChange={
                                    event =>
                                      toggleMultiValue(
                                        section
                                          .queryKey,
                                        option
                                          .value,
                                        event
                                          .target
                                          .checked,
                                      )
                                  }
                                  slotProps={{
                                    input: {
                                      'aria-label':
                                        `${section.label}: ${option.label}`,
                                    },
                                  }}
                                />
                              }
                              label={
                                <Stack
                                  direction="row"
                                  spacing={1}
                                  sx={{
                                    width:
                                      '100%',
                                    minWidth:
                                      250,
                                    justifyContent:
                                      'space-between',
                                  }}
                                >
                                  <Typography
                                    variant="body2"
                                  >
                                    {
                                      option.label
                                    }
                                  </Typography>

                                  {
                                    option.count >
                                      0 && (
                                      <Typography
                                        variant="caption"
                                        color="text.secondary"
                                      >
                                        {
                                          option.count
                                        }
                                      </Typography>
                                    )
                                  }
                                </Stack>
                              }
                              sx={{
                                mr:
                                  0,
                              }}
                            />
                          ),
                        )
                      }
                    </FormGroup>

                    {
                      section
                        .allowExact && (
                        <Stack
                          direction="row"
                          spacing={0.75}
                          sx={{
                            mt:
                              1,
                          }}
                        >
                          <TextField
                            size="small"
                            value={
                              exactValues[
                                section
                                  .queryKey
                              ] ??
                              ''
                            }
                            onChange={
                              event =>
                                setExactValues(
                                  current => ({
                                    ...current,
                                    [
                                      section
                                        .queryKey
                                    ]:
                                      event
                                        .target
                                        .value,
                                  }),
                                )
                            }
                            placeholder="Add exact value"
                            slotProps={{
                              htmlInput: {
                                maxLength:
                                  200,
                                'aria-label':
                                  `Add exact ${section.label} value`,
                              },
                            }}
                            onKeyDown={
                              event => {
                                if (
                                  event.key ===
                                  'Enter'
                                ) {
                                  event.preventDefault()

                                  addExactValue(
                                    section
                                      .queryKey,
                                  )
                                }
                              }
                            }
                            sx={{
                              flex:
                                1,
                            }}
                          />

                          <Button
                            size="small"
                            variant="outlined"
                            startIcon={
                              <AddRoundedIcon />
                            }
                            onClick={() =>
                              addExactValue(
                                section
                                  .queryKey,
                              )
                            }
                          >
                            Add
                          </Button>
                        </Stack>
                      )
                    }
                  </Box>
                )
              },
            )
          }

          {
            definition
              .groupFields
              .length >
              0 && (
              <Box
                sx={{
                  px:
                    2,
                  py:
                    1.25,
                }}
              >
                <Typography
                  variant="overline"
                  color="text.secondary"
                  sx={{
                    display:
                      'block',
                    mb:
                      0.75,
                    fontWeight:
                      800,
                  }}
                >
                  Group by
                </Typography>

                <Stack
                  spacing={0.5}
                >
                  <Button
                    size="small"
                    variant={
                      props
                        .state
                        .groupBy
                        ? 'text'
                        : 'contained'
                    }
                    onClick={() =>
                      props.onPatch({
                        groupBy:
                          '',
                      })
                    }
                    sx={{
                      justifyContent:
                        'flex-start',
                    }}
                  >
                    No grouping
                  </Button>

                  {
                    definition
                      .groupFields
                      .map(
                        group => (
                          <Button
                            key={
                              group.key
                            }
                            size="small"
                            variant={
                              props
                                .state
                                .groupBy ===
                              group.key
                                ? 'contained'
                                : 'text'
                            }
                            onClick={() =>
                              props.onPatch({
                                groupBy:
                                  group.key,
                                sort:
                                  group.sort,
                                direction:
                                  'asc',
                              })
                            }
                            sx={{
                              justifyContent:
                                'flex-start',
                            }}
                          >
                            {
                              group.label
                            }
                          </Button>
                        ),
                      )
                  }
                </Stack>
              </Box>
            )
          }
        </Stack>
      </Popover>
    </Paper>
  )
}