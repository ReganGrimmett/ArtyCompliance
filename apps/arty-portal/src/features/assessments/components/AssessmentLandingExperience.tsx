import {
  useEffect,
  useMemo,
  useState,
} from 'react'

import {
  useNavigate,
} from 'react-router-dom'

import {
  Alert,
  Box,
  Button,
  Card,
  CardActionArea,
  CardContent,
  Checkbox,
  Chip,
  Collapse,
  CircularProgress,
  FormControl,
  InputLabel,
  InputAdornment,
  LinearProgress,
  MenuItem,
  Paper,
  Select,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TablePagination,
  TableRow,
  TableSortLabel,
  TextField,
  ToggleButton,
  ToggleButtonGroup,
  Typography,
} from '@mui/material'

import FilterListRoundedIcon from '@mui/icons-material/FilterListRounded'
import SearchRoundedIcon from '@mui/icons-material/SearchRounded'
import TableRowsRoundedIcon from '@mui/icons-material/TableRowsRounded'
import ViewModuleRoundedIcon from '@mui/icons-material/ViewModuleRounded'
import {
  getAssessmentLanding,
  getAssessmentLandingFilterOptions,
} from '../../../services/api/assessmentLanding'

import type {
  AssessmentLandingFilterOption,
  AssessmentLandingFilterOptions,
  AssessmentLandingItem,
  AssessmentLandingQuery,
  AssessmentLandingResult,
  AssessmentLandingSortDirection,
  AssessmentLandingSortField,
} from '../../../services/api/assessmentLanding'

import {
  readAssessmentLandingPreferences,
  writeAssessmentLandingPreferences,
} from '../models/assessmentLandingPreferences'

import {
  getAssessmentCardPresentation,
} from '../models/assessmentCardPresentation'

import {
  subscribeAssessmentProjectionChanged,
} from '../models/assessmentProjectionInvalidation'
import type {
  AssessmentLandingCardSize,
  AssessmentLandingViewMode,
} from '../models/assessmentLandingPreferences'

type Props = {
  organizationId:
    | string
    | null
    | undefined
  refreshKey?:
    | string
    | number
}

type MultiSelectOption = {
  value: string
  label: string
}

const emptyOptions:
  AssessmentLandingFilterOptions = {
    statuses: [],
    frameworks: [],
    serviceAgreements: [],
    technologies: [],
  }

function statusColor(
  status: string,
):
  | 'default'
  | 'success'
  | 'warning'
  | 'error'
  | 'info'
  | 'primary' {
  switch (
    status.trim().toLowerCase()
  ) {
    case 'completed':
      return 'success'

    case 'scheduled':
      return 'info'

    case 'in progress':
      return 'primary'

    case 'at risk':
    case 'delayed':
      return 'error'

    default:
      return 'default'
  }
}

function formatDate(
  value:
    | string
    | null,
) {
  if (!value) {
    return 'Not scheduled'
  }

  const date =
    new Date(
      value,
    )

  if (
    Number.isNaN(
      date.getTime(),
    )
  ) {
    return value
  }

  return date.toLocaleDateString()
}

function formatPercent(
  value:
    | number
    | null,
) {
  if (
    value === null ||
    value === undefined
  ) {
    return '\u2014'
  }

  return `${Math.round(
    Number(value),
  )}%`
}

function formatScore(
  assessment:
    AssessmentLandingItem,
) {
  if (
    assessment.currentScore ===
    null
  ) {
    return '\u2014'
  }

  if (
    assessment.maximumScore ===
    null
  ) {
    return String(
      assessment.currentScore,
    )
  }

  return `${assessment.currentScore} / ${assessment.maximumScore}`
}

function formatReadinessCount(
  label: string,
  counts: {
    completed: number
    total: number
  },
) {
  return `${counts.completed}/${counts.total} ${label}`
}

function primaryResourceDisplayName(
  resource:
    AssessmentLandingItem[
      'primaryAssignedResources'
    ][number],
) {
  return (
    resource.displayName?.trim() ||
    'Assigned user'
  )
}
function optionLabel(
  id: string,
  options:
    AssessmentLandingFilterOption[],
) {
  return (
    options.find(
      option =>
        option.id === id,
    )?.name ??
    id
  )
}

function MultiSelectFilter({
  label,
  values,
  options,
  onChange,
}: {
  label: string
  values: string[]
  options: MultiSelectOption[]
  onChange: (
    values: string[],
  ) => void
}) {
  const inputId =
    `assessment-filter-${label
      .toLowerCase()
      .replace(
        /[^a-z0-9]+/g,
        '-',
      )}`

  return (
    <FormControl
      size="small"
      sx={{
        minWidth: 190,
      }}
    >
      <InputLabel
        id={`${inputId}-label`}
      >
        {label}
      </InputLabel>

      <Select
        labelId={`${inputId}-label`}
        id={inputId}
        multiple
        value={values}
        label={label}
        onChange={event => {
          const value =
            event.target.value

          onChange(
            typeof value ===
              'string'
              ? value.split(',')
              : value as string[],
          )
        }}
        renderValue={selected =>
          (selected as string[])
            .map(
              value =>
                options.find(
                  option =>
                    option.value ===
                    value,
                )?.label ??
                value,
            )
            .join(', ')
        }
      >
        {options.map(
          option => (
            <MenuItem
              key={
                option.value
              }
              value={
                option.value
              }
            >
              <Checkbox
                checked={
                  values.includes(
                    option.value,
                  )
                }
                size="small"
              />

              <Typography
                variant="body2"
              >
                {option.label}
              </Typography>
            </MenuItem>
          ),
        )}
      </Select>
    </FormControl>
  )
}

function MetricCard({
  label,
  value,
  selected,
  onClick,
}: {
  label: string
  value: number
  selected?: boolean
  onClick: () => void
}) {
  return (
    <Card
      variant="outlined"
      sx={{
        height: '100%',
        borderColor:
          selected
            ? 'primary.main'
            : 'divider',
      }}
    >
      <CardActionArea
        onClick={onClick}
        sx={{
          height: '100%',
          textAlign: 'left',
        }}
      >
        <CardContent
          sx={{
            px: 2.5,
            py: 2.25,
          }}
        >
          <Typography
            variant="body2"
            color="text.secondary"
            sx={{
              fontWeight: 600,
              mb: 0.5,
            }}
          >
            {label}
          </Typography>

          <Typography
            component="div"
            sx={{
              fontSize: {
                xs: '2rem',
                lg: '2.45rem',
              },
              lineHeight: 1,
              fontWeight: 750,
              letterSpacing:
                '-0.035em',
            }}
          >
            {value}
          </Typography>
        </CardContent>
      </CardActionArea>
    </Card>
  )
}

