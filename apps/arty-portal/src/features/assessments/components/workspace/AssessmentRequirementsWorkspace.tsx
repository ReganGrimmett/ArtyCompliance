import {
  Box,
  Breadcrumbs,
  Button,
  ButtonBase,
  Chip,
  Divider,
  LinearProgress,
  Pagination,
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
  useMediaQuery,
} from '@mui/material'

import {
  useEffect,
  useMemo,
  useState,
} from 'react'

import type {
  AssessmentExecutionNode,
  AssessmentExecutionWorkspace,
} from '../../../../services/api/assessmentExecution'

import type {
  AssessmentAssessor,
} from '../../../../services/api/assessmentConfiguration'

import {
  getAssessmentConfiguration,
} from '../../../../services/api/assessmentConfiguration'
import {
  buildAssessmentRequirementHierarchy,
  filterAndSortAssessmentRequirementItems,
  getAssessmentRequirementRollup,
  normalizeAssessmentRequirementSelection,
  requirementStatusLabel,
  resolveAssessmentRequirementLevel,
} from '../../requirements/models/assessmentRequirementsExperienceModel'

import type {
  AssessmentRequirementCardSize,
  AssessmentRequirementHierarchy,
  AssessmentRequirementHierarchyItem,
  AssessmentRequirementHierarchyLevel,
  AssessmentRequirementSelection,
  AssessmentRequirementSort,
  AssessmentRequirementStatusKey,
  AssessmentRequirementViewMode,
} from '../../requirements/models/assessmentRequirementsExperienceModel'

import {
  activeAssessmentRequirementFilterCount,
  applyAssessmentRequirementFilters,
  conciseObjectiveIdentifier,
  emptyAssessmentRequirementFilters,
} from '../../requirements/models/assessmentRequirementFiltersModel'

import type {
  AssessmentRequirementFilterRecord,
  AssessmentRequirementFilterState,
} from '../../requirements/models/assessmentRequirementFiltersModel'

import {
  assessmentRequirementPageCount,
  assessmentRequirementPageRange,
  assessmentRequirementPageSizeOptions,
  assessmentRequirementWorkspaceStatePreferenceKey,
  clampAssessmentRequirementPage,
  loadAssessmentRequirementWorkspaceState,
  paginateAssessmentRequirementItems,
  serializeAssessmentRequirementWorkspaceState,
} from '../../requirements/models/assessmentRequirementWorkspaceState'

import AssessmentObjectiveWorkspace from './AssessmentObjectiveWorkspace'
import {
  useAssessmentWorkspace,
} from './useAssessmentWorkspace'


interface Props {
  execution:
    AssessmentExecutionWorkspace

  organizationId:
    string

  assessmentId:
    string
}


interface LevelPresentation {
  view:
    AssessmentRequirementViewMode
  size:
    AssessmentRequirementCardSize
}


interface PresentationPreferences {
  domains:
    LevelPresentation
  controls:
    LevelPresentation
  objectives:
    LevelPresentation
}


type ListLevel =
  Exclude<
    AssessmentRequirementHierarchyLevel,
    'objective'
  >


const preferenceKey =
  'arty.assessmentRequirements.presentation.v1'


const defaultPreferences:
PresentationPreferences = {
  domains: {
    view:
      'cards',
    size:
      'medium',
  },
  controls: {
    view:
      'cards',
    size:
      'medium',
  },
  objectives: {
    view:
      'cards',
    size:
      'medium',
  },
}


function validView(
  value:
    unknown,
): value is AssessmentRequirementViewMode {
  return (
    value ===
      'cards' ||
    value ===
      'table'
  )
}


function validSize(
  value:
    unknown,
): value is AssessmentRequirementCardSize {
  return (
    value ===
      'small' ||
    value ===
      'medium' ||
    value ===
      'large'
  )
}


function loadPreferences():
PresentationPreferences {
  try {
    const raw =
      window.localStorage.getItem(
        preferenceKey,
      )

    if (
      !raw
    ) {
      return defaultPreferences
    }

    const parsed =
      JSON.parse(
        raw,
      ) as Partial<
        Record<
          ListLevel,
          Partial<LevelPresentation>
        >
      >

    const resolve =
      (
        level:
          ListLevel,
      ): LevelPresentation => ({
        view:
          validView(
            parsed[
              level
            ]?.view,
          )
            ? parsed[
                level
              ]!.view!
            : defaultPreferences[
                level
              ].view,
        size:
          validSize(
            parsed[
              level
            ]?.size,
          )
            ? parsed[
                level
              ]!.size!
            : defaultPreferences[
                level
              ].size,
      })

    return {
      domains:
        resolve(
          'domains',
        ),
      controls:
        resolve(
          'controls',
        ),
      objectives:
        resolve(
          'objectives',
        ),
    }
  } catch {
    return defaultPreferences
  }
}


function selectionFromUrl(
  hierarchy:
    AssessmentRequirementHierarchy,
) {
  const parameters =
    new URLSearchParams(
      window.location.search,
    )

  return normalizeAssessmentRequirementSelection(
    hierarchy,
    {
      domainId:
        parameters.get(
          'reqDomain',
        ),
      controlId:
        parameters.get(
          'reqControl',
        ),
      objectiveId:
        parameters.get(
          'reqObjective',
        ),
    },
  )
}


function writeSelectionToUrl(
  selection:
    AssessmentRequirementSelection,
) {
  const url =
    new URL(
      window.location.href,
    )

  url.searchParams.delete(
    'reqDomain',
  )

  url.searchParams.delete(
    'reqControl',
  )

  url.searchParams.delete(
    'reqObjective',
  )

  if (
    selection.domainId
  ) {
    url.searchParams.set(
      'reqDomain',
      selection.domainId,
    )
  }

  if (
    selection.controlId
  ) {
    url.searchParams.set(
      'reqControl',
      selection.controlId,
    )
  }

  if (
    selection.objectiveId
  ) {
    url.searchParams.set(
      'reqObjective',
      selection.objectiveId,
    )
  }

  window.history.pushState(
    {},
    '',
    url,
  )
}


function statusChipColor(
  status:
    AssessmentRequirementStatusKey,
):
  | 'default'
  | 'primary'
  | 'success'
  | 'warning'
  | 'error' {
  switch (
    status
  ) {
    case 'met':
    case 'trending-met':
      return 'success'

    case 'needs-evidence':
      return 'warning'

    case 'not-met':
    case 'trending-not-met':
      return 'error'

    case 'in-progress':
      return 'primary'

    default:
      return 'default'
  }
}


function StatusChip({
  status,
}: {
  status:
    AssessmentRequirementStatusKey
}) {
  return (
    <Chip
      size="small"
      color={
        statusChipColor(
          status,
        )
      }
      variant={
        status ===
        'not-started'
          ? 'outlined'
          : 'filled'
      }
      label={
        requirementStatusLabel(
          status,
        )
      }
    />
  )
}


function MetricCard({
  label,
  value,
  helper,
}: {
  label:
    string
  value:
    string | number
  helper?:
    string
}) {
  return (
    <Paper
      variant="outlined"
      sx={{
        p:
          1.5,
        minWidth:
          0,
      }}
    >
      <Typography
        variant="caption"
        color="text.secondary"
      >
        {label}
      </Typography>

      <Typography
        variant="h6"
        sx={{
          fontWeight:
            800,
          mt:
            0.25,
        }}
      >
        {value}
      </Typography>

      {helper ? (
        <Typography
          variant="caption"
          color="text.secondary"
        >
          {helper}
        </Typography>
      ) : null}
    </Paper>
  )
}


function RequirementSummaryStrip({
  level,
  items,
}: {
  level:
    ListLevel
  items:
    AssessmentRequirementHierarchyItem[]
}) {
  const objectiveCount =
    items.reduce(
      (
        total,
        item,
      ) =>
        total +
        (
          level ===
          'objectives'
            ? 1
            : item.rollup
                .objectiveCount
        ),
      0,
    )

  const assessedCount =
    items.reduce(
      (
        total,
        item,
      ) =>
        total +
        (
          level ===
          'objectives'
            ? (
                item.rollup
                  .primaryStatus ===
                'not-started'
                  ? 0
                  : 1
              )
            : item.rollup
                .assessedObjectiveCount
        ),
      0,
    )

  const progress =
    objectiveCount >
      0
      ? Math.round(
          (
            assessedCount /
            objectiveCount
          ) *
          100,
        )
      : 0

  const needsEvidence =
    items.reduce(
      (
        total,
        item,
      ) =>
        total +
        item.rollup
          .statuses
          .needsEvidence,
      0,
    )

  const trendingNotMet =
    items.reduce(
      (
        total,
        item,
      ) =>
        total +
        item.rollup
          .statuses
          .trendingNotMet +
        item.rollup
          .statuses
          .notMet,
      0,
    )

  const levelLabel =
    level ===
      'domains'
      ? 'Domains'
      : level ===
          'controls'
        ? 'Controls'
        : 'Objectives'

  return (
    <Box
      sx={{
        display:
          'grid',
        gridTemplateColumns: {
          xs:
            'repeat(2, minmax(0, 1fr))',
          md:
            'repeat(5, minmax(0, 1fr))',
        },
        gap:
          1.25,
      }}
    >
      <MetricCard
        label={
          `Total ${levelLabel}`
        }
        value={
          items.length
        }
      />

      <MetricCard
        label="Objectives"
        value={
          objectiveCount
        }
      />

      <MetricCard
        label="Progress"
        value={
          `${progress}%`
        }
        helper={
          `${assessedCount} of ${objectiveCount} engaged`
        }
      />

      <MetricCard
        label="Needs Evidence"
        value={
          needsEvidence
        }
      />

      <MetricCard
        label="Trending Not Met"
        value={
          trendingNotMet
        }
      />
    </Box>
  )
}