export default function AssessmentLandingExperience({
  organizationId,
  refreshKey,
}: Props) {
  const navigate =
    useNavigate()
  const initialPreferences =
    readAssessmentLandingPreferences(
      organizationId ??
        '',
    )

  const [
    viewMode,
    setViewMode,
  ] =
    useState<
      AssessmentLandingViewMode
    >(
      initialPreferences
        .viewMode,
    )

  const [
    cardSize,
    setCardSize,
  ] =
    useState<
      AssessmentLandingCardSize
    >(
      initialPreferences
        .cardSize,
    )

  const [
    search,
    setSearch,
  ] =
    useState('')

  const [
    debouncedSearch,
    setDebouncedSearch,
  ] =
    useState('')

  const [
    statuses,
    setStatuses,
  ] =
    useState<string[]>([])

  const [
    frameworkIds,
    setFrameworkIds,
  ] =
    useState<string[]>([])

  const [
    serviceAgreementIds,
    setServiceAgreementIds,
  ] =
    useState<string[]>([])

  const [
    technologyIds,
    setTechnologyIds,
  ] =
    useState<string[]>([])

  const [
    assessmentDateFrom,
    setAssessmentDateFrom,
  ] =
    useState('')

  const [
    assessmentDateTo,
    setAssessmentDateTo,
  ] =
    useState('')

  const [
    activeOnly,
    setActiveOnly,
  ] =
    useState(false)

  const [
    sort,
    setSort,
  ] =
    useState<
      AssessmentLandingSortField
    >('updated')

  const [
    direction,
    setDirection,
  ] =
    useState<
      AssessmentLandingSortDirection
    >('desc')

  const [
    page,
    setPage,
  ] =
    useState(0)

  const [
    pageSize,
    setPageSize,
  ] =
    useState(25)

  const [
    result,
    setResult,
  ] =
    useState<
      AssessmentLandingResult | null
    >(null)

  const [
    filterOptions,
    setFilterOptions,
  ] =
    useState<
      AssessmentLandingFilterOptions
    >(emptyOptions)

  const [
    loading,
    setLoading,
  ] =
    useState(false)

  const [
    resultError,
    setResultError,
  ] =
    useState<
      string | null
    >(null)

  const [
    filterError,
    setFilterError,
  ] =
    useState<
      string | null
    >(null)

  const [
    retryRevision,
    setRetryRevision,
  ] =
    useState(0)
  const [
    filtersOpen,
    setFiltersOpen,
  ] =
    useState(false)


  useEffect(
    () => {
      return subscribeAssessmentProjectionChanged(
        detail => {
          if (
            detail.organizationId !==
              organizationId
          ) {
            return
          }

          /*
           * The landing query reads persisted Assessment progress
           * and preliminary score. Incrementing the existing retry
           * revision causes the current filtered/sorted view to
           * refetch without resetting user preferences.
           */
          setRetryRevision(
            current =>
              current + 1,
          )

          void detail.assessmentId
        },
      )
    },
    [
      organizationId,
    ],
  )

  useEffect(
    () => {
      const timeout =
        window.setTimeout(
          () => {
            setDebouncedSearch(
              search.trim(),
            )
          },
          250,
        )

      return () => {
        window.clearTimeout(
          timeout,
        )
      }
    },
    [
      search,
    ],
  )

  useEffect(
    () => {
      if (!organizationId) {
        return
      }

      let active =
        true

      getAssessmentLandingFilterOptions(
        organizationId,
      )
        .then(
          options => {
            if (active) {
              setFilterError(
                null,
              )

              setFilterOptions(
                options,
              )
            }
          },
        )
        .catch(
          () => {
            if (active) {
              setFilterError(
                'Filter metadata could not be loaded.',
              )
            }
          },
        )

      return () => {
        active =
          false
      }
    },
    [
      organizationId,
      refreshKey,
      retryRevision,
    ],
  )

  const query =
    useMemo<
      AssessmentLandingQuery
    >(
      () => ({
        search:
          debouncedSearch,
        statuses,
        frameworkIds,
        serviceAgreementIds,
        technologyIds,
        assessmentDateFrom,
        assessmentDateTo,
        activeOnly,
        sort,
        direction,
        page:
          page + 1,
        pageSize,
      }),
      [
        debouncedSearch,
        statuses,
        frameworkIds,
        serviceAgreementIds,
        technologyIds,
        assessmentDateFrom,
        assessmentDateTo,
        activeOnly,
        sort,
        direction,
        page,
        pageSize,
      ],
    )

  useEffect(
    () => {
      if (!organizationId) {
        return
      }

      let active =
        true

      Promise.resolve().then(
        () => {
          if (active) {
            setLoading(
              true,
            )

            setResultError(
              null,
            )
          }
        },
      )

      getAssessmentLanding(
        organizationId,
        query,
      )
        .then(
          nextResult => {
            if (active) {
              setResult(
                nextResult,
              )
            }
          },
        )
        .catch(
          () => {
            if (active) {
              setResultError(
                'Assessment inventory could not be loaded.',
              )
            }
          },
        )
        .finally(
          () => {
            if (active) {
              setLoading(
                false,
              )
            }
          },
        )

      return () => {
        active =
          false
      }
    },
    [
      organizationId,
      query,
      refreshKey,
      retryRevision,
    ],
  )

  const currentPreset:
    'all'
    | 'active'
    | 'completed'
    | null =
      activeOnly
        ? 'active'
        : (
            statuses.length ===
              1 &&
            statuses[0]
              .toLowerCase() ===
              'completed'
          )
          ? 'completed'
          : statuses.length ===
              0
            ? 'all'
            : null

  const hasAnyFilter =
    Boolean(
      search.trim() ||
      activeOnly ||
      statuses.length ||
      frameworkIds.length ||
      serviceAgreementIds.length ||
      technologyIds.length ||
      assessmentDateFrom ||
      assessmentDateTo,
    )

  const statusOptions:
    MultiSelectOption[] =
      filterOptions.statuses.map(
        status => ({
          value:
            status,
          label:
            status,
        }),
      )

  const frameworkOptions:
    MultiSelectOption[] =
      filterOptions.frameworks.map(
        option => ({
          value:
            option.id,
          label:
            option.name,
        }),
      )

  const serviceAgreementOptions:
    MultiSelectOption[] =
      filterOptions
        .serviceAgreements
        .map(
          option => ({
            value:
              option.id,
            label:
              option.name,
          }),
        )

  const technologyOptions:
    MultiSelectOption[] =
      filterOptions.technologies.map(
        option => ({
          value:
            option.id,
          label:
            option.name,
        }),
      )

  function resetPage() {
    setPage(
      0,
    )
  }

  function applyPreset(
    preset:
      | 'all'
      | 'active'
      | 'completed',
  ) {
    resetPage()

    if (
      preset ===
      'active'
    ) {
      setActiveOnly(
        true,
      )

      setStatuses(
        [],
      )

      return
    }

    setActiveOnly(
      false,
    )

    setStatuses(
      preset ===
        'completed'
        ? [
            'Completed',
          ]
        : [],
    )
  }

  function changeViewMode(
    next:
      AssessmentLandingViewMode,
  ) {
    setViewMode(
      next,
    )

    if (organizationId) {
      writeAssessmentLandingPreferences(
        organizationId,
        {
          viewMode:
            next,
          cardSize,
        },
      )
    }
  }

  function changeCardSize(
    next:
      AssessmentLandingCardSize,
  ) {
    setCardSize(
      next,
    )

    if (organizationId) {
      writeAssessmentLandingPreferences(
        organizationId,
        {
          viewMode,
          cardSize:
            next,
        },
      )
    }
  }

  function clearFilters() {
    setSearch(
      '',
    )

    setDebouncedSearch(
      '',
    )

    setStatuses(
      [],
    )

    setFrameworkIds(
      [],
    )

    setServiceAgreementIds(
      [],
    )

    setTechnologyIds(
      [],
    )

    setAssessmentDateFrom(
      '',
    )

    setAssessmentDateTo(
      '',
    )

    setActiveOnly(
      false,
    )

    resetPage()
  }

  function requestSort(
    field:
      AssessmentLandingSortField,
  ) {
    resetPage()

    if (sort === field) {
      setDirection(
        current =>
          current ===
          'asc'
            ? 'desc'
            : 'asc',
      )

      return
    }

    setSort(
      field,
    )

    setDirection(
      'asc',
    )
  }

  function openAssessment(
    assessmentId: string,
  ) {
    navigate(
      `/assessments/${assessmentId}`,
    )
  }

  if (!organizationId) {
    return (
      <Alert
        severity="info"
      >
        Select an organization workspace to view assessments.
      </Alert>
    )
  }

  const summary =
    result?.summary

  const cardPresentation =
    getAssessmentCardPresentation(
      cardSize,
    )

  return (
    <Stack
      spacing={2.5}
    >
      <Box
        sx={{
          display: 'grid',
          gridTemplateColumns:
            'repeat(auto-fit, minmax(170px, 1fr))',
          gap: 1.5,
        }}
      >
        <MetricCard
          label="All Assessments"
          value={
            summary?.total ??
            0
          }
          selected={
            currentPreset ===
            'all'
          }
          onClick={() =>
            applyPreset(
              'all',
            )
          }
        />

        <MetricCard
          label="Active"
          value={
            summary?.active ??
            0
          }
          selected={
            currentPreset ===
            'active'
          }
          onClick={() =>
            applyPreset(
              'active',
            )
          }
        />

        <MetricCard
          label="Scheduled"
          value={
            summary?.scheduled ??
            0
          }
          selected={
            statuses.length ===
              1 &&
            statuses[0] ===
              'Scheduled'
          }
          onClick={() => {
            resetPage()

            setActiveOnly(
              false,
            )

            setStatuses([
              'Scheduled',
            ])
          }}
        />

        <MetricCard
          label="In Progress"
          value={
            summary?.inProgress ??
            0
          }
          selected={
            statuses.length ===
              1 &&
            statuses[0] ===
              'In Progress'
          }
          onClick={() => {
            resetPage()

            setActiveOnly(
              false,
            )

            setStatuses([
              'In Progress',
            ])
          }}
        />

        <MetricCard
          label="Completed"
          value={
            summary?.completed ??
            0
          }
          selected={
            currentPreset ===
            'completed'
          }
          onClick={() =>
            applyPreset(
              'completed',
            )
          }
        />
      </Box>

      <Stack
        spacing={1.5}
      >
        <Stack
          direction={{
            xs: 'column',
            lg: 'row',
          }}
          spacing={1.25}
          sx={{
            alignItems: {
              xs: 'stretch',
              lg: 'center',
            },
          }}
        >
          <TextField
            size="small"
            placeholder="Search assessments..."
            value={search}
            onChange={event => {
              setSearch(
                event.target.value,
              )

              resetPage()
            }}
            sx={{
              flexGrow: 1,
              minWidth: 0,
              '& .MuiOutlinedInput-root': {
                minHeight: 46,
              },
            }}
            slotProps={{
              input: {
                startAdornment: (
                  <InputAdornment
                    position="start"
                  >
                    <SearchRoundedIcon
                      fontSize="small"
                      color="action"
                    />
                  </InputAdornment>
                ),
              },
            }}
          />

          <Button
            variant="outlined"
            startIcon={
              <FilterListRoundedIcon />
            }
            onClick={() =>
              setFiltersOpen(
                current =>
                  !current,
              )
            }
            aria-expanded={
              filtersOpen
            }
            sx={{
              minHeight: 46,
              px: 2,
              whiteSpace: 'nowrap',
              bgcolor:
                filtersOpen
                  ? 'action.selected'
                  : 'transparent',
            }}
          >
            Filters
          </Button>

          <ToggleButtonGroup
            size="small"
            exclusive
            value={viewMode}
            onChange={(
              _,
              value:
                AssessmentLandingViewMode
                | null,
            ) => {
              if (value) {
                changeViewMode(
                  value,
                )
              }
            }}
            aria-label="Assessment presentation"
            sx={{
              minHeight: 46,
              '& .MuiToggleButton-root': {
                minHeight: 46,
                px: 2,
                gap: 0.75,
                textTransform: 'none',
                fontWeight: 650,
              },
            }}
          >
            <ToggleButton
              value="card"
            >
              <ViewModuleRoundedIcon
                fontSize="small"
              />
              Cards
            </ToggleButton>

            <ToggleButton
              value="list"
            >
              <TableRowsRoundedIcon
                fontSize="small"
              />
              Table
            </ToggleButton>
          </ToggleButtonGroup>

          <ToggleButtonGroup
            size="small"
            exclusive
            disabled={
              viewMode !==
              'card'
            }
            value={cardSize}
            onChange={(
              _,
              value:
                AssessmentLandingCardSize
                | null,
            ) => {
              if (value) {
                changeCardSize(
                  value,
                )
              }
            }}
            aria-label="Assessment card size"
            sx={{
              minHeight: 46,
              '& .MuiToggleButton-root': {
                minWidth: 48,
                minHeight: 46,
                px: 1.5,
                textTransform: 'none',
                fontWeight: 700,
              },
            }}
          >
            <ToggleButton
              value="small"
            >
              S
            </ToggleButton>

            <ToggleButton
              value="medium"
            >
              M
            </ToggleButton>

            <ToggleButton
              value="large"
            >
              L
            </ToggleButton>
          </ToggleButtonGroup>
        </Stack>

        <Collapse
          in={filtersOpen}
          timeout="auto"
          unmountOnExit
        >
          <Paper
            variant="outlined"
            sx={{
              p: 2,
            }}
          >
            <Stack
              spacing={2}
            >
              <Stack
                direction={{
                  xs: 'column',
                  md: 'row',
                }}
                spacing={1.25}
                sx={{
                  alignItems: {
                    xs: 'stretch',
                    md: 'center',
                  },
                  justifyContent:
                    'space-between',
                }}
              >
                <ToggleButtonGroup
                  size="small"
                  exclusive
                  value={
                    currentPreset
                  }
                  onChange={(
                    _,
                    value:
                      | 'all'
                      | 'active'
                      | 'completed'
                      | null,
                  ) => {
                    if (value) {
                      applyPreset(
                        value,
                      )
                    }
                  }}
                  aria-label="Assessment preset"
                >
                  <ToggleButton
                    value="all"
                  >
                    All
                  </ToggleButton>

                  <ToggleButton
                    value="active"
                  >
                    Active
                  </ToggleButton>

                  <ToggleButton
                    value="completed"
                  >
                    Completed
                  </ToggleButton>
                </ToggleButtonGroup>

                <ToggleButtonGroup
                  size="small"
                  exclusive
                  value={direction}
                  onChange={(
                    _,
                    value:
                      AssessmentLandingSortDirection
                      | null,
                  ) => {
                    if (value) {
                      setDirection(
                        value,
                      )

                      resetPage()
                    }
                  }}
                  aria-label="Sort direction"
                >
                  <ToggleButton
                    value="asc"
                  >
                    Asc
                  </ToggleButton>

                  <ToggleButton
                    value="desc"
                  >
                    Desc
                  </ToggleButton>
                </ToggleButtonGroup>
              </Stack>

              <Box
                sx={{
                  display: 'grid',
                  gridTemplateColumns: {
                    xs:
                      '1fr',
                    sm:
                      'repeat(2, minmax(0, 1fr))',
                    xl:
                      'repeat(4, minmax(0, 1fr))',
                  },
                  gap: 1.5,
                }}
              >
                <MultiSelectFilter
                  label="Status"
                  values={statuses}
                  options={statusOptions}
                  onChange={values => {
                    setStatuses(
                      values,
                    )

                    setActiveOnly(
                      false,
                    )

                    resetPage()
                  }}
                />

                <MultiSelectFilter
                  label="Framework"
                  values={frameworkIds}
                  options={frameworkOptions}
                  onChange={values => {
                    setFrameworkIds(
                      values,
                    )

                    resetPage()
                  }}
                />

                <MultiSelectFilter
                  label="Service Agreement"
                  values={serviceAgreementIds}
                  options={serviceAgreementOptions}
                  onChange={values => {
                    setServiceAgreementIds(
                      values,
                    )

                    resetPage()
                  }}
                />

                <MultiSelectFilter
                  label="In-Scope Technology"
                  values={technologyIds}
                  options={technologyOptions}
                  onChange={values => {
                    setTechnologyIds(
                      values,
                    )

                    resetPage()
                  }}
                />

                <TextField
                  size="small"
                  type="date"
                  label="Assessment Date From"
                  value={assessmentDateFrom}
                  onChange={event => {
                    setAssessmentDateFrom(
                      event.target.value,
                    )

                    resetPage()
                  }}
                  slotProps={{
                    inputLabel: {
                      shrink: true,
                    },
                  }}
                />

                <TextField
                  size="small"
                  type="date"
                  label="Assessment Date To"
                  value={assessmentDateTo}
                  onChange={event => {
                    setAssessmentDateTo(
                      event.target.value,
                    )

                    resetPage()
                  }}
                  slotProps={{
                    inputLabel: {
                      shrink: true,
                    },
                  }}
                />

                <FormControl
                  size="small"
                >
                  <InputLabel
                    id="assessment-sort-field-label"
                  >
                    Sort By
                  </InputLabel>

                  <Select
                    labelId="assessment-sort-field-label"
                    label="Sort By"
                    value={sort}
                    onChange={event => {
                      setSort(
                        event.target
                          .value as
                          AssessmentLandingSortField,
                      )

                      resetPage()
                    }}
                  >
                    <MenuItem
                      value="updated"
                    >
                      Last Updated
                    </MenuItem>

                    <MenuItem
                      value="name"
                    >
                      Assessment Name
                    </MenuItem>

                    <MenuItem
                      value="assessmentDate"
                    >
                      Assessment Date
                    </MenuItem>

                    <MenuItem
                      value="status"
                    >
                      Status
                    </MenuItem>

                    <MenuItem
                      value="framework"
                    >
                      Framework
                    </MenuItem>

                    <MenuItem
                      value="progress"
                    >
                      Progress
                    </MenuItem>

                    <MenuItem
                      value="readiness"
                    >
                      Readiness
                    </MenuItem>

                    <MenuItem
                      value="score"
                    >
                      Score
                    </MenuItem>
                  </Select>
                </FormControl>
              </Box>

              <Stack
                direction={{
                  xs: 'column',
                  sm: 'row',
                }}
                spacing={1}
                sx={{
                  alignItems: {
                    xs:
                      'stretch',
                    sm:
                      'center',
                  },
                  justifyContent:
                    'space-between',
                }}
              >
                <Stack
                  direction="row"
                  spacing={1}
                  sx={{
                    flexWrap:
                      'wrap',
                    gap: 0.75,
                  }}
                >
                  {activeOnly && (
                    <Chip
                      size="small"
                      label="Active Assessments"
                      onDelete={() => {
                        setActiveOnly(
                          false,
                        )

                        resetPage()
                      }}
                    />
                  )}

                  {statuses.map(
                    status => (
                      <Chip
                        key={`status-${status}`}
                        size="small"
                        label={`Status: ${status}`}
                        onDelete={() => {
                          setStatuses(
                            current =>
                              current.filter(
                                item =>
                                  item !==
                                  status,
                              ),
                          )

                          resetPage()
                        }}
                      />
                    ),
                  )}

                  {frameworkIds.map(
                    id => (
                      <Chip
                        key={`framework-${id}`}
                        size="small"
                        label={`Framework: ${optionLabel(
                          id,
                          filterOptions.frameworks,
                        )}`}
                        onDelete={() => {
                          setFrameworkIds(
                            current =>
                              current.filter(
                                item =>
                                  item !==
                                  id,
                              ),
                          )

                          resetPage()
                        }}
                      />
                    ),
                  )}

                  {serviceAgreementIds.map(
                    id => (
                      <Chip
                        key={`agreement-${id}`}
                        size="small"
                        label={`Service Agreement: ${optionLabel(
                          id,
                          filterOptions.serviceAgreements,
                        )}`}
                        onDelete={() => {
                          setServiceAgreementIds(
                            current =>
                              current.filter(
                                item =>
                                  item !==
                                  id,
                              ),
                          )

                          resetPage()
                        }}
                      />
                    ),
                  )}

                  {technologyIds.map(
                    id => (
                      <Chip
                        key={`technology-${id}`}
                        size="small"
                        label={`Technology: ${optionLabel(
                          id,
                          filterOptions.technologies,
                        )}`}
                        onDelete={() => {
                          setTechnologyIds(
                            current =>
                              current.filter(
                                item =>
                                  item !==
                                  id,
                              ),
                          )

                          resetPage()
                        }}
                      />
                    ),
                  )}

                  {assessmentDateFrom && (
                    <Chip
                      size="small"
                      label={`From: ${assessmentDateFrom}`}
                      onDelete={() => {
                        setAssessmentDateFrom(
                          '',
                        )

                        resetPage()
                      }}
                    />
                  )}

                  {assessmentDateTo && (
                    <Chip
                      size="small"
                      label={`To: ${assessmentDateTo}`}
                      onDelete={() => {
                        setAssessmentDateTo(
                          '',
                        )

                        resetPage()
                      }}
                    />
                  )}
                </Stack>

                {hasAnyFilter && (
                  <Button
                    size="small"
                    onClick={clearFilters}
                  >
                    Clear All
                  </Button>
                )}
              </Stack>
            </Stack>
          </Paper>
        </Collapse>
      </Stack>
      {filterError && (
        <Alert
          severity="warning"
        >
          {filterError}
        </Alert>
      )}

      {resultError && (
        <Alert
          severity="error"
          action={
            <Button
              color="inherit"
              size="small"
              onClick={() =>
                setRetryRevision(
                  current =>
                    current + 1,
                )
              }
            >
              Retry
            </Button>
          }
        >
          {resultError}
        </Alert>
      )}

      {loading && !result && (
        <Box
          sx={{
            display:
              'flex',
            justifyContent:
              'center',
            py: 6,
          }}
        >
          <CircularProgress />
        </Box>
      )}

      {!loading &&
        result &&
        result.items.length ===
          0 && (
          <Paper
            variant="outlined"
            sx={{
              p: 4,
              textAlign:
                'center',
            }}
          >
            <Typography
              variant="h6"
            >
              {hasAnyFilter
                ? 'No assessments match these filters'
                : 'No assessments yet'}
            </Typography>

            <Typography
              variant="body2"
              color="text.secondary"
              sx={{
                mt: 0.5,
              }}
            >
              {hasAnyFilter
                ? 'Adjust or clear the current filters to expand the result set.'
                : 'Create an assessment to begin the assessment workflow.'}
            </Typography>
          </Paper>
        )}
      {result &&
        result.items.length >
          0 &&
        viewMode ===
          'list' && (
          <TableContainer
            component={Paper}
            variant="outlined"
          >
            <Table size="medium">
              <TableHead>
                <TableRow>
                  <TableCell
                    sortDirection={
                      sort === 'name'
                        ? direction
                        : false
                    }
                  >
                    <TableSortLabel
                      active={
                        sort === 'name'
                      }
                      direction={
                        sort === 'name'
                          ? direction
                          : 'asc'
                      }
                      onClick={() =>
                        requestSort(
                          'name',
                        )
                      }
                    >
                      Assessment
                    </TableSortLabel>
                  </TableCell>

                  <TableCell>
                    Assessment Type
                  </TableCell>

                  <TableCell
                    sortDirection={
                      sort === 'framework'
                        ? direction
                        : false
                    }
                  >
                    <TableSortLabel
                      active={
                        sort === 'framework'
                      }
                      direction={
                        sort === 'framework'
                          ? direction
                          : 'asc'
                      }
                      onClick={() =>
                        requestSort(
                          'framework',
                        )
                      }
                    >
                      Framework
                    </TableSortLabel>
                  </TableCell>

                  <TableCell
                    sortDirection={
                      sort ===
                        'assessmentDate'
                        ? direction
                        : false
                    }
                  >
                    <TableSortLabel
                      active={
                        sort ===
                        'assessmentDate'
                      }
                      direction={
                        sort ===
                          'assessmentDate'
                          ? direction
                          : 'asc'
                      }
                      onClick={() =>
                        requestSort(
                          'assessmentDate',
                        )
                      }
                    >
                      Assessment Date
                    </TableSortLabel>
                  </TableCell>

                  <TableCell
                    sortDirection={
                      sort === 'status'
                        ? direction
                        : false
                    }
                  >
                    <TableSortLabel
                      active={
                        sort === 'status'
                      }
                      direction={
                        sort === 'status'
                          ? direction
                          : 'asc'
                      }
                      onClick={() =>
                        requestSort(
                          'status',
                        )
                      }
                    >
                      Status
                    </TableSortLabel>
                  </TableCell>

                  <TableCell
                    sortDirection={
                      sort === 'score'
                        ? direction
                        : false
                    }
                  >
                    <TableSortLabel
                      active={
                        sort === 'score'
                      }
                      direction={
                        sort === 'score'
                          ? direction
                          : 'asc'
                      }
                      onClick={() =>
                        requestSort(
                          'score',
                        )
                      }
                    >
                      Score
                    </TableSortLabel>
                  </TableCell>

                  <TableCell
                    sortDirection={
                      sort === 'progress'
                        ? direction
                        : false
                    }
                  >
                    <TableSortLabel
                      active={
                        sort === 'progress'
                      }
                      direction={
                        sort === 'progress'
                          ? direction
                          : 'asc'
                      }
                      onClick={() =>
                        requestSort(
                          'progress',
                        )
                      }
                    >
                      Progress
                    </TableSortLabel>
                  </TableCell>

                  <TableCell
                    sortDirection={
                      sort === 'readiness'
                        ? direction
                        : false
                    }
                  >
                    <TableSortLabel
                      active={
                        sort === 'readiness'
                      }
                      direction={
                        sort === 'readiness'
                          ? direction
                          : 'asc'
                      }
                      onClick={() =>
                        requestSort(
                          'readiness',
                        )
                      }
                    >
                      Readiness
                    </TableSortLabel>
                  </TableCell>
                </TableRow>
              </TableHead>

              <TableBody>
                {result.items.map(
                  assessment => (
                    <TableRow
                      key={
                        assessment.id
                      }
                      hover
                      onClick={() =>
                        openAssessment(
                          assessment.id,
                        )
                      }
                      sx={{
                        cursor:
                          'pointer',
                      }}
                    >
                      <TableCell>
                        <Stack
                          spacing={0.4}
                          sx={{
                            minWidth:
                              220,
                          }}
                        >
                          <Typography
                            variant="body2"
                            sx={{
                              fontWeight:
                                700,
                            }}
                          >
                            {assessment.name}
                          </Typography>

                          <Typography
                            variant="caption"
                            color="text.secondary"
                          >
                            {assessment.description?.trim() ||
                              'No description'}
                          </Typography>
                        </Stack>
                      </TableCell>

                      <TableCell>
                        <Stack
                          direction="row"
                          spacing={1}
                          sx={{
                            alignItems:
                              'center',
                            flexWrap:
                              'wrap',
                            minWidth:
                              210,
                          }}
                        >

                          <Chip
                            size="small"
                            label={
                              assessment.assessmentType?.trim() ||
                              'Unspecified'
                            }
                            variant="outlined"
                          />
                        </Stack>
                      </TableCell>

                      <TableCell>
                        <Stack
                          spacing={0.25}
                        >
                          <Typography
                            variant="body2"
                            sx={{
                              fontWeight:
                                600,
                            }}
                          >
                            {assessment.framework}
                          </Typography>
                        </Stack>
                      </TableCell>

                      <TableCell>
                        {formatDate(
                          assessment.assessmentDate,
                        )}
                      </TableCell>

                      <TableCell>
                        <Chip
                          size="small"
                          label={
                            assessment.status
                          }
                          color={
                            statusColor(
                              assessment.status,
                            )
                          }
                        />
                      </TableCell>

                      <TableCell>
                        <Typography
                          variant="body2"
                          sx={{
                            fontWeight:
                              700,
                          }}
                        >
                          {formatScore(
                            assessment,
                          )}
                        </Typography>
                      </TableCell>

                      <TableCell
                        sx={{
                          minWidth:
                            150,
                        }}
                      >
                        <Stack
                          spacing={0.5}
                        >
                          <Typography
                            variant="body2"
                            sx={{
                              fontWeight:
                                600,
                            }}
                          >
                            {formatPercent(
                              assessment.progressPercent,
                            )}
                          </Typography>

                          <LinearProgress
                            variant="determinate"
                            value={
                              Math.max(
                                0,
                                Math.min(
                                  100,
                                  Number(
                                    assessment.progressPercent,
                                  ),
                                ),
                              )
                            }
                          />
                        </Stack>
                      </TableCell>

                      <TableCell>
                        <Stack spacing={0.25}>
                          <Typography
                            variant="caption"
                            sx={{
                              fontWeight:
                                600,
                            }}
                          >
                            {formatReadinessCount(
                              'domains',
                              assessment.domainReadiness,
                            )}
                          </Typography>

                          <Typography
                            variant="caption"
                            sx={{
                              fontWeight:
                                600,
                            }}
                          >
                            {formatReadinessCount(
                              'controls',
                              assessment.controlReadiness,
                            )}
                          </Typography>

                          <Typography
                            variant="caption"
                            sx={{
                              fontWeight:
                                600,
                            }}
                          >
                            {formatReadinessCount(
                              'objectives',
                              assessment.objectiveReadiness,
                            )}
                          </Typography>
                        </Stack>
                      </TableCell>
                    </TableRow>
                  ),
                )}
              </TableBody>
            </Table>

            <TablePagination
              component="div"
              count={result.totalCount}
              page={page}
              rowsPerPage={pageSize}
              rowsPerPageOptions={[
                10,
                25,
                50,
              ]}
              onPageChange={(
                _,
                nextPage,
              ) =>
                setPage(
                  nextPage,
                )
              }
              onRowsPerPageChange={
                event => {
                  setPageSize(
                    Number(
                      event.target.value,
                    ),
                  )

                  resetPage()
                }
              }
            />
          </TableContainer>
        )}
      {result &&
        result.items.length >
          0 &&
        viewMode ===
          'card' && (
          <>
            <Box
              sx={{
                display:
                  'grid',
                gridTemplateColumns:
                  cardPresentation.fullWidth
                    ? '1fr'
                    : `repeat(auto-fit, minmax(min(100%, ${cardPresentation.minWidth}px), 1fr))`,
                gap:
                  cardPresentation.gap,
              }}
            >
              {result.items.map(
                assessment => (
                  <Card
                    key={
                      assessment.id
                    }
                    variant="outlined"
                    sx={{
                      height:
                        '100%',
                      borderRadius:
                        2,
                    }}
                  >
                    <CardActionArea
                      onClick={() =>
                        openAssessment(
                          assessment.id,
                        )
                      }
                      sx={{
                        height:
                          '100%',
                        alignItems:
                          'stretch',
                        textAlign:
                          'left',
                      }}
                    >
                      <CardContent
                        sx={{
                          p:
                            cardSize ===
                            'large'
                              ? 2.5
                              : 2,
                          '&:last-child': {
                            pb:
                              cardSize ===
                              'large'
                                ? 2.5
                                : 2,
                          },
                        }}
                      >
                        {cardSize ===
                        'large' ? (
                          <Box
                            sx={{
                              display:
                                'grid',
                              gridTemplateColumns: {
                              xs: '1fr',
                              lg: 'minmax(225px, 0.76fr) minmax(390px, 1.34fr) minmax(235px, 0.78fr) minmax(290px, 0.98fr)',
                              xl: 'minmax(240px, 0.74fr) minmax(440px, 1.38fr) minmax(250px, 0.78fr) minmax(320px, 1fr)',
                            },
                              alignItems:
                                'stretch',
                              gap: {
                                xs: 2,
                                xl: 0,
                              },
                            }}
                          >
                            <Stack
                              spacing={1}
                              sx={{
                                pr: {
                                  xl: 3,
                                },
                                minWidth:
                                  0,
                              }}
                            >
                              <Stack
                                direction="row"
                                spacing={1}
                                sx={{
                                  justifyContent:
                                    'space-between',
                                  alignItems:
                                    'flex-start',
                                }}
                              >
                                <Typography
                                  variant="h6"
                                  sx={{
                                    fontWeight:
                                      750,
                                    color:
                                      'primary.main',
                                  }}
                                >
                                  {assessment.name}
                                </Typography>

                                <Chip
                                  size="small"
                                  label={
                                    assessment.status
                                  }
                                  color={
                                    statusColor(
                                      assessment.status,
                                    )
                                  }
                                />
                              </Stack>

                              <Stack
                                direction="row"
                                spacing={1}
                                sx={{
                                  alignItems:
                                    'center',
                                  flexWrap:
                                    'wrap',
                                }}
                              >

                                <Chip
                                  size="small"
                                  label={
                                    assessment.assessmentType?.trim() ||
                                    'Unspecified'
                                  }
                                  variant="outlined"
                                />
                              </Stack>

                              <Typography
                                variant="body2"
                                color="text.secondary"
                              >
                                {assessment.description?.trim() ||
                                  'No description'}
                              </Typography>

                              <Box>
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
                                      650,
                                  }}
                                >
                                  {assessment.framework}
                                </Typography>
                              </Box>

                              <Box>
                                <Typography
                                  variant="caption"
                                  color="text.secondary"
                                >
                                  Date
                                </Typography>

                                <Typography
                                  variant="body2"
                                  sx={{
                                    fontWeight:
                                      650,
                                  }}
                                >
                                  {formatDate(
                                    assessment.assessmentDate,
                                  )}
                                </Typography>
                              </Box>
                            </Stack>

                            <Stack
                              data-testid="assessment-large-score-progress"
                              direction="row"
                              spacing={{
                                xs: 3,
                                lg: 4,
                              }}
                              sx={{
                                width: '100%',
                                minWidth: 0,
                                alignItems: 'center',
                                '& > *': {
                                  flex: '1 1 0',
                                  minWidth: 0,
                                  border: '0 !important',
                                  borderColor: 'transparent !important',
                                  borderRadius: '0 !important',
                                  boxShadow: 'none !important',
                                  backgroundColor: 'transparent !important',
                                  px: '0 !important',
                                  py: '0 !important',
                                },
                              }}
                            >
                              <Box
                                sx={{
                                  p: 1.5,
                                  border:
                                    '1px solid',
                                  borderColor:
                                    'divider',
                                  borderRadius:
                                    1.5,
                                }}
                              >
                                <Typography
                                  variant="caption"
                                  color="text.secondary"
                                >
                                  Score
                                </Typography>

                                <Typography
                                  data-testid="assessment-large-score-value"
                                  component="div"
                                  sx={{
                                    mt: 0.5,
                                    fontSize: {
                                      xs: '2rem',
                                      lg: '2.65rem',
                                      xl: '3rem',
                                    },
                                    lineHeight: 1,
                                    fontWeight: 800,
                                    letterSpacing: '-0.045em',
                                    whiteSpace: 'nowrap',
                                  }}
                                >
                                  {formatScore(
                                    assessment,
                                  )}
                                </Typography>
                              </Box>

                              <Box
                                sx={{
                                  p: 1.5,
                                  border:
                                    '1px solid',
                                  borderColor:
                                    'divider',
                                  borderRadius:
                                    1.5,
                                }}
                              >
                                <Stack
                                  direction="row"
                                  sx={{
                                    justifyContent:
                                      'space-between',
                                    alignItems:
                                      'center',
                                  }}
                                >
                                  <Typography
                                    variant="caption"
                                    color="text.secondary"
                                  >
                                    Progress
                                  </Typography>

                                  <Typography
                                    data-testid="assessment-large-progress-value"
                                    component="div"
                                    sx={{
                                      fontSize: {
                                        xs: '2rem',
                                        lg: '2.65rem',
                                        xl: '3rem',
                                      },
                                      lineHeight: 1,
                                      fontWeight: 800,
                                      letterSpacing: '-0.045em',
                                      whiteSpace: 'nowrap',
                                    }}
                                  >
                                    {formatPercent(
                                      assessment.progressPercent,
                                    )}
                                  </Typography>
                                </Stack>

                                <LinearProgress
                                  variant="determinate"
                                  value={
                                    Math.max(
                                      0,
                                      Math.min(
                                        100,
                                        Number(
                                          assessment.progressPercent,
                                        ),
                                      ),
                                    )
                                  }
                                  sx={{
                                    mt: 1,
                                  }}
                                />
                              </Box>
                            </Stack>

                            <Stack
                              spacing={1}
                              sx={{
                                px: {
                                  xl: 3,
                                },
                                borderLeft: {
                                  xl:
                                    '1px solid',
                                },
                                borderColor:
                                  'divider',
                                justifyContent:
                                  'center',
                              }}
                            >
                              <Typography
                                variant="caption"
                                color="text.secondary"
                                sx={{
                                  fontWeight:
                                    700,
                                }}
                              >
                                Readiness
                              </Typography>

                              <Typography
                                variant="body2"
                                sx={{
                                  fontWeight:
                                    650,
                                }}
                              >
                                {formatReadinessCount(
                                  'domains',
                                  assessment.domainReadiness,
                                )}
                              </Typography>

                              <Typography
                                variant="body2"
                                sx={{
                                  fontWeight:
                                    650,
                                }}
                              >
                                {formatReadinessCount(
                                  'controls',
                                  assessment.controlReadiness,
                                )}
                              </Typography>

                              <Typography
                                variant="body2"
                                sx={{
                                  fontWeight:
                                    650,
                                }}
                              >
                                {formatReadinessCount(
                                  'objectives',
                                  assessment.objectiveReadiness,
                                )}
                              </Typography>
                            </Stack>

                            <Stack
                              spacing={1}
                              sx={{
                                pl: {
                                  xl: 3,
                                },
                                borderLeft: {
                                  xl:
                                    '1px solid',
                                },
                                borderColor:
                                  'divider',
                                justifyContent:
                                  'center',
                              }}
                            >
                              <Typography
                                variant="caption"
                                color="text.secondary"
                                sx={{
                                  fontWeight:
                                    700,
                                }}
                              >
                                Primary Assigned Resources
                              </Typography>

                              {assessment
                                .primaryAssignedResources
                                .length ===
                                0 ? (
                                <Typography
                                  variant="body2"
                                  color="text.secondary"
                                >
                                  No primary resources assigned
                                </Typography>
                              ) : (
                                assessment
                                  .primaryAssignedResources
                                  .map(
                                    resource => (
                                      <Box
                                        key={
                                          resource.assignmentId
                                        }
                                      >
                                        <Typography
                                          variant="body2"
                                          sx={{
                                            fontWeight:
                                              700,
                                          }}
                                        >
                                          {primaryResourceDisplayName(
                                            resource,
                                          )}
                                        </Typography>

                                        <Typography
                                          variant="caption"
                                          color="text.secondary"
                                        >
                                          {resource.roleName}
                                        </Typography>
                                      </Box>
                                    ),
                                  )
                              )}
                            </Stack>
                          </Box>
                        ) : (
                          <Stack
                            spacing={
                              cardSize ===
                              'small'
                                ? 1.25
                                : 1.5
                            }
                          >
                            <Stack
                              direction="row"
                              spacing={1}
                              sx={{
                                justifyContent:
                                  'space-between',
                                alignItems:
                                  'flex-start',
                              }}
                            >
                              <Typography
                                variant="subtitle1"
                                sx={{
                                  fontWeight:
                                    750,
                                  color:
                                    'primary.main',
                                }}
                              >
                                {assessment.name}
                              </Typography>

                              <Chip
                                size="small"
                                label={
                                  assessment.status
                                }
                                color={
                                  statusColor(
                                    assessment.status,
                                  )
                                }
                              />
                            </Stack>

                            <Stack
                              direction="row"
                              spacing={1}
                              sx={{
                                alignItems:
                                  'center',
                                flexWrap:
                                  'wrap',
                              }}
                            >

                              <Chip
                                size="small"
                                label={
                                  assessment.assessmentType?.trim() ||
                                  'Unspecified'
                                }
                                variant="outlined"
                              />
                            </Stack>

                            <Typography
                              variant="body2"
                              color="text.secondary"
                            >
                              {assessment.description?.trim() ||
                                'No description'}
                            </Typography>

                            <Box>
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
                                    650,
                                }}
                              >
                                {assessment.framework}
                              </Typography>
                            </Box>

                            <Box>
                              <Typography
                                variant="caption"
                                color="text.secondary"
                              >
                                Date
                              </Typography>

                              <Typography
                                variant="body2"
                                sx={{
                                  fontWeight:
                                    650,
                                }}
                              >
                                {formatDate(
                                  assessment.assessmentDate,
                                )}
                              </Typography>
                            </Box>

                            <Box
                              sx={{
                                display:
                                  'grid',
                                gridTemplateColumns:
                                  'repeat(2, minmax(0, 1fr))',
                                gap: 1,
                              }}
                            >
                              <Box
                                sx={{
                                  p: 1.25,
                                  border:
                                    '1px solid',
                                  borderColor:
                                    'divider',
                                  borderRadius:
                                    1.5,
                                }}
                              >
                                <Typography
                                  variant="caption"
                                  color="text.secondary"
                                >
                                  Score
                                </Typography>

                                <Typography
                                  variant="body1"
                                  sx={{
                                    fontWeight:
                                      750,
                                  }}
                                >
                                  {formatScore(
                                    assessment,
                                  )}
                                </Typography>
                              </Box>

                              <Box
                                sx={{
                                  p: 1.25,
                                  border:
                                    '1px solid',
                                  borderColor:
                                    'divider',
                                  borderRadius:
                                    1.5,
                                }}
                              >
                                <Typography
                                  variant="caption"
                                  color="text.secondary"
                                >
                                  Progress
                                </Typography>

                                <Typography
                                  variant="body1"
                                  sx={{
                                    fontWeight:
                                      750,
                                  }}
                                >
                                  {formatPercent(
                                    assessment.progressPercent,
                                  )}
                                </Typography>

                                <LinearProgress
                                  variant="determinate"
                                  value={
                                    Math.max(
                                      0,
                                      Math.min(
                                        100,
                                        Number(
                                          assessment.progressPercent,
                                        ),
                                      ),
                                    )
                                  }
                                  sx={{
                                    mt: 0.75,
                                  }}
                                />
                              </Box>
                            </Box>

                            {cardSize ===
                              'medium' && (
                              <Box
                                sx={{
                                  pt: 1.25,
                                  borderTop:
                                    '1px solid',
                                  borderColor:
                                    'divider',
                                }}
                              >
                                <Typography
                                  variant="caption"
                                  color="text.secondary"
                                  sx={{
                                    fontWeight:
                                      700,
                                  }}
                                >
                                  Readiness
                                </Typography>

                                <Stack
                                  spacing={0.5}
                                  sx={{
                                    mt: 0.75,
                                  }}
                                >
                                  <Typography
                                    variant="body2"
                                    sx={{
                                      fontWeight:
                                        650,
                                    }}
                                  >
                                    {formatReadinessCount(
                                      'domains',
                                      assessment.domainReadiness,
                                    )}
                                  </Typography>

                                  <Typography
                                    variant="body2"
                                    sx={{
                                      fontWeight:
                                        650,
                                    }}
                                  >
                                    {formatReadinessCount(
                                      'controls',
                                      assessment.controlReadiness,
                                    )}
                                  </Typography>

                                  <Typography
                                    variant="body2"
                                    sx={{
                                      fontWeight:
                                        650,
                                    }}
                                  >
                                    {formatReadinessCount(
                                      'objectives',
                                      assessment.objectiveReadiness,
                                    )}
                                  </Typography>
                                </Stack>
                              </Box>
                            )}
                          </Stack>
                        )}
                      </CardContent>
                    </CardActionArea>
                  </Card>
                ),
              )}
            </Box>

            <Paper
              variant="outlined"
            >
              <TablePagination
                component="div"
                count={result.totalCount}
                page={page}
                rowsPerPage={pageSize}
                rowsPerPageOptions={[
                  10,
                  25,
                  50,
                ]}
                onPageChange={(
                  _,
                  nextPage,
                ) =>
                  setPage(
                    nextPage,
                  )
                }
                onRowsPerPageChange={
                  event => {
                    setPageSize(
                      Number(
                        event.target.value,
                      ),
                    )

                    resetPage()
                  }
                }
              />
            </Paper>
          </>
        )}
      {loading && result && (
        <LinearProgress />
      )}
    </Stack>
  )
}