function ContextNavigationCard({
  node,
  hierarchy,
  active,
  compact,
  horizontal,
  onSelect,
}: {
  node:
    AssessmentExecutionNode
  hierarchy:
    AssessmentRequirementHierarchy
  active:
    boolean
  compact:
    boolean
  horizontal:
    boolean
  onSelect:
    () => void
}) {
  const rollup =
    getAssessmentRequirementRollup(
      hierarchy,
      node,
    )

  return (
    <ButtonBase
      onClick={
        onSelect
      }
      aria-current={
        active
          ? 'page'
          : undefined
      }
      aria-label={
        `Select ${node.title}`
      }
      sx={{
        display:
          'block',
        textAlign:
          'left',
        flexShrink:
          0,
        width:
          horizontal
            ? (
                active
                  ? 270
                  : 225
              )
            : (
                active
                  ? '100%'
                  : 'calc(100% - 14px)'
              ),
        ml:
          (
            horizontal ||
            active
          )
            ? 0
            : 1.75,
        border:
          '1px solid',
        borderColor:
          active
            ? 'primary.main'
            : 'divider',
        borderRadius:
          2,
        bgcolor:
          active
            ? 'action.selected'
            : 'background.paper',
        p:
          active
            ? 1.5
            : compact
              ? 1
              : 1.25,
        transition:
          'width 160ms ease, margin 160ms ease, border-color 160ms ease, background-color 160ms ease, box-shadow 160ms ease',
        '&:hover, &:focus-visible': {
          width:
            horizontal
              ? (
                  active
                    ? 270
                    : 260
                )
              : '100%',
          ml:
            0,
          borderColor:
            active
              ? 'primary.main'
              : 'primary.light',
          bgcolor:
            active
              ? 'action.selected'
              : 'action.hover',
          boxShadow:
            active
              ? 2
              : 1,
        },
      }}
    >
      <Stack
        spacing={
          active
            ? 0.75
            : 0.35
        }
      >
        <Stack
          direction="row"
          spacing={1}
          sx={{
            alignItems:
              'center',
            justifyContent:
              'space-between',
          }}
        >
          <Box
            sx={{
              minWidth:
                0,
            }}
          >
            <Typography
              variant={
                active
                  ? 'subtitle1'
                  : 'body2'
              }
              sx={{
                fontWeight:
                  active
                    ? 800
                    : 650,
                lineHeight:
                  1.3,
              }}
            >
              {node.title}
            </Typography>

            <Typography
              variant="caption"
              color="text.secondary"
              sx={{
                fontWeight:
                  650,
              }}
            >
              {node.code}
            </Typography>
          </Box>

          <StatusChip
            status={
              rollup
                .primaryStatus
            }
          />
        </Stack>

        {active ? (
          <>
            <Typography
              variant="caption"
              color="text.secondary"
            >
              {rollup.controlCount > 0
                ? `${rollup.controlCount} Controls · `
                : ''}
              {rollup.objectiveCount} Objectives
            </Typography>

            <LinearProgress
              variant="determinate"
              value={
                rollup.progressPercent
              }
              sx={{
                height:
                  5,
                borderRadius:
                  999,
              }}
            />

            <Typography
              variant="caption"
              color="text.secondary"
            >
              {rollup.progressPercent}% assessed
            </Typography>
          </>
        ) : null}
      </Stack>
    </ButtonBase>
  )
}


function RequirementContextNavigator({
  hierarchy,
  selection,
  horizontal,
  onSelectDomain,
  onSelectControl,
  onSelectObjective,
}: {
  hierarchy:
    AssessmentRequirementHierarchy
  selection:
    AssessmentRequirementSelection
  horizontal:
    boolean
  onSelectDomain:
    (
      node:
        AssessmentExecutionNode,
    ) => void
  onSelectControl:
    (
      node:
        AssessmentExecutionNode,
    ) => void
  onSelectObjective:
    (
      node:
        AssessmentExecutionNode,
    ) => void
}) {
  const activeDomain =
    selection.domainId
      ? hierarchy
          .nodeById
          .get(
            selection.domainId,
          )
      : undefined

  const activeControl =
    selection.controlId
      ? hierarchy
          .nodeById
          .get(
            selection.controlId,
          )
      : undefined

  const controls =
    selection.domainId
      ? hierarchy
          .controlsByDomainId
          .get(
            selection.domainId,
          ) ?? []
      : []

  const objectives =
    selection.controlId
      ? hierarchy
          .objectivesByControlId
          .get(
            selection.controlId,
          ) ?? []
      : []

  return (
    <Paper
      variant="outlined"
      data-testid="assessment-requirements-context-navigator"
      sx={{
        p:
          1.5,
        position:
          horizontal
            ? 'static'
            : 'sticky',
        top:
          horizontal
            ? undefined
            : 16,
        maxHeight:
          horizontal
            ? 'none'
            : 'calc(100vh - 170px)',
        overflowY:
          horizontal
            ? 'visible'
            : 'auto',
      }}
    >
      <Stack
        spacing={1.25}
      >
        <Box>
          <Typography
            variant="subtitle2"
            sx={{
              fontWeight:
                800,
            }}
          >
            Requirements Hierarchy
          </Typography>

          <Typography
            variant="caption"
            color="text.secondary"
          >
            Hover previews. Click selects.
          </Typography>
        </Box>

        <Divider />

        <Typography
          variant="overline"
          color="text.secondary"
          sx={{
            fontWeight:
              800,
          }}
        >
          Domains
        </Typography>

        <Stack
          direction={
            horizontal
              ? 'row'
              : 'column'
          }
          spacing={0.75}
          sx={{
            overflowX:
              horizontal
                ? 'auto'
                : 'visible',
            pb:
              horizontal
                ? 0.5
                : 0,
          }}
        >
          {hierarchy.domains.map(
            domain => (
              <ContextNavigationCard
                key={
                  domain
                    .assessmentFrameworkNodeId
                }
                node={
                  domain
                }
                hierarchy={
                  hierarchy
                }
                active={
                  domain
                    .assessmentFrameworkNodeId ===
                  selection.domainId
                }
                compact
                horizontal={
                  horizontal
                }
                onSelect={() =>
                  onSelectDomain(
                    domain,
                  )
                }
              />
            ),
          )}
        </Stack>

        {activeDomain &&
        activeControl ? (
          <>
            <Divider />

            <Typography
              variant="overline"
              color="text.secondary"
              sx={{
                fontWeight:
                  800,
              }}
            >
              {activeDomain.title} Controls
            </Typography>

            <Stack
              direction={
                horizontal
                  ? 'row'
                  : 'column'
              }
              spacing={0.75}
              sx={{
                overflowX:
                  horizontal
                    ? 'auto'
                    : 'visible',
              }}
            >
              {controls.map(
                control => (
                  <ContextNavigationCard
                    key={
                      control
                        .assessmentFrameworkNodeId
                    }
                    node={
                      control
                    }
                    hierarchy={
                      hierarchy
                    }
                    active={
                      control
                        .assessmentFrameworkNodeId ===
                      selection.controlId
                    }
                    compact
                    horizontal={
                      horizontal
                    }
                    onSelect={() =>
                      onSelectControl(
                        control,
                      )
                    }
                  />
                ),
              )}
            </Stack>
          </>
        ) : null}

        {activeControl &&
        selection.objectiveId ? (
          <>
            <Divider />

            <Typography
              variant="overline"
              color="text.secondary"
              sx={{
                fontWeight:
                  800,
              }}
            >
              Objectives
            </Typography>

            <Stack
              direction={
                horizontal
                  ? 'row'
                  : 'column'
              }
              spacing={0.5}
              sx={{
                overflowX:
                  horizontal
                    ? 'auto'
                    : 'visible',
              }}
            >
              {objectives.map(
                objective => (
                  <ButtonBase
                    key={
                      objective
                        .assessmentFrameworkNodeId
                    }
                    onClick={() =>
                      onSelectObjective(
                        objective,
                      )
                    }
                    aria-current={
                      objective
                        .assessmentFrameworkNodeId ===
                      selection.objectiveId
                        ? 'page'
                        : undefined
                    }
                    sx={{
                      justifyContent:
                        'flex-start',
                      flexShrink:
                        0,
                      minWidth:
                        horizontal
                          ? 210
                          : 0,
                      width:
                        horizontal
                          ? 'auto'
                          : '100%',
                      textAlign:
                        'left',
                      border:
                        '1px solid',
                      borderColor:
                        objective
                          .assessmentFrameworkNodeId ===
                        selection.objectiveId
                          ? 'primary.main'
                          : 'transparent',
                      bgcolor:
                        objective
                          .assessmentFrameworkNodeId ===
                        selection.objectiveId
                          ? 'action.selected'
                          : 'transparent',
                      borderRadius:
                        1.5,
                      px:
                        1,
                      py:
                        0.75,
                      '&:hover, &:focus-visible': {
                        bgcolor:
                          'action.hover',
                      },
                    }}
                  >
                    <Stack
                      direction="row"
                      spacing={1}
                      sx={{
                        alignItems:
                          'center',
                      }}
                    >
                      <Typography
                        variant="body2"
                        sx={{
                          fontWeight:
                            800,
                        }}
                      >
                        {objective.code}
                      </Typography>

                      <Typography
                        variant="caption"
                        color="text.secondary"
                        noWrap
                      >
                        {objective.title}
                      </Typography>
                    </Stack>
                  </ButtonBase>
                ),
              )}
            </Stack>
          </>
        ) : null}
      </Stack>
    </Paper>
  )
}


function createEmptyRequirementFilters():
AssessmentRequirementFilterState {
  return {
    ...emptyAssessmentRequirementFilters,
    statuses:
      [],
    workflowStates:
      [],
    objectiveCompletion:
      [],
    trendingDeterminations:
      [],
    finalDeterminations:
      [],
    evidenceStates:
      [],
    assignedAssessorUserIds:
      [],
    assessmentMethods:
      [],
  }
}


function toggleFilterArray<
  T extends string,
>(
  values:
    T[],
  value:
    T,
) {
  return values.includes(
    value,
  )
    ? values.filter(
        current =>
          current !==
          value,
      )
    : [
        ...values,
        value,
      ]
}


function uniqueFilterValues(
  values:
    Array<
      string |
      null |
      undefined
    >,
) {
  return [
    ...new Set(
      values
        .map(
          value =>
            value?.trim() ??
            '',
        )
        .filter(
          Boolean,
        ),
    ),
  ].sort(
    (
      left,
      right,
    ) =>
      left.localeCompare(
        right,
      ),
  )
}


function latestNodeUpdate(
  nodes:
    AssessmentExecutionNode[],
) {
  let latest:
    string |
    null =
      null

  let latestTime =
    Number.NEGATIVE_INFINITY

  nodes.forEach(
    node => {
      if (
        !node.updatedAtUtc
      ) {
        return
      }

      const time =
        Date.parse(
          node.updatedAtUtc,
        )

      if (
        Number.isNaN(
          time,
        ) ||
        time <=
          latestTime
      ) {
        return
      }

      latest =
        node.updatedAtUtc

      latestTime =
        time
    },
  )

  return latest
}


function objectivesForRequirementItem(
  hierarchy:
    AssessmentRequirementHierarchy,
  item:
    AssessmentRequirementHierarchyItem,
  level:
    ListLevel,
) {
  if (
    level ===
    'objectives'
  ) {
    return [
      item.node,
    ]
  }

  if (
    level ===
    'controls'
  ) {
    return (
      hierarchy
        .objectivesByControlId
        .get(
          item
            .node
            .assessmentFrameworkNodeId,
        ) ??
      []
    )
  }

  const controls =
    hierarchy
      .controlsByDomainId
      .get(
        item
          .node
          .assessmentFrameworkNodeId,
      ) ??
    []

  return controls.flatMap(
    control =>
      hierarchy
        .objectivesByControlId
        .get(
          control
            .assessmentFrameworkNodeId,
        ) ??
      [],
  )
}


function aggregateTrendingDetermination(
  objectives:
    AssessmentExecutionNode[],
) {
  const values =
    new Set(
      objectives
        .map(
          node =>
            node
              .trendingDetermination,
        )
        .filter(
          (
            value,
          ): value is string =>
            Boolean(
              value,
            ),
        ),
    )

  if (
    values.has(
      'TrendingNotMet',
    )
  ) {
    return 'TrendingNotMet'
  }

  if (
    values.has(
      'NeedsEvidence',
    )
  ) {
    return 'NeedsEvidence'
  }

  if (
    values.has(
      'TrendingMet',
    )
  ) {
    return 'TrendingMet'
  }

  return null
}


function buildRequirementFilterRecord(
  hierarchy:
    AssessmentRequirementHierarchy,
  item:
    AssessmentRequirementHierarchyItem,
  level:
    ListLevel,
): AssessmentRequirementFilterRecord {
  const objectives =
    objectivesForRequirementItem(
      hierarchy,
      item,
      level,
    )

  const completedObjectives =
    objectives.filter(
      objective =>
        Boolean(
          objective
            .determination,
        ),
    ).length

  const assessmentMethods =
    uniqueFilterValues(
      objectives.flatMap(
        objective =>
          objective
            .assessmentMethods ??
          [],
      ),
    )

  const nodesForUpdate =
    level ===
      'objectives'
      ? [
          item.node,
        ]
      : [
          item.node,
          ...objectives,
        ]

  return {
    id:
      item
        .node
        .assessmentFrameworkNodeId,

    level,

    code:
      item.node.code,

    title:
      requirementDisplayTitle(
        item.node,
        level,
      ),

    status:
      item
        .rollup
        .primaryStatus,

    workflowState:
      item.node.workflowState ||
      'NotStarted',

    evaluationState:
      item.node.evaluationState ||
      'NotStarted',

    progressPercent:
      item
        .rollup
        .progressPercent,

    objectiveCount:
      item
        .rollup
        .objectiveCount,

    completedObjectiveCount:
      completedObjectives,

    needsEvidence:
      item
        .rollup
        .statuses
        .needsEvidence >
      0,

    trendingDetermination:
      level ===
        'objectives'
        ? (
            item
              .node
              .trendingDetermination ??
            null
          )
        : aggregateTrendingDetermination(
            objectives,
          ),

    finalDetermination:
      level ===
        'objectives'
        ? (
            item
              .node
              .determination ??
            null
          )
        : null,

    evidenceRequirementCount:
      item
        .rollup
        .evidenceRequirementCount,

    collectedEvidenceCount:
      item
        .rollup
        .collectedEvidenceCount,

    assignedAssessorUserId:
      level ===
        'objectives'
        ? (
            item
              .node
              .assignedAssessorUserId ??
            null
          )
        : null,

    assessmentMethods,

    findingCount:
      item
        .rollup
        .findingCount,

    workItemCount:
      item
        .rollup
        .workItemCount,

    updatedAtUtc:
      latestNodeUpdate(
        nodesForUpdate,
      ),
  }
}


function savedViewFilters(
  value:
    string,
):
AssessmentRequirementFilterState {
  const filters =
    createEmptyRequirementFilters()

  switch (
    value
  ) {
    case 'evidence-gaps':
      return {
        ...filters,
        needsEvidence:
          true,
        evidenceStates: [
          'missing',
          'partial',
        ],
      }

    case 'trending-met':
      return {
        ...filters,
        trendingDeterminations: [
          'TrendingMet',
        ],
      }

    case 'trending-not-met':
      return {
        ...filters,
        trendingDeterminations: [
          'TrendingNotMet',
        ],
      }

    case 'active-work':
      return {
        ...filters,
        statuses: [
          'in-progress',
        ],
      }

    case 'not-started':
      return {
        ...filters,
        statuses: [
          'not-started',
        ],
      }

    default:
      return filters
  }
}


function humanizeFilterValue(
  value:
    string,
) {
  return value
    .replace(
      /([a-z])([A-Z])/g,
      '$1 $2',
    )
    .replace(
      /[-_]+/g,
      ' ',
    )
    .replace(
      /\b\w/g,
      character =>
        character
          .toUpperCase(),
    )
}


function requirementDisplayTitle(
  node:
    AssessmentExecutionNode,
  level:
    ListLevel,
) {
  let title =
    node.title.trim()

  if (
    level ===
    'controls'
  ) {
    title =
      title
        .replace(
          /^(?:requirements?|control)\s*[:–—-]\s*/i,
          '',
        )
        .replace(
          /\s+requirements?$/i,
          '',
        )
        .trim()

    return title ||
      'Control details'
  }

  if (
    level ===
    'objectives'
  ) {
    title =
      title
        .replace(
          /^(?:assessment\s+objective|objective)\s*[:–—-]\s*/i,
          '',
        )
        .trim()

    if (
      /^(?:assessment\s+objective|objective)$/i.test(
        title,
      )
    ) {
      return 'Objective details'
    }

    return title ||
      'Objective details'
  }

  return title
}


function requirementIdentifier(
  node:
    AssessmentExecutionNode,
  level:
    ListLevel,
) {
  return level ===
    'objectives'
    ? conciseObjectiveIdentifier(
        node.code,
      )
    : node.code
}


function formatRequirementDate(
  value:
    string |
    null |
    undefined,
) {
  if (!value) {
    return '—'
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
    return '—'
  }

  return parsed.toLocaleDateString()
}


function formatEvidenceCount(
  collected:
    number,
  required:
    number,
) {
  if (
    required <=
    0
  ) {
    return `${collected}`
  }

  return `${collected} / ${required}`
}


function normalizedPercent(
  value:
    string,
) {
  if (
    value.trim() ===
    ''
  ) {
    return null
  }

  const parsed =
    Number(
      value,
    )

  if (
    !Number.isFinite(
      parsed,
    )
  ) {
    return null
  }

  return Math.min(
    100,
    Math.max(
      0,
      parsed,
    ),
  )
}

function RequirementToolbar({
  level,
  search,
  filters,
  savedView,
  sort,
  presentation,
  availableRecords,
  assessorLabelsByUserId,
  onSearchChange,
  onFiltersChange,
  onSavedViewChange,
  onSortChange,
  onPresentationChange,
}: {
  level:
    ListLevel
  search:
    string
  filters:
    AssessmentRequirementFilterState
  savedView:
    string
  sort:
    AssessmentRequirementSort
  presentation:
    LevelPresentation
  availableRecords:
    AssessmentRequirementFilterRecord[]
  assessorLabelsByUserId:
    Map<string, string>
  onSearchChange:
    (
      value:
        string,
    ) => void
  onFiltersChange:
    (
      value:
        AssessmentRequirementFilterState,
    ) => void
  onSavedViewChange:
    (
      value:
        string,
    ) => void
  onSortChange:
    (
      value:
        AssessmentRequirementSort,
    ) => void
  onPresentationChange:
    (
      value:
        LevelPresentation,
    ) => void
}) {
  const [
    filtersOpen,
    setFiltersOpen,
  ] =
    useState(
      false,
    )

  const levelLabel =
    level ===
      'domains'
      ? 'domains'
      : level ===
          'controls'
        ? 'controls'
        : 'objectives'

  const activeFilterCount =
    activeAssessmentRequirementFilterCount(
      filters,
    )

  const workflowValues =
    uniqueFilterValues(
      availableRecords.map(
        item =>
          item.workflowState,
      ),
    )

  const assessorValues =
    uniqueFilterValues(
      availableRecords.map(
        item =>
          item
            .assignedAssessorUserId,
      ),
    )

  const methodValues =
    uniqueFilterValues(
      availableRecords.flatMap(
        item =>
          item.assessmentMethods,
      ),
    )

  const finalDeterminationValues =
    uniqueFilterValues(
      availableRecords.map(
        item =>
          item.finalDetermination,
      ),
    )

  const updateFilters =
    (
      next:
        AssessmentRequirementFilterState,
    ) => {
      onFiltersChange(
        next,
      )
    }

  const statusOptions = [
    [
      'not-started',
      'Not Started',
    ],
    [
      'in-progress',
      'In Progress',
    ],
    [
      'needs-evidence',
      'Needs Evidence',
    ],
    [
      'trending-met',
      'Trending Met',
    ],
    [
      'trending-not-met',
      'Trending Not Met',
    ],
    [
      'met',
      'Met',
    ],
    [
      'not-met',
      'Not Met',
    ],
  ] as const

  const trendingOptions = [
    [
      'NeedsEvidence',
      'Needs Evidence',
    ],
    [
      'TrendingMet',
      'Trending Met',
    ],
    [
      'TrendingNotMet',
      'Trending Not Met',
    ],
  ] as const

  return (
    <Paper
      variant="outlined"
      sx={{
        p:
          1.25,
      }}
    >
      <Stack
        spacing={1}
      >
        <Stack
          direction={{
            xs:
              'column',
            lg:
              'row',
          }}
          spacing={1}
          sx={{
            alignItems: {
              xs:
                'stretch',
              lg:
                'center',
            },
            justifyContent:
              'space-between',
          }}
        >
          <Stack
            direction={{
              xs:
                'column',
              sm:
                'row',
            }}
            spacing={1}
            sx={{
              flex:
                1,
              minWidth:
                0,
              flexWrap:
                'wrap',
            }}
          >
            <TextField
              size="small"
              value={
                search
              }
              placeholder={
                `Search ${levelLabel}...`
              }
              onChange={
                event =>
                  onSearchChange(
                    event
                      .target
                      .value,
                  )
              }
              slotProps={{
                htmlInput: {
                  'aria-label':
                    `Search ${levelLabel}`,
                },
              }}
              sx={{
                minWidth: {
                  sm:
                    220,
                },
                flex: {
                  sm:
                    1,
                },
                maxWidth: {
                  lg:
                    360,
                },
              }}
            />

            <TextField
              select
              size="small"
              label="Saved View"
              value={
                savedView
              }
              onChange={
                event =>
                  onSavedViewChange(
                    event
                      .target
                      .value,
                  )
              }
              sx={{
                minWidth:
                  165,
              }}
            >
              <option
                value="all"
              >
                All Items
              </option>

              <option
                value="evidence-gaps"
              >
                Evidence Gaps
              </option>

              <option
                value="trending-met"
              >
                Trending Met
              </option>

              <option
                value="trending-not-met"
              >
                Trending Not Met
              </option>

              <option
                value="active-work"
              >
                Active Work
              </option>

              <option
                value="not-started"
              >
                Not Started
              </option>

              <option
                value="custom"
                disabled
              >
                Custom Filters
              </option>
            </TextField>

            <TextField
              select
              size="small"
              label="Sort"
              value={
                sort
              }
              onChange={
                event =>
                  onSortChange(
                    event
                      .target
                      .value as
                      AssessmentRequirementSort,
                  )
              }
              sx={{
                minWidth:
                  145,
              }}
            >
              <option
                value="framework"
              >
                Framework Order
              </option>

              <option
                value="name"
              >
                Name
              </option>

              <option
                value="progress"
              >
                Progress
              </option>
            </TextField>

            <Button
              variant={
                activeFilterCount >
                0
                  ? 'contained'
                  : 'outlined'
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
                minWidth:
                  110,
                textTransform:
                  'none',
              }}
            >
              Filters
              {activeFilterCount >
              0
                ? ` (${activeFilterCount})`
                : ''}
            </Button>
          </Stack>

          <Stack
            direction="row"
            spacing={1}
            sx={{
              alignItems:
                'center',
              justifyContent: {
                xs:
                  'space-between',
                lg:
                  'flex-end',
              },
            }}
          >
            <ToggleButtonGroup
              exclusive
              size="small"
              value={
                presentation.view
              }
              onChange={(
                _,
                next:
                  AssessmentRequirementViewMode |
                  null,
              ) => {
                if (
                  next
                ) {
                  onPresentationChange({
                    ...presentation,
                    view:
                      next,
                  })
                }
              }}
              aria-label="Requirements presentation"
            >
              <ToggleButton
                value="cards"
              >
                Cards
              </ToggleButton>

              <ToggleButton
                value="table"
              >
                Table
              </ToggleButton>
            </ToggleButtonGroup>

            <ToggleButtonGroup
              exclusive
              size="small"
              value={
                presentation.size
              }
              disabled={
                presentation.view ===
                'table'
              }
              onChange={(
                _,
                next:
                  AssessmentRequirementCardSize |
                  null,
              ) => {
                if (
                  next
                ) {
                  onPresentationChange({
                    ...presentation,
                    size:
                      next,
                  })
                }
              }}
              aria-label="Requirement card size"
            >
              <ToggleButton
                value="small"
                aria-label="Small cards"
              >
                S
              </ToggleButton>

              <ToggleButton
                value="medium"
                aria-label="Medium cards"
              >
                M
              </ToggleButton>

              <ToggleButton
                value="large"
                aria-label="Large cards"
              >
                L
              </ToggleButton>
            </ToggleButtonGroup>
          </Stack>
        </Stack>

        {filtersOpen ? (
          <>
            <Divider />

            <Stack
              spacing={1.5}
              data-testid="assessment-requirement-filters"
            >
              <Stack
                direction="row"
                spacing={1}
                sx={{
                  justifyContent:
                    'space-between',
                  alignItems:
                    'center',
                  flexWrap:
                    'wrap',
                  gap:
                    1,
                }}
              >
                <Typography
                  variant="subtitle2"
                  sx={{
                    fontWeight:
                      800,
                  }}
                >
                  Filters
                </Typography>

                <Button
                  size="small"
                  variant="text"
                  disabled={
                    activeFilterCount ===
                    0
                  }
                  onClick={() =>
                    updateFilters(
                      createEmptyRequirementFilters(),
                    )
                  }
                  sx={{
                    textTransform:
                      'none',
                  }}
                >
                  Clear All
                </Button>
              </Stack>

              <Box>
                <Typography
                  variant="caption"
                  color="text.secondary"
                  sx={{
                    display:
                      'block',
                    mb:
                      0.75,
                    fontWeight:
                      700,
                  }}
                >
                  Status
                </Typography>

                <Stack
                  direction="row"
                  spacing={0.75}
                  sx={{
                    flexWrap:
                      'wrap',
                    gap:
                      0.75,
                  }}
                >
                  {statusOptions.map(
                    ([
                      value,
                      label,
                    ]) => (
                      <Chip
                        key={
                          value
                        }
                        label={
                          label
                        }
                        size="small"
                        clickable
                        variant={
                          filters
                            .statuses
                            .includes(
                              value,
                            )
                            ? 'filled'
                            : 'outlined'
                        }
                        color={
                          filters
                            .statuses
                            .includes(
                              value,
                            )
                            ? 'primary'
                            : 'default'
                        }
                        onClick={() =>
                          updateFilters({
                            ...filters,
                            statuses:
                              toggleFilterArray(
                                filters.statuses,
                                value,
                              ),
                          })
                        }
                      />
                    ),
                  )}
                </Stack>
              </Box>

              {level ===
              'domains' ? (
                <>
                  {workflowValues.length >
                  0 ? (
                    <Box>
                      <Typography
                        variant="caption"
                        color="text.secondary"
                        sx={{
                          display:
                            'block',
                          mb:
                            0.75,
                          fontWeight:
                            700,
                        }}
                      >
                        Workflow State
                      </Typography>

                      <Stack
                        direction="row"
                        spacing={0.75}
                        sx={{
                          flexWrap:
                            'wrap',
                          gap:
                            0.75,
                        }}
                      >
                        {workflowValues.map(
                          value => (
                            <Chip
                              key={
                                value
                              }
                              label={
                                humanizeFilterValue(
                                  value,
                                )
                              }
                              size="small"
                              clickable
                              variant={
                                filters
                                  .workflowStates
                                  .includes(
                                    value,
                                  )
                                  ? 'filled'
                                  : 'outlined'
                              }
                              color={
                                filters
                                  .workflowStates
                                  .includes(
                                    value,
                                  )
                                  ? 'primary'
                                  : 'default'
                              }
                              onClick={() =>
                                updateFilters({
                                  ...filters,
                                  workflowStates:
                                    toggleFilterArray(
                                      filters.workflowStates,
                                      value,
                                    ),
                                })
                              }
                            />
                          ),
                        )}
                      </Stack>
                    </Box>
                  ) : null}

                  <Stack
                    direction={{
                      xs:
                        'column',
                      sm:
                        'row',
                    }}
                    spacing={1}
                  >
                    <TextField
                      size="small"
                      type="number"
                      label="Progress Min %"
                      value={
                        filters
                          .progressMinimum ??
                        ''
                      }
                      onChange={
                        event =>
                          updateFilters({
                            ...filters,
                            progressMinimum:
                              normalizedPercent(
                                event
                                  .target
                                  .value,
                              ),
                          })
                      }
                      slotProps={{
                        htmlInput: {
                          min:
                            0,
                          max:
                            100,
                        },
                      }}
                    />

                    <TextField
                      size="small"
                      type="number"
                      label="Progress Max %"
                      value={
                        filters
                          .progressMaximum ??
                        ''
                      }
                      onChange={
                        event =>
                          updateFilters({
                            ...filters,
                            progressMaximum:
                              normalizedPercent(
                                event
                                  .target
                                  .value,
                              ),
                          })
                      }
                      slotProps={{
                        htmlInput: {
                          min:
                            0,
                          max:
                            100,
                        },
                      }}
                    />

                    <Chip
                      label="Needs Evidence"
                      clickable
                      variant={
                        filters
                          .needsEvidence ===
                        true
                          ? 'filled'
                          : 'outlined'
                      }
                      color={
                        filters
                          .needsEvidence ===
                        true
                          ? 'primary'
                          : 'default'
                      }
                      onClick={() =>
                        updateFilters({
                          ...filters,
                          needsEvidence:
                            filters
                              .needsEvidence ===
                            true
                              ? null
                              : true,
                        })
                      }
                    />
                  </Stack>
                </>
              ) : null}

              {level ===
              'controls' ? (
                <>
                  <Stack
                    direction={{
                      xs:
                        'column',
                      sm:
                        'row',
                    }}
                    spacing={1}
                  >
                    <TextField
                      size="small"
                      type="number"
                      label="Progress Min %"
                      value={
                        filters
                          .progressMinimum ??
                        ''
                      }
                      onChange={
                        event =>
                          updateFilters({
                            ...filters,
                            progressMinimum:
                              normalizedPercent(
                                event
                                  .target
                                  .value,
                              ),
                          })
                      }
                      slotProps={{
                        htmlInput: {
                          min:
                            0,
                          max:
                            100,
                        },
                      }}
                    />

                    <TextField
                      size="small"
                      type="number"
                      label="Progress Max %"
                      value={
                        filters
                          .progressMaximum ??
                        ''
                      }
                      onChange={
                        event =>
                          updateFilters({
                            ...filters,
                            progressMaximum:
                              normalizedPercent(
                                event
                                  .target
                                  .value,
                              ),
                          })
                      }
                      slotProps={{
                        htmlInput: {
                          min:
                            0,
                          max:
                            100,
                        },
                      }}
                    />
                  </Stack>

                  <Box>
                    <Typography
                      variant="caption"
                      color="text.secondary"
                      sx={{
                        display:
                          'block',
                        mb:
                          0.75,
                        fontWeight:
                          700,
                      }}
                    >
                      Objective Completion
                    </Typography>

                    <Stack
                      direction="row"
                      spacing={0.75}
                    >
                      {([
                        [
                          'complete',
                          'Complete',
                        ],
                        [
                          'incomplete',
                          'Incomplete',
                        ],
                      ] as const).map(
                        ([
                          value,
                          label,
                        ]) => (
                          <Chip
                            key={
                              value
                            }
                            label={
                              label
                            }
                            size="small"
                            clickable
                            variant={
                              filters
                                .objectiveCompletion
                                .includes(
                                  value,
                                )
                                ? 'filled'
                                : 'outlined'
                            }
                            color={
                              filters
                                .objectiveCompletion
                                .includes(
                                  value,
                                )
                                ? 'primary'
                                : 'default'
                            }
                            onClick={() =>
                              updateFilters({
                                ...filters,
                                objectiveCompletion:
                                  toggleFilterArray(
                                    filters.objectiveCompletion,
                                    value,
                                  ),
                              })
                            }
                          />
                        ),
                      )}
                    </Stack>
                  </Box>
                </>
              ) : null}

              {level !==
              'domains' ? (
                <Box>
                  <Typography
                    variant="caption"
                    color="text.secondary"
                    sx={{
                      display:
                        'block',
                      mb:
                        0.75,
                      fontWeight:
                        700,
                    }}
                  >
                    Evidence State
                  </Typography>

                  <Stack
                    direction="row"
                    spacing={0.75}
                    sx={{
                      flexWrap:
                        'wrap',
                      gap:
                        0.75,
                    }}
                  >
                    {([
                      [
                        'complete',
                        'Complete',
                      ],
                      [
                        'partial',
                        'Partial',
                      ],
                      [
                        'missing',
                        'Missing',
                      ],
                      [
                        'not-required',
                        'Not Required',
                      ],
                    ] as const).map(
                      ([
                        value,
                        label,
                      ]) => (
                        <Chip
                          key={
                            value
                          }
                          label={
                            label
                          }
                          size="small"
                          clickable
                          variant={
                            filters
                              .evidenceStates
                              .includes(
                                value,
                              )
                              ? 'filled'
                              : 'outlined'
                          }
                          color={
                            filters
                              .evidenceStates
                              .includes(
                                value,
                              )
                              ? 'primary'
                              : 'default'
                          }
                          onClick={() =>
                            updateFilters({
                              ...filters,
                              evidenceStates:
                                toggleFilterArray(
                                  filters.evidenceStates,
                                  value,
                                ),
                            })
                          }
                        />
                      ),
                    )}
                  </Stack>
                </Box>
              ) : null}

              <Box>
                <Typography
                  variant="caption"
                  color="text.secondary"
                  sx={{
                    display:
                      'block',
                    mb:
                      0.75,
                    fontWeight:
                      700,
                  }}
                >
                  Trending Determination
                </Typography>

                <Stack
                  direction="row"
                  spacing={0.75}
                  sx={{
                    flexWrap:
                      'wrap',
                    gap:
                      0.75,
                  }}
                >
                  {trendingOptions.map(
                    ([
                      value,
                      label,
                    ]) => (
                      <Chip
                        key={
                          value
                        }
                        label={
                          label
                        }
                        size="small"
                        clickable
                        variant={
                          filters
                            .trendingDeterminations
                            .includes(
                              value,
                            )
                            ? 'filled'
                            : 'outlined'
                        }
                        color={
                          filters
                            .trendingDeterminations
                            .includes(
                              value,
                            )
                            ? 'primary'
                            : 'default'
                        }
                        onClick={() =>
                          updateFilters({
                            ...filters,
                            trendingDeterminations:
                              toggleFilterArray(
                                filters
                                  .trendingDeterminations,
                                value,
                              ),
                          })
                        }
                      />
                    ),
                  )}
                </Stack>
              </Box>

              {level ===
              'objectives' ? (
                <>
                  <Box>
                    <Typography
                      variant="caption"
                      color="text.secondary"
                      sx={{
                        display:
                          'block',
                        mb:
                          0.75,
                        fontWeight:
                          700,
                      }}
                    >
                      Final Determination
                    </Typography>

                    <Stack
                      direction="row"
                      spacing={0.75}
                      sx={{
                        flexWrap:
                          'wrap',
                        gap:
                          0.75,
                      }}
                    >
                      {finalDeterminationValues.map(
                        value => (
                          <Chip
                            key={
                              value
                            }
                            label={
                              humanizeFilterValue(
                                value,
                              )
                            }
                            size="small"
                            clickable
                            variant={
                              filters
                                .finalDeterminations
                                .includes(
                                  value,
                                )
                                ? 'filled'
                                : 'outlined'
                            }
                            color={
                              filters
                                .finalDeterminations
                                .includes(
                                  value,
                                )
                                ? 'primary'
                                : 'default'
                            }
                            onClick={() =>
                              updateFilters({
                                ...filters,
                                finalDeterminations:
                                  toggleFilterArray(
                                    filters.finalDeterminations,
                                    value,
                                  ),
                              })
                            }
                          />
                        ),
                      )}
                    </Stack>
                  </Box>

                  {assessorValues.length >
                  0 ? (
                    <Box>
                      <Typography
                        variant="caption"
                        color="text.secondary"
                        sx={{
                          display:
                            'block',
                          mb:
                            0.75,
                          fontWeight:
                            700,
                        }}
                      >
                        Assigned Assessor
                      </Typography>

                      <Stack
                        direction="row"
                        spacing={0.75}
                        sx={{
                          flexWrap:
                            'wrap',
                          gap:
                            0.75,
                        }}
                      >
                        {assessorValues.map(
                          value => (
                            <Chip
                              key={
                                value
                              }
                              label={
                                 assessorLabelsByUserId.get(
                                   value,
                                 ) ??
                                 `Assessor …${value.slice(-8)}`
                               }
                              size="small"
                              clickable
                              variant={
                                filters
                                  .assignedAssessorUserIds
                                  .includes(
                                    value,
                                  )
                                  ? 'filled'
                                  : 'outlined'
                              }
                              color={
                                filters
                                  .assignedAssessorUserIds
                                  .includes(
                                    value,
                                  )
                                  ? 'primary'
                                  : 'default'
                              }
                              onClick={() =>
                                updateFilters({
                                  ...filters,
                                  assignedAssessorUserIds:
                                    toggleFilterArray(
                                      filters.assignedAssessorUserIds,
                                      value,
                                    ),
                                })
                              }
                            />
                          ),
                        )}
                      </Stack>
                    </Box>
                  ) : null}

                  {methodValues.length >
                  0 ? (
                    <Box>
                      <Typography
                        variant="caption"
                        color="text.secondary"
                        sx={{
                          display:
                            'block',
                          mb:
                            0.75,
                          fontWeight:
                            700,
                        }}
                      >
                        Assessment Method
                      </Typography>

                      <Stack
                        direction="row"
                        spacing={0.75}
                        sx={{
                          flexWrap:
                            'wrap',
                          gap:
                            0.75,
                        }}
                      >
                        {methodValues.map(
                          value => (
                            <Chip
                              key={
                                value
                              }
                              label={
                                value
                              }
                              size="small"
                              clickable
                              variant={
                                filters
                                  .assessmentMethods
                                  .includes(
                                    value,
                                  )
                                  ? 'filled'
                                  : 'outlined'
                              }
                              color={
                                filters
                                  .assessmentMethods
                                  .includes(
                                    value,
                                  )
                                  ? 'primary'
                                  : 'default'
                              }
                              onClick={() =>
                                updateFilters({
                                  ...filters,
                                  assessmentMethods:
                                    toggleFilterArray(
                                      filters.assessmentMethods,
                                      value,
                                    ),
                                })
                              }
                            />
                          ),
                        )}
                      </Stack>
                    </Box>
                  ) : null}

                  <Stack
                    direction="row"
                    spacing={1}
                    sx={{
                      flexWrap:
                        'wrap',
                      gap:
                        1,
                    }}
                  >
                    <Chip
                      label="Has Findings"
                      clickable
                      variant={
                        filters.findings ===
                        'has'
                          ? 'filled'
                          : 'outlined'
                      }
                      color={
                        filters.findings ===
                        'has'
                          ? 'primary'
                          : 'default'
                      }
                      onClick={() =>
                        updateFilters({
                          ...filters,
                          findings:
                            filters.findings ===
                            'has'
                              ? null
                              : 'has',
                        })
                      }
                    />

                    <Chip
                      label="No Findings"
                      clickable
                      variant={
                        filters.findings ===
                        'none'
                          ? 'filled'
                          : 'outlined'
                      }
                      color={
                        filters.findings ===
                        'none'
                          ? 'primary'
                          : 'default'
                      }
                      onClick={() =>
                        updateFilters({
                          ...filters,
                          findings:
                            filters.findings ===
                            'none'
                              ? null
                              : 'none',
                        })
                      }
                    />

                    <Chip
                      label="Has Linked Work"
                      clickable
                      variant={
                        filters.tasks ===
                        'has'
                          ? 'filled'
                          : 'outlined'
                      }
                      color={
                        filters.tasks ===
                        'has'
                          ? 'primary'
                          : 'default'
                      }
                      onClick={() =>
                        updateFilters({
                          ...filters,
                          tasks:
                            filters.tasks ===
                            'has'
                              ? null
                              : 'has',
                        })
                      }
                    />

                    <Chip
                      label="No Linked Work"
                      clickable
                      variant={
                        filters.tasks ===
                        'none'
                          ? 'filled'
                          : 'outlined'
                      }
                      color={
                        filters.tasks ===
                        'none'
                          ? 'primary'
                          : 'default'
                      }
                      onClick={() =>
                        updateFilters({
                          ...filters,
                          tasks:
                            filters.tasks ===
                            'none'
                              ? null
                              : 'none',
                        })
                      }
                    />
                  </Stack>
                </>
              ) : null}

              {level !==
              'domains' ? (
                <TextField
                  select
                  size="small"
                  label="Last Updated"
                  value={
                    filters
                      .updatedWithinDays ??
                    ''
                  }
                  onChange={
                    event =>
                      updateFilters({
                        ...filters,
                        updatedWithinDays:
                          event
                            .target
                            .value ===
                          ''
                            ? null
                            : Number(
                                event
                                  .target
                                  .value,
                              ),
                      })
                  }
                  sx={{
                    width:
                      180,
                  }}
                >
                  <option
                    value=""
                  >
                    Any time
                  </option>

                  <option
                    value="7"
                  >
                    Last 7 days
                  </option>

                  <option
                    value="30"
                  >
                    Last 30 days
                  </option>

                  <option
                    value="90"
                  >
                    Last 90 days
                  </option>
                </TextField>
              ) : null}
            </Stack>
          </>
        ) : null}
      </Stack>
    </Paper>
  )
}

function RequirementCard({
  item,
  hierarchy,
  level,
  size,
  onSelect,
}: {
  item:
    AssessmentRequirementHierarchyItem
  hierarchy:
    AssessmentRequirementHierarchy
  level:
    ListLevel
  size:
    AssessmentRequirementCardSize
  onSelect:
    () => void
}) {
  const {
    node,
    rollup,
  } =
    item

  const record =
    buildRequirementFilterRecord(
      hierarchy,
      item,
      level,
    )

  const identifier =
    requirementIdentifier(
      node,
      level,
    )

  const title =
    requirementDisplayTitle(
      node,
      level,
    )

  return (
    <ButtonBase
      onClick={
        onSelect
      }
      aria-label={
        `Open ${identifier} ${title}`
      }
      sx={{
        width:
          '100%',
        display:
          'block',
        textAlign:
          'left',
        border:
          '1px solid',
        borderColor:
          'divider',
        borderRadius:
          2,
        bgcolor:
          'background.paper',
        p:
          size ===
            'small'
            ? 1.25
            : size ===
                'medium'
              ? 1.75
              : 2,
        transition:
          'border-color 150ms ease, box-shadow 150ms ease, transform 150ms ease',
        '&:hover, &:focus-visible': {
          borderColor:
            'primary.main',
          boxShadow:
            2,
          transform:
            'translateY(-1px)',
        },
      }}
    >
      <Stack
        spacing={
          size ===
          'small'
            ? 0.85
            : 1.35
        }
      >
        <Stack
          direction="row"
          spacing={1.5}
          sx={{
            justifyContent:
              'space-between',
            alignItems:
              'flex-start',
          }}
        >
          <Box
            sx={{
              minWidth:
                0,
            }}
          >
            <Typography
              variant="caption"
              color="text.secondary"
              sx={{
                display:
                  'block',
                fontWeight:
                  800,
                mb:
                  0.35,
              }}
            >
              {identifier}
            </Typography>

            <Typography
              variant={
                size ===
                  'large'
                  ? 'h6'
                  : 'subtitle2'
              }
              sx={{
                fontWeight:
                  800,
              }}
            >
              {title}
            </Typography>
          </Box>

          <StatusChip
            status={
              rollup
                .primaryStatus
            }
          />
        </Stack>

        {size !==
        'small' ? (
          <Stack
            direction="row"
            spacing={2}
            sx={{
              flexWrap:
                'wrap',
              rowGap:
                0.75,
            }}
          >
            {level ===
            'domains' ? (
              <Typography
                variant="caption"
                color="text.secondary"
              >
                {rollup.controlCount} Controls
              </Typography>
            ) : null}

            {level !==
            'objectives' ? (
              <Typography
                variant="caption"
                color="text.secondary"
              >
                {rollup.objectiveCount} Objectives
              </Typography>
            ) : null}

            <Typography
              variant="caption"
              color="text.secondary"
            >
              Evidence {formatEvidenceCount(
                rollup.collectedEvidenceCount,
                rollup.evidenceRequirementCount,
              )}
            </Typography>

            <Typography
              variant="caption"
              color="text.secondary"
            >
              {rollup.findingCount} Findings
            </Typography>

            <Typography
              variant="caption"
              color="text.secondary"
            >
              Updated {formatRequirementDate(
                record.updatedAtUtc,
              )}
            </Typography>
          </Stack>
        ) : null}

        <Box>
          <Stack
            direction="row"
            spacing={1}
            sx={{
              justifyContent:
                'space-between',
              mb:
                0.5,
            }}
          >
            <Typography
              variant="caption"
              color="text.secondary"
            >
              Progress
            </Typography>

            <Typography
              variant="caption"
              sx={{
                fontWeight:
                  750,
              }}
            >
              {rollup.progressPercent}%
            </Typography>
          </Stack>

          <LinearProgress
            variant="determinate"
            value={
              rollup.progressPercent
            }
            sx={{
              height:
                5,
              borderRadius:
                999,
            }}
          />
        </Box>

        {size ===
        'large' ? (
          <Box
            sx={{
              display:
                'grid',
              gridTemplateColumns: {
                xs:
                  'repeat(2, minmax(0, 1fr))',
                md:
                  'repeat(4, minmax(0, 1fr))',
              },
              gap:
                1,
            }}
          >
            <MetricCard
              label="Needs Evidence"
              value={
                rollup.statuses
                  .needsEvidence
              }
            />

            <MetricCard
              label="Trending Met"
              value={
                rollup.statuses
                  .trendingMet +
                rollup.statuses
                  .met
              }
            />

            <MetricCard
              label="Trending Not Met"
              value={
                rollup.statuses
                  .trendingNotMet +
                rollup.statuses
                  .notMet
              }
            />

            <MetricCard
              label="Tasks"
              value={
                rollup.workItemCount
              }
            />
          </Box>
        ) : null}
      </Stack>
    </ButtonBase>
  )
}

function RequirementCards({
  items,
  hierarchy,
  level,
  size,
  onSelect,
}: {
  items:
    AssessmentRequirementHierarchyItem[]
  hierarchy:
    AssessmentRequirementHierarchy
  level:
    ListLevel
  size:
    AssessmentRequirementCardSize
  onSelect:
    (
      node:
        AssessmentExecutionNode,
    ) => void
}) {
  const minimumWidth =
    size ===
      'small'
      ? '215px'
      : size ===
          'medium'
        ? '300px'
        : '100%'

  return (
    <Box
      sx={{
        display:
          'grid',
        gridTemplateColumns:
          size ===
          'large'
            ? 'minmax(0, 1fr)'
            : `repeat(auto-fit, minmax(min(100%, ${minimumWidth}), 1fr))`,
        gap:
          1.25,
      }}
    >
      {items.map(
        item => (
          <RequirementCard
            key={
              item
                .node
                .assessmentFrameworkNodeId
            }
            item={
              item
            }
            hierarchy={
              hierarchy
            }
            level={
              level
            }
            size={
              size
            }
            onSelect={() =>
              onSelect(
                item.node,
              )
            }
          />
        ),
      )}
    </Box>
  )
}

function RequirementTableView({
  items,
  hierarchy,
  level,
  onSelect,
}: {
  items:
    AssessmentRequirementHierarchyItem[]
  hierarchy:
    AssessmentRequirementHierarchy
  level:
    ListLevel
  onSelect:
    (
      node:
        AssessmentExecutionNode,
    ) => void
}) {
  return (
    <TableContainer
      component={
        Paper
      }
      variant="outlined"
    >
      <Table
        size="small"
        aria-label={
          `${level} table`
        }
      >
        <TableHead>
          {level ===
          'domains' ? (
            <TableRow>
              <TableCell>
                Domain ID
              </TableCell>
              <TableCell>
                Domain Name
              </TableCell>
              <TableCell
                align="right"
              >
                Controls
              </TableCell>
              <TableCell
                align="right"
              >
                Objectives
              </TableCell>
              <TableCell>
                Status
              </TableCell>
              <TableCell
                align="right"
              >
                Progress
              </TableCell>
              <TableCell>
                Evidence
              </TableCell>
              <TableCell>
                Last Updated
              </TableCell>
              <TableCell
                align="right"
              >
                Actions
              </TableCell>
            </TableRow>
          ) : level ===
            'controls' ? (
            <TableRow>
              <TableCell>
                Control ID
              </TableCell>
              <TableCell>
                Control Name
              </TableCell>
              <TableCell
                align="right"
              >
                Objectives
              </TableCell>
              <TableCell>
                Status
              </TableCell>
              <TableCell
                align="right"
              >
                Progress
              </TableCell>
              <TableCell>
                Last Updated
              </TableCell>
              <TableCell
                align="right"
              >
                Actions
              </TableCell>
            </TableRow>
          ) : (
            <TableRow>
              <TableCell>
                Objective
              </TableCell>
              <TableCell>
                Objective Statement
              </TableCell>
              <TableCell>
                Status
              </TableCell>
              <TableCell>
                Trending Determination
              </TableCell>
              <TableCell>
                Evidence
              </TableCell>
              <TableCell>
                Last Updated
              </TableCell>
              <TableCell
                align="right"
              >
                Actions
              </TableCell>
            </TableRow>
          )}
        </TableHead>

        <TableBody>
          {items.map(
            item => {
              const record =
                buildRequirementFilterRecord(
                  hierarchy,
                  item,
                  level,
                )

              const identifier =
                requirementIdentifier(
                  item.node,
                  level,
                )

              const title =
                requirementDisplayTitle(
                  item.node,
                  level,
                )

              return (
                <TableRow
                  key={
                    item
                      .node
                      .assessmentFrameworkNodeId
                  }
                  hover
                  tabIndex={
                    0
                  }
                  role="button"
                  onClick={() =>
                    onSelect(
                      item.node,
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

                        onSelect(
                          item.node,
                        )
                      }
                    }
                  }
                  sx={{
                    cursor:
                      'pointer',
                    '&:focus-visible': {
                      outline:
                        '2px solid',
                      outlineColor:
                        'primary.main',
                      outlineOffset:
                        -2,
                    },
                  }}
                >
                  {level ===
                  'domains' ? (
                    <>
                      <TableCell>
                        <Typography
                          variant="body2"
                          sx={{
                            fontWeight:
                              750,
                          }}
                        >
                          {identifier}
                        </Typography>
                      </TableCell>

                      <TableCell>
                        {title}
                      </TableCell>

                      <TableCell
                        align="right"
                      >
                        {item.rollup.controlCount}
                      </TableCell>

                      <TableCell
                        align="right"
                      >
                        {item.rollup.objectiveCount}
                      </TableCell>

                      <TableCell>
                        <StatusChip
                          status={
                            item
                              .rollup
                              .primaryStatus
                          }
                        />
                      </TableCell>

                      <TableCell
                        align="right"
                      >
                        {item.rollup.progressPercent}%
                      </TableCell>

                      <TableCell>
                        {formatEvidenceCount(
                          item.rollup.collectedEvidenceCount,
                          item.rollup.evidenceRequirementCount,
                        )}
                      </TableCell>

                      <TableCell>
                        {formatRequirementDate(
                          record.updatedAtUtc,
                        )}
                      </TableCell>
                    </>
                  ) : level ===
                    'controls' ? (
                    <>
                      <TableCell>
                        <Typography
                          variant="body2"
                          sx={{
                            fontWeight:
                              750,
                          }}
                        >
                          {identifier}
                        </Typography>
                      </TableCell>

                      <TableCell>
                        {title}
                      </TableCell>

                      <TableCell
                        align="right"
                      >
                        {item.rollup.objectiveCount}
                      </TableCell>

                      <TableCell>
                        <StatusChip
                          status={
                            item
                              .rollup
                              .primaryStatus
                          }
                        />
                      </TableCell>

                      <TableCell
                        align="right"
                      >
                        {item.rollup.progressPercent}%
                      </TableCell>

                      <TableCell>
                        {formatRequirementDate(
                          record.updatedAtUtc,
                        )}
                      </TableCell>
                    </>
                  ) : (
                    <>
                      <TableCell>
                        <Typography
                          variant="body2"
                          sx={{
                            fontWeight:
                              800,
                          }}
                        >
                          {identifier}
                        </Typography>
                      </TableCell>

                      <TableCell>
                        {title}
                      </TableCell>

                      <TableCell>
                        <StatusChip
                          status={
                            item
                              .rollup
                              .primaryStatus
                          }
                        />
                      </TableCell>

                      <TableCell>
                        {record.trendingDetermination
                          ? humanizeFilterValue(
                              record.trendingDetermination,
                            )
                          : '—'}
                      </TableCell>

                      <TableCell>
                        {formatEvidenceCount(
                          record.collectedEvidenceCount,
                          record.evidenceRequirementCount,
                        )}
                      </TableCell>

                      <TableCell>
                        {formatRequirementDate(
                          record.updatedAtUtc,
                        )}
                      </TableCell>
                    </>
                  )}

                  <TableCell
                    align="right"
                  >
                    <Button
                      size="small"
                      variant="text"
                      onClick={
                        event => {
                          event.stopPropagation()

                          onSelect(
                            item.node,
                          )
                        }
                      }
                      sx={{
                        textTransform:
                          'none',
                      }}
                    >
                      View
                    </Button>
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

function EmptyRequirementState({
  label,
}: {
  label:
    string
}) {
  return (
    <Paper
      variant="outlined"
      sx={{
        p:
          4,
        textAlign:
          'center',
      }}
    >
      <Typography
        variant="subtitle1"
        sx={{
          fontWeight:
            750,
        }}
      >
        No {label} match this view
      </Typography>

      <Typography
        variant="body2"
        color="text.secondary"
        sx={{
          mt:
            0.5,
        }}
      >
        Adjust the search or filter to show additional results.
      </Typography>
    </Paper>
  )
}


function ObjectiveContent({
  organizationId,
  assessmentId,
  frameworkSource,
  node,
  hierarchy,
  onSelectObjective,
}: {
  organizationId:
    string

  assessmentId:
    string

  frameworkSource:
    string

  node:
    AssessmentExecutionNode

  hierarchy:
    AssessmentRequirementHierarchy

  onSelectObjective:
    (
      objective:
        AssessmentExecutionNode,
    ) => void
}) {
  const controlId =
    hierarchy
      .controlByObjectiveId
      .get(
        node.assessmentFrameworkNodeId,
      ) ??
    null

  const controlNode =
    controlId
      ? hierarchy
          .nodeById
          .get(
            controlId,
          ) ??
        null
      : null

  const domainId =
    controlId
      ? hierarchy
          .domainByControlId
          .get(
            controlId,
          ) ??
        null
      : null

  const domainNode =
    domainId
      ? hierarchy
          .nodeById
          .get(
            domainId,
          ) ??
        null
      : null

  const siblingObjectives =
    controlId
      ? hierarchy
          .objectivesByControlId
          .get(
            controlId,
          ) ??
        []
      : []

  return (
    <Box
      data-testid="assessment-objective-content"
    >
      <AssessmentObjectiveWorkspace
        key={`${organizationId}:${assessmentId}:${node.assessmentFrameworkNodeId}`}
        organizationId={
          organizationId
        }
        assessmentId={
          assessmentId
        }
        frameworkSource={
          frameworkSource
        }
        node={
          node
        }
        domainNode={
          domainNode
        }
        controlNode={
          controlNode
        }
        siblingObjectives={
          siblingObjectives
        }
        onSelectObjective={
          onSelectObjective
        }
      />
    </Box>
  )
}

export default function AssessmentRequirementsWorkspace({
  execution,
  organizationId,
  assessmentId,
}: Props) {
  const {
    setSection,
  } =
    useAssessmentWorkspace()

  const hierarchy =
    useMemo(
      () =>
        buildAssessmentRequirementHierarchy(
          execution.nodes,
        ),
      [
        execution.nodes,
      ],
    )

  const [
    selection,
    setSelection,
  ] =
    useState<
      AssessmentRequirementSelection
    >(
      () =>
        selectionFromUrl(
          hierarchy,
        ),
    )

  const [
    preferences,
    setPreferences,
  ] =
    useState<
      PresentationPreferences
    >(
      loadPreferences,
    )

  const [
    initialWorkspaceState,
  ] =
    useState(
      () =>
        loadAssessmentRequirementWorkspaceState(
          window.localStorage.getItem(
            assessmentRequirementWorkspaceStatePreferenceKey,
          ),
        ),
    )
  const [
    searches,
    setSearches,
  ] =
    useState<
      Record<
        ListLevel,
        string
      >
    >(
      initialWorkspaceState.searches,
    )
  const [
    filters,
    setFilters,
  ] =
    useState<
      Record<
        ListLevel,
        AssessmentRequirementFilterState
      >
    >(
      initialWorkspaceState.filters,
    )
  const [
    savedViews,
    setSavedViews,
  ] =
    useState<
      Record<
        ListLevel,
        string
      >
    >(
      initialWorkspaceState.savedViews,
    )
  const [
    sorts,
    setSorts,
  ] =
    useState<
      Record<
        ListLevel,
        AssessmentRequirementSort
      >
    >(
      initialWorkspaceState.sorts,
    )
  const [
    pageSizes,
    setPageSizes,
  ] =
    useState<
      Record<
        ListLevel,
        number
      >
    >(
      initialWorkspaceState.pageSizes,
    )

  const [
    pages,
    setPages,
  ] =
    useState<
      Record<
        ListLevel,
        number
      >
    >({
      domains:
        1,
      controls:
        1,
      objectives:
        1,
    })
  const [
    assessorDirectory,
    setAssessorDirectory,
  ] =
    useState<{
      contextKey:
        string

      assessors:
        AssessmentAssessor[]
    } | null>(
      null,
    )

  const assessorContextKey =
    `${organizationId}:${assessmentId}`

  const assessorLabelsByUserId =
    useMemo(
      () => {
        const configuredAssessors =
          assessorDirectory
            ?.contextKey ===
          `${organizationId}:${assessmentId}`
            ? assessorDirectory.assessors
            : []

        return new Map(
          configuredAssessors.map(
            assessor => [
              assessor.userId,
              assessor.displayName,
            ],
          ),
        )
      },
      [
        assessmentId,
        assessorDirectory,
        organizationId,
      ],
    )

  const compactNavigator =
    useMediaQuery(
      '(max-width:980px)',
    )

  useEffect(
    () => {
      let active =
        true

      const contextKey =
        assessorContextKey

      const timer =
        window.setTimeout(
          () => {
            void getAssessmentConfiguration(
              organizationId,
              assessmentId,
            )
              .then(
                configuration => {
                  if (!active) {
                    return
                  }

                  setAssessorDirectory({
                    contextKey,
                    assessors:
                      configuration.assessors,
                  })
                },
              )
              .catch(
                () => {
                  if (!active) {
                    return
                  }

                  setAssessorDirectory({
                    contextKey,
                    assessors:
                      [],
                  })
                },
              )
          },
          0,
        )

      return () => {
        active =
          false

        window.clearTimeout(
          timer,
        )
      }
    },
    [
      assessmentId,
      assessorContextKey,
      organizationId,
    ],
  )
  useEffect(
    () => {
      window.localStorage.setItem(
        preferenceKey,
        JSON.stringify(
          preferences,
        ),
      )
    },
    [
      preferences,
    ],
  )

  useEffect(
    () => {
      window.localStorage.setItem(
        assessmentRequirementWorkspaceStatePreferenceKey,
        serializeAssessmentRequirementWorkspaceState({
          searches,
          filters,
          savedViews,
          sorts,
          pageSizes,
        }),
      )
    },
    [
      filters,
      pageSizes,
      savedViews,
      searches,
      sorts,
    ],
  )
  useEffect(
    () => {
      const handlePopState =
        () => {
          setSelection(
            selectionFromUrl(
              hierarchy,
            ),
          )
        }

      window.addEventListener(
        'popstate',
        handlePopState,
      )

      return () =>
        window.removeEventListener(
          'popstate',
          handlePopState,
        )
    },
    [
      hierarchy,
    ],
  )

  const level =
    resolveAssessmentRequirementLevel(
      selection,
    )

  const activeDomain =
    selection.domainId
      ? hierarchy
          .nodeById
          .get(
            selection.domainId,
          ) ??
        null
      : null

  const activeControl =
    selection.controlId
      ? hierarchy
          .nodeById
          .get(
            selection.controlId,
          ) ??
        null
      : null

  const activeObjective =
    selection.objectiveId
      ? hierarchy
          .nodeById
          .get(
            selection.objectiveId,
          ) ??
        null
      : null

  const navigate =
    (
      next:
        AssessmentRequirementSelection,
    ) => {
      const normalized =
        normalizeAssessmentRequirementSelection(
          hierarchy,
          next,
        )

      setSelection(
        normalized,
      )

      writeSelectionToUrl(
        normalized,
      )
    }

  const openDomain =
    (
      domain:
        AssessmentExecutionNode,
    ) =>
      navigate({
        domainId:
          domain
            .assessmentFrameworkNodeId,
        controlId:
          null,
        objectiveId:
          null,
      })

  const openControl =
    (
      control:
        AssessmentExecutionNode,
    ) =>
      navigate({
        domainId:
          hierarchy
            .domainByControlId
            .get(
              control
                .assessmentFrameworkNodeId,
            ) ??
          selection.domainId,
        controlId:
          control
            .assessmentFrameworkNodeId,
        objectiveId:
          null,
      })

  const openObjective =
    (
      objective:
        AssessmentExecutionNode,
    ) => {
      const controlId =
        hierarchy
          .controlByObjectiveId
          .get(
            objective
              .assessmentFrameworkNodeId,
          ) ??
        selection.controlId

      navigate({
        domainId:
          controlId
            ? hierarchy
                .domainByControlId
                .get(
                  controlId,
                ) ??
              selection.domainId
            : selection.domainId,
        controlId,
        objectiveId:
          objective
            .assessmentFrameworkNodeId,
      })
    }

  const listLevel =
    level ===
      'objective'
      ? null
      : level

  const rawNodes =
    useMemo(
      () =>
        listLevel ===
          'domains'
          ? hierarchy.domains
          : listLevel ===
              'controls'
            ? (
                selection.domainId
                  ? hierarchy
                      .controlsByDomainId
                      .get(
                        selection.domainId,
                      ) ?? []
                  : []
              )
            : listLevel ===
                'objectives'
              ? (
                  selection.controlId
                    ? hierarchy
                        .objectivesByControlId
                        .get(
                          selection.controlId,
                        ) ?? []
                    : []
                )
              : [],
      [
        hierarchy,
        listLevel,
        selection.domainId,
        selection.controlId,
      ],
    )

  const availableItems =
    useMemo(
      () =>
        listLevel
          ? filterAndSortAssessmentRequirementItems(
              hierarchy,
              rawNodes,
              {
                search:
                  '',
                status:
                  'all',
                sort:
                  sorts[
                    listLevel
                  ],
              },
            )
          : [],
      [
        hierarchy,
        rawNodes,
        listLevel,
        sorts,
      ],
    )

  const availableFilterRecords =
    useMemo(
      () =>
        listLevel
          ? availableItems.map(
              item =>
                buildRequirementFilterRecord(
                  hierarchy,
                  item,
                  listLevel,
                ),
            )
          : [],
      [
        hierarchy,
        availableItems,
        listLevel,
      ],
    )

  const visibleItems =
    useMemo(
      () => {
        if (
          !listLevel
        ) {
          return []
        }

        const searchedAndSorted =
          filterAndSortAssessmentRequirementItems(
            hierarchy,
            rawNodes,
            {
              search:
                searches[
                  listLevel
                ],
              status:
                'all',
              sort:
                sorts[
                  listLevel
                ],
            },
          )

        const filteredRecords =
          applyAssessmentRequirementFilters(
            searchedAndSorted.map(
              item =>
                buildRequirementFilterRecord(
                  hierarchy,
                  item,
                  listLevel,
                ),
            ),
            filters[
              listLevel
            ],
          )

        const allowedIds =
          new Set(
            filteredRecords.map(
              record =>
                record.id,
            ),
          )

        return searchedAndSorted.filter(
          item =>
            allowedIds.has(
              item
                .node
                .assessmentFrameworkNodeId,
            ),
        )
      },
      [
        hierarchy,
        rawNodes,
        listLevel,
        searches,
        sorts,
        filters,
      ],
    )
  const pageSize =
    listLevel
      ? pageSizes[
          listLevel
        ]
      : 24

  const pageCount =
    listLevel
      ? assessmentRequirementPageCount(
          visibleItems.length,
          pageSize,
        )
      : 1

  const currentPage =
    listLevel
      ? clampAssessmentRequirementPage(
          pages[
            listLevel
          ],
          visibleItems.length,
          pageSize,
        )
      : 1

  const pagedItems =
    listLevel
      ? paginateAssessmentRequirementItems(
          visibleItems,
          currentPage,
          pageSize,
        )
      : []

  const pageRange =
    assessmentRequirementPageRange(
      visibleItems.length,
      currentPage,
      pageSize,
    )
  const handleListSelect =
    (
      node:
        AssessmentExecutionNode,
    ) => {
      if (
        listLevel ===
        'domains'
      ) {
        openDomain(
          node,
        )

        return
      }

      if (
        listLevel ===
        'controls'
      ) {
        openControl(
          node,
        )

        return
      }

      openObjective(
        node,
      )
    }

  const heading =
    level ===
      'domains'
      ? 'Assessment Requirement Domains'
      : level ===
          'controls'
        ? (
            activeDomain
              ? `${activeDomain.title} Controls`
              : 'Controls'
          )
        : level ===
            'objectives'
          ? (
              activeControl
                ? `${activeControl.code} Objectives`
                : 'Objectives'
            )
          : (
              activeObjective
                ? `${activeObjective.code} Objective`
                : 'Objective'
            )

  const description =
    level ===
      'domains'
      ? 'Select a Domain to review its Controls. Domains remain available as persistent hierarchy context after selection.'
      : level ===
          'controls'
        ? 'Select a Control to review its Objectives. Use the Domain navigator to switch laterally without navigating backward.'
        : level ===
            'objectives'
          ? 'Select an Objective to open its focused assessment content. Domain and Control context remain available.'
          : 'Work the selected Objective while retaining immediate access to its Domain, Control, and sibling Objectives.'

  const showNavigator =
    level !==
    'domains'

  return (
    <Stack
      spacing={2}
      data-testid="assessment-requirements-drilldown"
    >
      <Box>
        <Breadcrumbs
          aria-label="Assessment Requirements breadcrumb"
          sx={{
            mb:
              1,
          }}
        >
          <Button
            size="small"
            variant="text"
            onClick={() =>
              setSection(
                'overview',
              )
            }
            sx={{
              minWidth:
                0,
              px:
                0,
              textTransform:
                'none',
            }}
          >
            {execution.assessmentName}
          </Button>

          <Button
            size="small"
            variant="text"
            onClick={() =>
              navigate({
                domainId:
                  null,
                controlId:
                  null,
                objectiveId:
                  null,
              })
            }
            sx={{
              minWidth:
                0,
              px:
                0,
              textTransform:
                'none',
            }}
          >
            Requirements
          </Button>

          {activeDomain ? (
            <Button
              size="small"
              variant="text"
              onClick={() =>
                openDomain(
                  activeDomain,
                )
              }
              sx={{
                minWidth:
                  0,
                px:
                  0,
                textTransform:
                  'none',
              }}
            >
              {activeDomain.title}
            </Button>
          ) : null}

          {activeControl ? (
            <Button
              size="small"
              variant="text"
              onClick={() =>
                openControl(
                  activeControl,
                )
              }
              sx={{
                minWidth:
                  0,
                px:
                  0,
                textTransform:
                  'none',
              }}
            >
              {activeControl.code}
            </Button>
          ) : null}

          {activeObjective ? (
            <Typography
              variant="body2"
              color="text.primary"
              sx={{
                fontWeight:
                  750,
              }}
            >
              {activeObjective.code}
            </Typography>
          ) : null}
        </Breadcrumbs>

        <Typography
          variant="h5"
          sx={{
            fontWeight:
              850,
          }}
        >
          {heading}
        </Typography>

        {activeControl &&
        level !==
          'controls' ? (
          <Typography
            variant="subtitle1"
            sx={{
              fontWeight:
                700,
              mt:
                0.5,
            }}
          >
            {activeControl.title}
          </Typography>
        ) : null}

        <Typography
          variant="body2"
          color="text.secondary"
          sx={{
            mt:
              0.5,
          }}
        >
          {description}
        </Typography>
      </Box>

      {showNavigator &&
      compactNavigator ? (
        <RequirementContextNavigator
          hierarchy={
            hierarchy
          }
          selection={
            selection
          }
          horizontal
          onSelectDomain={
            openDomain
          }
          onSelectControl={
            openControl
          }
          onSelectObjective={
            openObjective
          }
        />
      ) : null}

      <Box
        sx={{
          display:
            'grid',
          gridTemplateColumns:
            showNavigator &&
            !compactNavigator
              ? '280px minmax(0, 1fr)'
              : 'minmax(0, 1fr)',
          gap:
            2,
          alignItems:
            'start',
        }}
      >
        {showNavigator &&
        !compactNavigator ? (
          <RequirementContextNavigator
            hierarchy={
              hierarchy
            }
            selection={
              selection
            }
            horizontal={
              false
            }
            onSelectDomain={
              openDomain
            }
            onSelectControl={
              openControl
            }
            onSelectObjective={
              openObjective
            }
          />
        ) : null}

        <Stack
          spacing={1.5}
          sx={{
            minWidth:
              0,
          }}
        >
          {listLevel ? (
            <>
              <RequirementToolbar
                level={
                  listLevel
                }
                search={
                  searches[
                    listLevel
                  ]
                }
                filters={
                  filters[
                    listLevel
                  ]
                }
                savedView={
                  savedViews[
                    listLevel
                  ]
                }
                sort={
                  sorts[
                    listLevel
                  ]
                }
                presentation={
                  preferences[
                    listLevel
                  ]
                }
                                 availableRecords={
                                   availableFilterRecords
                                 }
                                 assessorLabelsByUserId={
                                   assessorLabelsByUserId
                                 }
                                 onSearchChange={
                  value =>
                    setSearches(
                      current => ({
                        ...current,
                        [
                          listLevel
                        ]:
                          value,
                      }),
                    )
                }
                onFiltersChange={
                  value => {
                    setFilters(
                      current => ({
                        ...current,
                        [
                          listLevel
                        ]:
                          value,
                      }),
                    )

                    setSavedViews(
                      current => ({
                        ...current,
                        [
                          listLevel
                        ]:
                          'custom',
                      }),
                    )
                  }
                }
                onSavedViewChange={
                  value => {
                    setSavedViews(
                      current => ({
                        ...current,
                        [
                          listLevel
                        ]:
                          value,
                      }),
                    )

                    setFilters(
                      current => ({
                        ...current,
                        [
                          listLevel
                        ]:
                          savedViewFilters(
                            value,
                          ),
                      }),
                    )
                  }
                }
                onSortChange={
                  value =>
                    setSorts(
                      current => ({
                        ...current,
                        [
                          listLevel
                        ]:
                          value,
                      }),
                    )
                }
                onPresentationChange={
                  value =>
                    setPreferences(
                      current => ({
                        ...current,
                        [
                          listLevel
                        ]:
                          value,
                      }),
                    )
                }
              />

              <RequirementSummaryStrip
                level={
                  listLevel
                }
                items={
                  visibleItems
                }
              />

              {visibleItems.length ===
              0 ? (
                <EmptyRequirementState
                  label={
                    listLevel
                  }
                />
              ) : preferences[
                  listLevel
                ].view ===
                'table' ? (
                <RequirementTableView
                   items={
                     pagedItems
                   }
                  hierarchy={
                    hierarchy
                  }
                  level={
                    listLevel
                  }
                  onSelect={
                    handleListSelect
                  }
                />
              ) : (
                <RequirementCards
                   items={
                     pagedItems
                   }
                  hierarchy={
                    hierarchy
                  }
                  level={
                    listLevel
                  }
                  size={
                    preferences[
                      listLevel
                    ].size
                  }
                  onSelect={
                    handleListSelect
                  }
                />
              )}

              <Typography
                 variant="caption"
                 color="text.secondary"
               >
                 Showing {pageRange.start}-{pageRange.end} of {visibleItems.length} matching {listLevel} ({rawNodes.length} total).
               </Typography>

               {visibleItems.length >
               0 ? (
                 <Stack
                   direction={{
                     xs:
                       'column',
                     sm:
                       'row',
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
                   <TextField
                     select
                     size="small"
                     label="Items per page"
                     value={
                       pageSize
                     }
                     onChange={
                       event => {
                         const nextPageSize =
                           Number(
                             event.target.value,
                           )

                         setPageSizes(
                           current => ({
                             ...current,
                             [
                               listLevel
                             ]:
                               nextPageSize,
                           }),
                         )

                         setPages(
                           current => ({
                             ...current,
                             [
                               listLevel
                             ]:
                               1,
                           }),
                         )
                       }
                     }
                     sx={{
                       width:
                         145,
                     }}
                   >
                     {assessmentRequirementPageSizeOptions.map(
                       option => (
                         <option
                           key={
                             option
                           }
                           value={
                             option
                           }
                         >
                           {option}
                         </option>
                       ),
                     )}
                   </TextField>

                   <Pagination
                     count={
                       pageCount
                     }
                     page={
                       currentPage
                     }
                     onChange={(
                       _,
                       nextPage,
                     ) =>
                       setPages(
                         current => ({
                           ...current,
                           [
                             listLevel
                           ]:
                             nextPage,
                         }),
                       )
                     }
                     showFirstButton
                     showLastButton
                     size="small"
                     aria-label={`${listLevel} pages`}
                   />
                 </Stack>
               ) : null}
            </>
          ) : activeObjective ? (
            <ObjectiveContent
                  organizationId={
                    organizationId
                  }
                  assessmentId={
                    assessmentId
                  }
                  frameworkSource={
            execution.framework
          }
          node={
                    activeObjective
                  }
                  hierarchy={
                    hierarchy
                  }
                onSelectObjective={
                     openObjective
                   }
                 />
          ) : null}
        </Stack>
      </Box>
    </Stack>
  )
}