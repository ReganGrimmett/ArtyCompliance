import {
  useCallback,
  useEffect,
  useState,
} from 'react'

import {
  Alert,
  Box,
  Breadcrumbs,
  Button,
  ButtonBase,
  Card,
  CardActionArea,
  CardContent,
  Chip,
  CircularProgress,
  MenuItem,
  Pagination,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TableSortLabel,
  TextField,
  ToggleButton,
  ToggleButtonGroup,
  Typography,
  useMediaQuery,
} from '@mui/material'

import ViewListRoundedIcon
  from '@mui/icons-material/ViewListRounded'

import ViewModuleRoundedIcon
  from '@mui/icons-material/ViewModuleRounded'

import {
  getFrameworkDrilldownHierarchy,
  getFrameworkDrilldownNode,
  type FrameworkDrilldownBreadcrumbItem,
  type FrameworkDrilldownHierarchyItem,
  type FrameworkDrilldownHierarchyResponse,
  type FrameworkDrilldownHierarchySort,
  type FrameworkDrilldownNodeDetail,
  type FrameworkDrilldownSortDirection,
} from '../../../../../services/api/frameworks'

import FrameworkDrilldownNodeDetailPanel
  from './FrameworkDrilldownNodeDetail'

type Props = {
  organizationId: string
  frameworkId: string
  frameworkName: string
  versionId: string
  selectedNodeId: string | null
  selectedNode:
    FrameworkDrilldownNodeDetail |
    null
  onSelectNode: (
    nodeId: string,
  ) => void
  onClearSelection:
    () => void
}

type HierarchyViewMode =
  | 'list'
  | 'cards'

type CardSize =
  | 'small'
  | 'medium'
  | 'large'

type DrilldownLevel =
  | 'domains'
  | 'controls'
  | 'objectives'
  | 'objective'

const rootKey =
  '__framework_domains__'

function isDomainType(
  value: string,
) {
  return (
    value === 'Domain' ||
    value === 'Family'
  )
}

function isControlType(
  value: string,
) {
  return (
    value === 'Control' ||
    value === 'Requirement'
  )
}

function isObjectiveType(
  value: string,
) {
  return (
    value === 'Objective' ||
    value === 'SubObjective'
  )
}

function breadcrumbOfType(
  node:
    FrameworkDrilldownNodeDetail |
    null,
  predicate:
    (
      value: string,
    ) => boolean,
) {
  return (
    node?.breadcrumbs.find(
      item =>
        predicate(
          item.canonicalType,
        ),
    ) ??
    null
  )
}

function navigationLabel(
  item:
    FrameworkDrilldownHierarchyItem,
) {
  return (
    item.displayType ||
    item.canonicalType
  )
}

function collectionCaption(
  item:
    FrameworkDrilldownHierarchyItem,
) {
  if (
    isDomainType(
      item.canonicalType,
    )
  ) {
    return `${item.descendantControlCount} Controls | ${item.descendantObjectiveCount} Objectives`
  }

  if (
    isControlType(
      item.canonicalType,
    )
  ) {
    return `${item.descendantObjectiveCount} Objectives`
  }

  if (
    isObjectiveType(
      item.canonicalType,
    )
  ) {
    return 'Assessment Objective'
  }

  return `${item.childCount} Children`
}

function ContextNavigationItem(
  props: {
    item:
      FrameworkDrilldownHierarchyItem
    active: boolean
    horizontal: boolean
    onSelect:
      () => void
  },
) {
  return (
    <ButtonBase
      onClick={
        props.onSelect
      }
      aria-current={
        props.active
          ? 'page'
          : undefined
      }
      sx={{
        justifyContent:
          'flex-start',
        alignItems:
          'stretch',
        flexShrink:
          0,
        width:
          props.horizontal
            ? 'auto'
            : '100%',
        minWidth:
          props.horizontal
            ? 220
            : 0,
        textAlign:
          'left',
        border:
          '1px solid',
        borderColor:
          props.active
            ? 'primary.main'
            : 'divider',
        bgcolor:
          props.active
            ? 'action.selected'
            : 'background.paper',
        borderRadius:
          1.5,
        px:
          1.1,
        py:
          0.9,
        '&:hover, &:focus-visible': {
          borderColor:
            'primary.main',
          bgcolor:
            'action.hover',
        },
      }}
    >
      <Box
        sx={{
          minWidth:
            0,
        }}
      >
        <Stack
          direction="row"
          spacing={0.75}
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
              whiteSpace:
                'nowrap',
            }}
          >
            {props.item.code}
          </Typography>

          <Chip
            size="small"
            variant="outlined"
            label={
              navigationLabel(
                props.item,
              )
            }
            sx={{
              height:
                20,
              '& .MuiChip-label': {
                px:
                  0.75,
                fontSize:
                  '0.68rem',
              },
            }}
          />
        </Stack>

        <Typography
          variant="caption"
          color="text.secondary"
          sx={{
            display:
              'block',
            mt:
              0.35,
            overflow:
              'hidden',
            textOverflow:
              'ellipsis',
            whiteSpace:
              'nowrap',
          }}
        >
          {props.item.title}
        </Typography>
      </Box>
    </ButtonBase>
  )
}

function FrameworkContextNavigator(
  props: {
    domains:
      FrameworkDrilldownHierarchyItem[]
    controls:
      FrameworkDrilldownHierarchyItem[]
    objectives:
      FrameworkDrilldownHierarchyItem[]
    selectedDomainId:
      string |
      null
    selectedControlId:
      string |
      null
    selectedObjectiveId:
      string |
      null
    showControls:
      boolean
    showObjectives:
      boolean
    horizontal:
      boolean
    onSelectNode:
      (
        nodeId: string,
      ) => void
  },
) {
  const sectionDirection =
    props.horizontal
      ? 'row'
      : 'column'

  const overflowX =
    props.horizontal
      ? 'auto'
      : 'visible'

  return (
    <Paper
      variant="outlined"
      data-testid="framework-hierarchy-context-navigator"
      sx={{
        p:
          1.5,
        position:
          props.horizontal
            ? 'static'
            : 'sticky',
        top:
          props.horizontal
            ? undefined
            : 16,
        maxHeight:
          props.horizontal
            ? 'none'
            : 'calc(100vh - 170px)',
        overflowY:
          props.horizontal
            ? 'visible'
            : 'auto',
      }}
    >
      <Stack spacing={1.25}>
        <Box>
          <Typography
            variant="subtitle2"
            sx={{
              fontWeight:
                850,
            }}
          >
            Framework Hierarchy
          </Typography>

          <Typography
            variant="caption"
            color="text.secondary"
          >
            Select another Domain at any time.
          </Typography>
        </Box>

        <DividerLike />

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
            sectionDirection
          }
          spacing={0.7}
          sx={{
            overflowX,
            pb:
              props.horizontal
                ? 0.5
                : 0,
          }}
        >
          {props.domains.map(
            item => (
              <ContextNavigationItem
                key={
                  item.id
                }
                item={
                  item
                }
                active={
                  item.id ===
                  props
                    .selectedDomainId
                }
                horizontal={
                  props.horizontal
                }
                onSelect={() =>
                  props.onSelectNode(
                    item.id,
                  )
                }
              />
            ),
          )}
        </Stack>

        {props.showControls && (
          <>
            <DividerLike />

            <Typography
              variant="overline"
              color="text.secondary"
              sx={{
                fontWeight:
                  800,
              }}
            >
              Controls
            </Typography>

            <Stack
              direction={
                sectionDirection
              }
              spacing={0.7}
              sx={{
                overflowX,
              }}
            >
              {props.controls.map(
                item => (
                  <ContextNavigationItem
                    key={
                      item.id
                    }
                    item={
                      item
                    }
                    active={
                      item.id ===
                      props
                        .selectedControlId
                    }
                    horizontal={
                      props.horizontal
                    }
                    onSelect={() =>
                      props.onSelectNode(
                        item.id,
                      )
                    }
                  />
                ),
              )}
            </Stack>
          </>
        )}

        {props.showObjectives && (
          <>
            <DividerLike />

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
                sectionDirection
              }
              spacing={0.6}
              sx={{
                overflowX,
              }}
            >
              {props.objectives.map(
                item => (
                  <ContextNavigationItem
                    key={
                      item.id
                    }
                    item={
                      item
                    }
                    active={
                      item.id ===
                      props
                        .selectedObjectiveId
                    }
                    horizontal={
                      props.horizontal
                    }
                    onSelect={() =>
                      props.onSelectNode(
                        item.id,
                      )
                    }
                  />
                ),
              )}
            </Stack>
          </>
        )}
      </Stack>
    </Paper>
  )
}

function FrameworkObjectiveSelectionRail(
  props: {
    objectives:
      FrameworkDrilldownHierarchyItem[]
    selectedObjectiveId:
      string |
      null
    stacked: boolean
    onSelectNode:
      (
        nodeId: string,
      ) => void
  },
) {
  return (
    <Paper
      variant="outlined"
      data-testid="framework-objective-selection-rail"
      aria-label="Assessment Objectives"
      sx={{
        minWidth:
          0,
        position:
          props.stacked
            ? 'static'
            : 'sticky',
        top:
          props.stacked
            ? undefined
            : 16,
        alignSelf:
          'start',
        maxHeight:
          props.stacked
            ? 'none'
            : 'calc(100vh - 190px)',
        overflow:
          'hidden',
        borderRadius:
          2,
        display:
          'flex',
        flexDirection:
          'column',
      }}
    >
      <Box
        sx={{
          px:
            1.5,
          pt:
            1.5,
          pb:
            1.1,
          borderBottom:
            1,
          borderColor:
            'divider',
          flexShrink:
            0,
        }}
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
          <Box>
            <Typography
              variant="subtitle1"
              sx={{
                fontWeight:
                  850,
              }}
            >
              Assessment Objectives
            </Typography>

            <Typography
              variant="caption"
              color="text.secondary"
            >
              Select an Objective to review.
            </Typography>
          </Box>

          <Chip
            size="small"
            variant="outlined"
            label={
              props.objectives.length
            }
          />
        </Stack>
      </Box>

      <Box
        data-testid="framework-objective-selection-scroll"
        sx={{
          p:
            1.25,
          overflowY:
            props.stacked
              ? 'visible'
              : 'auto',
          overscrollBehavior:
            'contain',
          scrollbarGutter:
            'stable',
        }}
      >
        {props.objectives.length ===
        0 ? (
          <Typography
            variant="body2"
            color="text.secondary"
          >
            No Assessment Objectives are available for this Control.
          </Typography>
        ) : (
          <Stack spacing={0.7}>
            {props.objectives.map(
              item => (
                <ContextNavigationItem
                  key={
                    item.id
                  }
                  item={
                    item
                  }
                  active={
                    item.id ===
                    props
                      .selectedObjectiveId
                  }
                  horizontal={
                    false
                  }
                  onSelect={() =>
                    props.onSelectNode(
                      item.id,
                    )
                  }
                />
              ),
            )}
          </Stack>
        )}
      </Box>
    </Paper>
  )
}
function DividerLike() {
  return (
    <Box
      sx={{
        borderTop:
          1,
        borderColor:
          'divider',
      }}
    />
  )
}

export default function FrameworkDrilldownHierarchyPanel(
  props: Props,
) {
  const {
    organizationId,
    frameworkId,
    frameworkName,
    versionId,
    selectedNodeId,
    selectedNode,
    onSelectNode,
    onClearSelection,
  } = props

  const compactNavigator =
    useMediaQuery(
      '(max-width:980px)',
    )

  /*
   * STEP238IFB_RESPONSIVE_OBJECTIVE_RAIL
   *
   * Wide workspaces keep Objectives in a dedicated right-hand
   * selection rail. Laptop/narrow workspaces preserve the same
   * Objective choices underneath the primary content.
   */
  const stackObjectiveRail =
    useMediaQuery(
      '(max-width:1199px)',
    )

  const [
    itemsByParent,
    setItemsByParent,
  ] =
    useState<
      Record<
        string,
        FrameworkDrilldownHierarchyItem[]
      >
    >({})

  const [
    search,
    setSearch,
  ] =
    useState('')

  const [
    searchPage,
    setSearchPage,
  ] =
    useState(1)

  const [
    searchResult,
    setSearchResult,
  ] =
    useState<
      FrameworkDrilldownHierarchyResponse |
      null
    >(null)

  const [
    sortBy,
    setSortBy,
  ] =
    useState<
      FrameworkDrilldownHierarchySort
    >('sortOrder')

  const [
    sortDirection,
    setSortDirection,
  ] =
    useState<
      FrameworkDrilldownSortDirection
    >('asc')

  const [
    viewMode,
    setViewMode,
  ] =
    useState<HierarchyViewMode>(
      'cards',
    )

  const [
    cardSize,
    setCardSize,
  ] =
    useState<CardSize>(
      'medium',
    )

  const [
    pendingLoads,
    setPendingLoads,
  ] =
    useState(0)

  const [
    error,
    setError,
  ] =
    useState<
      string |
      null
    >(null)

  const [
    controlDetailsExpanded,
    setControlDetailsExpanded,
  ] =
    useState(false)

  const [
    parentControl,
    setParentControl,
  ] =
    useState<
      FrameworkDrilldownNodeDetail |
      null
    >(null)

  const [
    parentControlLoading,
    setParentControlLoading,
  ] =
    useState(false)

  const [
    parentControlError,
    setParentControlError,
  ] =
    useState<
      string |
      null
    >(null)

  const fetchHierarchy =
    useCallback(
      async (
        parentNodeId:
          string |
          null,
        canonicalType?:
          string,
        searchAll =
          false,
        searchValue?:
          string,
        page =
          1,
      ) =>
        getFrameworkDrilldownHierarchy(
          organizationId,
          frameworkId,
          versionId,
          {
            parentNodeId,
            searchAll,
            search:
              searchValue,
            canonicalType,
            sortBy,
            sortDirection,
            page,
            pageSize:
              searchAll
                ? 100
                : 200,
          },
        ),
      [
        frameworkId,
        organizationId,
        sortBy,
        sortDirection,
        versionId,
      ],
    )

  const domainBreadcrumb =
    breadcrumbOfType(
      selectedNode,
      isDomainType,
    )

  const controlBreadcrumb =
    breadcrumbOfType(
      selectedNode,
      isControlType,
    )

  const objectiveBreadcrumb =
    breadcrumbOfType(
      selectedNode,
      isObjectiveType,
    )

  const activeDomainId =
    domainBreadcrumb?.id ??
    null

  const activeControlId =
    controlBreadcrumb?.id ??
    null

  const activeObjectiveId =
    objectiveBreadcrumb?.id ??
    null

  const level:
    DrilldownLevel =
      activeObjectiveId
        ? 'objective'
        : activeControlId
          ? 'objectives'
          : activeDomainId
            ? 'controls'
            : 'domains'

  const domains =
    itemsByParent[
      rootKey
    ] ??
    []

  const controls =
    activeDomainId
      ? (
          itemsByParent[
            activeDomainId
          ] ??
          []
        )
      : []

  const objectives =
    activeControlId
      ? (
          itemsByParent[
            activeControlId
          ] ??
          []
        )
      : []

  useEffect(
    () => {
      let cancelled =
        false

      const timer =
        window.setTimeout(
          () => {
            const load =
              async () => {
                setPendingLoads(
                  current =>
                    current +
                    1,
                )

                try {
                  const result =
                    await fetchHierarchy(
                      null,
                      'Domain',
                    )

                  if (!cancelled) {
                    setItemsByParent(
                      current => ({
                        ...current,
                        [rootKey]:
                          result.items,
                      }),
                    )
                  }
                }
                catch (
                  caught
                ) {
                  if (!cancelled) {
                    setError(
                      caught instanceof
                        Error
                        ? caught.message
                        : 'Unable to load Framework Domains.',
                    )
                  }
                }
                finally {
                  if (!cancelled) {
                    setPendingLoads(
                      current =>
                        Math.max(
                          0,
                          current -
                            1,
                        ),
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
      fetchHierarchy,
    ],
  )

  useEffect(
    () => {
      if (!activeDomainId) {
        return
      }

      let cancelled =
        false

      const timer =
        window.setTimeout(
          () => {
            const load =
              async () => {
                setPendingLoads(
                  current =>
                    current +
                    1,
                )

                try {
                  const result =
                    await fetchHierarchy(
                      activeDomainId,
                      'Control',
                    )

                  if (!cancelled) {
                    setItemsByParent(
                      current => ({
                        ...current,
                        [activeDomainId]:
                          result.items,
                      }),
                    )
                  }
                }
                catch (
                  caught
                ) {
                  if (!cancelled) {
                    setError(
                      caught instanceof
                        Error
                        ? caught.message
                        : 'Unable to load Framework Controls.',
                    )
                  }
                }
                finally {
                  if (!cancelled) {
                    setPendingLoads(
                      current =>
                        Math.max(
                          0,
                          current -
                            1,
                        ),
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
      activeDomainId,
      fetchHierarchy,
    ],
  )

  useEffect(
    () => {
      if (!activeControlId) {
        return
      }

      let cancelled =
        false

      const timer =
        window.setTimeout(
          () => {
            const load =
              async () => {
                setPendingLoads(
                  current =>
                    current +
                    1,
                )

                try {
                  const result =
                    await fetchHierarchy(
                      activeControlId,
                      'Objective',
                    )

                  if (!cancelled) {
                    setItemsByParent(
                      current => ({
                        ...current,
                        [activeControlId]:
                          result.items,
                      }),
                    )
                  }
                }
                catch (
                  caught
                ) {
                  if (!cancelled) {
                    setError(
                      caught instanceof
                        Error
                        ? caught.message
                        : 'Unable to load Framework Objectives.',
                    )
                  }
                }
                finally {
                  if (!cancelled) {
                    setPendingLoads(
                      current =>
                        Math.max(
                          0,
                          current -
                            1,
                        ),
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
      activeControlId,
      fetchHierarchy,
    ],
  )

  useEffect(
    () => {
      const value =
        search.trim()

      if (!value) {
        return
      }

      let cancelled =
        false

      const timer =
        window.setTimeout(
          () => {
            const load =
              async () => {
                setPendingLoads(
                  current =>
                    current +
                    1,
                )

                try {
                  const result =
                    await fetchHierarchy(
                      null,
                      undefined,
                      true,
                      value,
                      searchPage,
                    )

                  if (!cancelled) {
                    setSearchResult(
                      result,
                    )
                  }
                }
                catch (
                  caught
                ) {
                  if (!cancelled) {
                    setError(
                      caught instanceof
                        Error
                        ? caught.message
                        : 'Unable to search the Framework hierarchy.',
                    )
                  }
                }
                finally {
                  if (!cancelled) {
                    setPendingLoads(
                      current =>
                        Math.max(
                          0,
                          current -
                            1,
                        ),
                    )
                  }
                }
              }

            void load()
          },
          250,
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
      fetchHierarchy,
      search,
      searchPage,
    ],
  )

  const loading =
    pendingLoads >
    0

  const searchValue =
    search.trim()

  const baseItems =
    level ===
      'domains'
      ? domains
      : level ===
          'controls'
        ? controls
        : level ===
            'objectives'
          ? objectives
          : []

  const visibleItems =
    searchValue
      ? (
          searchResult
            ?.items ??
          []
        )
      : baseItems

  const showNavigator =
    level !==
    'domains'

  const showControlsInNavigator =
    Boolean(
      activeControlId,
    )

  const showObjectivesInNavigator =
    false

  const heading =
    searchValue
      ? 'Search Framework Hierarchy'
      : level ===
          'domains'
        ? 'Framework Domains'
        : level ===
            'controls'
          ? `${domainBreadcrumb?.title ?? 'Domain'} Controls`
          : level ===
              'objectives'
            ? `${controlBreadcrumb?.code ?? 'Control'} Assessment Objectives`
            : `${objectiveBreadcrumb?.code ?? 'Objective'} Assessment Objective`

  const description =
    searchValue
      ? 'Search results preserve the exact Framework Version and hierarchy path.'
      : level ===
          'domains'
        ? 'Select a Domain to review only the Controls within that Domain.'
        : level ===
            'controls'
          ? 'Select a Control to review its authoritative content and Assessment Objectives. Other Domains remain selectable in the hierarchy navigator.'
          : level ===
              'objectives'
            ? 'The selected Control owns its Requirement, Discussion, and Further Discussion. Select an Objective to review its Assessment Objective Statement.'
            : 'Review the selected Assessment Objective. Parent Control content can be expanded above the Objective without leaving this page.'

  function resetParentControlExpansion() {
    setControlDetailsExpanded(
      false,
    )

    setParentControlError(
      null,
    )
  }

  function navigateToNode(
    nodeId: string,
  ) {
    resetParentControlExpansion()

    onSelectNode(
      nodeId,
    )
  }

  function clearSelection() {
    resetParentControlExpansion()

    onClearSelection()
  }

  async function toggleControlDetails() {
    if (
      controlDetailsExpanded
    ) {
      setControlDetailsExpanded(
        false,
      )

      return
    }

    setControlDetailsExpanded(
      true,
    )

    if (
      !activeControlId
    ) {
      return
    }

    if (
      parentControl?.id ===
      activeControlId
    ) {
      return
    }

    setParentControlLoading(
      true,
    )

    setParentControlError(
      null,
    )

    try {
      const control =
        await getFrameworkDrilldownNode(
          organizationId,
          frameworkId,
          versionId,
          activeControlId,
        )

      setParentControl(
        control,
      )
    }
    catch (
      caught
    ) {
      setParentControlError(
        caught instanceof
          Error
          ? caught.message
          : 'Unable to load the parent Control.',
      )
    }
    finally {
      setParentControlLoading(
        false,
      )
    }
  }

  function changeSort(
    field:
      FrameworkDrilldownHierarchySort,
  ) {
    if (
      sortBy ===
      field
    ) {
      setSortDirection(
        current =>
          current ===
            'asc'
            ? 'desc'
            : 'asc',
      )

      return
    }

    setSortBy(
      field,
    )

    setSortDirection(
      'asc',
    )
  }

  const cardColumns =
    cardSize ===
      'small'
      ? {
          sm:
            'repeat(2,minmax(0,1fr))',
          lg:
            'repeat(3,minmax(0,1fr))',
          xl:
            'repeat(4,minmax(0,1fr))',
        }
      : cardSize ===
          'large'
        ? {
            sm:
              '1fr',
            lg:
              'repeat(2,minmax(0,1fr))',
          }
        : {
            sm:
              'repeat(2,minmax(0,1fr))',
            xl:
              'repeat(3,minmax(0,1fr))',
          }

  function renderItems(
    items:
      FrameworkDrilldownHierarchyItem[],
  ) {
    if (
      loading &&
      items.length ===
        0
    ) {
      return (
        <Box
          sx={{
            minHeight:
              180,
            display:
              'grid',
            placeItems:
              'center',
          }}
        >
          <CircularProgress />
        </Box>
      )
    }

    if (
      !loading &&
      items.length ===
        0
    ) {
      return (
        <Alert
          severity="info"
          variant="outlined"
        >
          No Framework nodes match the current view.
        </Alert>
      )
    }

    if (
      viewMode ===
      'list'
    ) {
      return (
        <TableContainer
          component={Paper}
          variant="outlined"
        >
          <Table
            size="small"
            aria-label="Framework hierarchy level"
          >
            <TableHead>
              <TableRow>
                <TableCell>
                  <TableSortLabel
                    active={
                      sortBy ===
                      'code'
                    }
                    direction={
                      sortBy ===
                        'code'
                        ? sortDirection
                        : 'asc'
                    }
                    onClick={() =>
                      changeSort(
                        'code',
                      )
                    }
                  >
                    ID
                  </TableSortLabel>
                </TableCell>

                <TableCell>
                  <TableSortLabel
                    active={
                      sortBy ===
                      'title'
                    }
                    direction={
                      sortBy ===
                        'title'
                        ? sortDirection
                        : 'asc'
                    }
                    onClick={() =>
                      changeSort(
                        'title',
                      )
                    }
                  >
                    Title
                  </TableSortLabel>
                </TableCell>

                <TableCell>
                  <TableSortLabel
                    active={
                      sortBy ===
                      'type'
                    }
                    direction={
                      sortBy ===
                        'type'
                        ? sortDirection
                        : 'asc'
                    }
                    onClick={() =>
                      changeSort(
                        'type',
                      )
                    }
                  >
                    Type
                  </TableSortLabel>
                </TableCell>

                <TableCell>
                  Scope
                </TableCell>
              </TableRow>
            </TableHead>

            <TableBody>
              {items.map(
                item => (
                  <TableRow
                    key={
                      item.id
                    }
                    hover
                    selected={
                      item.id ===
                      selectedNodeId
                    }
                    tabIndex={
                      0
                    }
                    onClick={() => {
                      setSearch(
                        '',
                      )

                      navigateToNode(
                        item.id,
                      )
                    }}
                    onKeyDown={
                      event => {
                        if (
                          event.key ===
                            'Enter' ||
                          event.key ===
                            ' '
                        ) {
                          event.preventDefault()

                          setSearch(
                            '',
                          )

                          navigateToNode(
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
                    <TableCell>
                      <Typography
                        variant="body2"
                        sx={{
                          fontWeight:
                            800,
                        }}
                      >
                        {item.code}
                      </Typography>
                    </TableCell>

                    <TableCell>
                      <Typography
                        variant="body2"
                        sx={{
                          lineHeight:
                            1.5,
                        }}
                      >
                        {item.title}
                      </Typography>
                    </TableCell>

                    <TableCell>
                      <Chip
                        size="small"
                        variant="outlined"
                        label={
                          navigationLabel(
                            item,
                          )
                        }
                      />
                    </TableCell>

                    <TableCell>
                      <Typography
                        variant="caption"
                        color="text.secondary"
                      >
                        {collectionCaption(
                          item,
                        )}
                      </Typography>
                    </TableCell>
                  </TableRow>
                ),
              )}
            </TableBody>
          </Table>
        </TableContainer>
      )
    }

    return (
      <Box
        sx={{
          display:
            'grid',
          gridTemplateColumns: {
            xs:
              '1fr',
            ...cardColumns,
          },
          gap:
            1.25,
        }}
      >
        {items.map(
          item => (
            <Card
              key={
                item.id
              }
              variant="outlined"
              sx={{
                height:
                  '100%',
                borderColor:
                  item.id ===
                  selectedNodeId
                    ? 'primary.main'
                    : 'divider',
              }}
            >
              <CardActionArea
                onClick={() => {
                  setSearch(
                    '',
                  )

                  navigateToNode(
                    item.id,
                  )
                }}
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
                      cardSize ===
                        'small'
                        ? 1.5
                        : cardSize ===
                            'large'
                          ? 2.5
                          : 2,
                    height:
                      '100%',
                  }}
                >
                  <Stack
                    spacing={1}
                    sx={{
                      height:
                        '100%',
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
                        sx={{
                          fontWeight:
                            850,
                        }}
                      >
                        {item.code}
                      </Typography>

                      <Chip
                        size="small"
                        label={
                          navigationLabel(
                            item,
                          )
                        }
                      />
                    </Stack>

                    <Typography
                      variant="body2"
                      sx={{
                        lineHeight:
                          1.5,
                        display:
                          '-webkit-box',
                        WebkitBoxOrient:
                          'vertical',
                        WebkitLineClamp:
                          cardSize ===
                            'small'
                            ? 2
                            : cardSize ===
                                'large'
                              ? 5
                              : 3,
                        overflow:
                          'hidden',
                      }}
                    >
                      {item.title}
                    </Typography>

                    <Typography
                      variant="caption"
                      color="text.secondary"
                      sx={{
                        mt:
                          'auto !important',
                      }}
                    >
                      {collectionCaption(
                        item,
                      )}
                    </Typography>

                    {searchValue && (
                      <Typography
                        variant="caption"
                        color="text.secondary"
                        sx={{
                          display:
                            'block',
                        }}
                      >
                        {item.breadcrumbs
                          .map(
                            breadcrumb =>
                              breadcrumb.code,
                          )
                          .join(
                            ' / ',
                          )}
                      </Typography>
                    )}
                  </Stack>
                </CardContent>
              </CardActionArea>
            </Card>
          ),
        )}
      </Box>
    )
  }

  return (
    <Stack
      spacing={2}
      data-testid="framework-assessment-style-drilldown"
    >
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

      <Paper
        variant="outlined"
        data-testid="framework-drilldown-context-header"
        sx={{
          p: {
            xs:
              1.75,
            md:
              2,
          },
          borderRadius:
            2,
        }}
      >
        <Breadcrumbs
          aria-label="Framework hierarchy breadcrumb"
          sx={{
            mb:
              1,
          }}
        >
          <Button
            size="small"
            variant="text"
            onClick={
              clearSelection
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
            {frameworkName}
          </Button>

          {selectedNode
            ?.breadcrumbs
            .map(
              (
                item:
                  FrameworkDrilldownBreadcrumbItem,
                index,
              ) => {
                const current =
                  index ===
                  selectedNode
                    .breadcrumbs
                    .length -
                    1

                if (current) {
                  return (
                    <Typography
                      key={
                        item.id
                      }
                      variant="body2"
                      sx={{
                        fontWeight:
                          750,
                      }}
                    >
                      {item.code}
                    </Typography>
                  )
                }

                return (
                  <Button
                    key={
                      item.id
                    }
                    size="small"
                    variant="text"
                    onClick={() =>
                      navigateToNode(
                        item.id,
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
                    {isDomainType(
                      item.canonicalType,
                    )
                      ? item.title
                      : item.code}
                  </Button>
                )
              },
            )}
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

        <Typography
          variant="body2"
          color="text.secondary"
          sx={{
            mt:
              0.5,
            maxWidth:
              1000,
          }}
        >
          {description}
        </Typography>

        <Stack
          direction="row"
          spacing={0.75}
          sx={{
            mt:
              1.5,
            flexWrap:
              'wrap',
          }}
          data-testid="framework-drilldown-progress"
        >
          <Chip
            size="small"
            label="1. Domain"
            color={
              activeDomainId
                ? 'primary'
                : 'default'
            }
            variant={
              activeDomainId
                ? 'filled'
                : 'outlined'
            }
          />

          <Chip
            size="small"
            label="2. Control"
            color={
              activeControlId
                ? 'primary'
                : 'default'
            }
            variant={
              activeControlId
                ? 'filled'
                : 'outlined'
            }
          />

          <Chip
            size="small"
            label="3. Objective"
            color={
              activeObjectiveId
                ? 'primary'
                : 'default'
            }
            variant={
              activeObjectiveId
                ? 'filled'
                : 'outlined'
            }
          />
        </Stack>
      </Paper>

      {showNavigator &&
        compactNavigator && (
        <FrameworkContextNavigator
          domains={
            domains
          }
          controls={
            controls
          }
          objectives={
            objectives
          }
          selectedDomainId={
            activeDomainId
          }
          selectedControlId={
            activeControlId
          }
          selectedObjectiveId={
            activeObjectiveId
          }
          showControls={
            showControlsInNavigator
          }
          showObjectives={
            showObjectivesInNavigator
          }
          horizontal
          onSelectNode={
            navigateToNode
          }
        />
      )}

      <Box
        sx={{
          display:
            'grid',
          gridTemplateColumns:
            showNavigator &&
            !compactNavigator
              ? '280px minmax(0,1fr)'
              : 'minmax(0,1fr)',
          gap:
            2,
          alignItems:
            'start',
        }}
      >
        {showNavigator &&
          !compactNavigator && (
          <FrameworkContextNavigator
            domains={
              domains
            }
            controls={
              controls
            }
            objectives={
              objectives
            }
            selectedDomainId={
              activeDomainId
            }
            selectedControlId={
              activeControlId
            }
            selectedObjectiveId={
              activeObjectiveId
            }
            showControls={
              showControlsInNavigator
            }
            showObjectives={
              showObjectivesInNavigator
            }
            horizontal={
              false
            }
            onSelectNode={
              navigateToNode
            }
          />
        )}

        <Stack
          spacing={1.5}
          sx={{
            minWidth:
              0,
          }}
        >
          {level !==
            'objective' && (
            <Card variant="outlined">
              <CardContent>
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
                      md:
                        'center',
                    },
                    justifyContent:
                      'space-between',
                  }}
                >
                  <TextField
                    size="small"
                    label="Search hierarchy"
                    value={
                      search
                    }
                    onChange={
                      event => {
                        setSearch(
                          event
                            .target
                            .value,
                        )

                        setSearchPage(
                          1,
                        )
                      }
                    }
                    placeholder="Search ID, code, or statement"
                    sx={{
                      minWidth: {
                        sm:
                          320,
                      },
                    }}
                  />

                  <Stack
                    direction="row"
                    spacing={1}
                    sx={{
                      flexWrap:
                        'wrap',
                    }}
                  >
                    <TextField
                      select
                      size="small"
                      label="Sort"
                      value={
                        sortBy
                      }
                      onChange={
                        event =>
                          setSortBy(
                            event
                              .target
                              .value as
                              FrameworkDrilldownHierarchySort,
                          )
                      }
                      sx={{
                        minWidth:
                          135,
                      }}
                    >
                      <MenuItem value="sortOrder">
                        Framework order
                      </MenuItem>

                      <MenuItem value="code">
                        ID
                      </MenuItem>

                      <MenuItem value="title">
                        Title
                      </MenuItem>

                      <MenuItem value="type">
                        Type
                      </MenuItem>
                    </TextField>

                    <TextField
                      select
                      size="small"
                      label="Direction"
                      value={
                        sortDirection
                      }
                      onChange={
                        event =>
                          setSortDirection(
                            event
                              .target
                              .value as
                              FrameworkDrilldownSortDirection,
                          )
                      }
                      sx={{
                        minWidth:
                          110,
                      }}
                    >
                      <MenuItem value="asc">
                        Ascending
                      </MenuItem>

                      <MenuItem value="desc">
                        Descending
                      </MenuItem>
                    </TextField>

                    <ToggleButtonGroup
                      size="small"
                      exclusive
                      value={
                        viewMode
                      }
                      onChange={(
                        _,
                        next:
                          HierarchyViewMode |
                          null,
                      ) => {
                        if (next) {
                          setViewMode(
                            next,
                          )
                        }
                      }}
                      aria-label="Framework hierarchy view"
                    >
                      <ToggleButton
                        value="list"
                        aria-label="List view"
                      >
                        <ViewListRoundedIcon />
                      </ToggleButton>

                      <ToggleButton
                        value="cards"
                        aria-label="Cards view"
                      >
                        <ViewModuleRoundedIcon />
                      </ToggleButton>
                    </ToggleButtonGroup>

                    {viewMode ===
                      'cards' && (
                      <TextField
                        select
                        size="small"
                        label="Card size"
                        value={
                          cardSize
                        }
                        onChange={
                          event =>
                            setCardSize(
                              event
                                .target
                                .value as CardSize,
                            )
                        }
                        sx={{
                          minWidth:
                            120,
                        }}
                      >
                        <MenuItem value="small">
                          Small
                        </MenuItem>

                        <MenuItem value="medium">
                          Medium
                        </MenuItem>

                        <MenuItem value="large">
                          Large
                        </MenuItem>
                      </TextField>
                    )}
                  </Stack>
                </Stack>
              </CardContent>
            </Card>
          )}

          {searchValue ? (
            <>
              {renderItems(
                visibleItems,
              )}

              {searchResult &&
                searchResult.totalCount >
                  searchResult.pageSize && (
                  <Stack
                    direction="row"
                    sx={{
                      justifyContent:
                        'center',
                    }}
                  >
                    <Pagination
                      page={
                        searchPage
                      }
                      count={
                        Math.ceil(
                          searchResult
                            .totalCount /
                          searchResult
                            .pageSize,
                        )
                      }
                      onChange={(
                        _,
                        next,
                      ) =>
                        setSearchPage(
                          next,
                        )
                      }
                      showFirstButton
                      showLastButton
                    />
                  </Stack>
                )}
            </>
          ) : level ===
              'domains' ? (
            renderItems(
              domains,
            )
          ) : level ===
              'controls' ? (
            renderItems(
              controls,
            )
          ) : level ===
              'objectives' &&
            selectedNode &&
            isControlType(
              selectedNode
                .canonicalType,
            ) ? (            <Box
              data-testid="framework-control-objective-layout"
              sx={{
                display:
                  'grid',
                gridTemplateColumns:
                  stackObjectiveRail
                    ? 'minmax(0,1fr)'
                    : 'minmax(0,1fr) minmax(300px,360px)',
                gap:
                  2,
                alignItems:
                  'start',
              }}
            >
              <Stack
                spacing={1.5}
                sx={{
                  minWidth:
                    0,
                }}
              >
                <FrameworkDrilldownNodeDetailPanel
                  node={
                    selectedNode
                  }
                />
              </Stack>

              <FrameworkObjectiveSelectionRail
                objectives={
                  objectives
                }
                selectedObjectiveId={
                  null
                }
                stacked={
                  stackObjectiveRail
                }
                onSelectNode={
                  navigateToNode
                }
              />
            </Box>          ) : level ===
              'objective' &&
            selectedNode &&
            isObjectiveType(              selectedNode
                .canonicalType,
            ) ? (
            <Box
              data-testid="framework-objective-detail-layout"
              sx={{
                display:
                  'grid',
                gridTemplateColumns:
                  stackObjectiveRail
                    ? 'minmax(0,1fr)'
                    : 'minmax(0,1fr) minmax(300px,360px)',
                gap:
                  2,
                alignItems:
                  'start',
              }}
            >
              <Stack
                spacing={1.5}
                sx={{
                  minWidth:
                    0,
                }}
              >
                <Stack
                  direction="row"
                  sx={{
                    justifyContent:
                      'flex-start',
                  }}
                >
                  <Button
                    variant="outlined"
                    onClick={() =>
                      void toggleControlDetails()
                    }
                    disabled={
                      !activeControlId ||
                      parentControlLoading
                    }
                  >
                    {controlDetailsExpanded
                      ? 'Hide Control Details'
                      : 'View Control Details'}
                  </Button>
                </Stack>

                {controlDetailsExpanded && (
                  <Stack spacing={1}>
                    {parentControlLoading && (
                      <Box
                        sx={{
                          display:
                            'flex',
                          justifyContent:
                            'center',
                          py:
                            2,
                        }}
                      >
                        <CircularProgress
                          size={
                            24
                          }
                        />
                      </Box>
                    )}

                    {parentControlError && (
                      <Alert severity="error">
                        {parentControlError}
                      </Alert>
                    )}

                    {!parentControlLoading &&
                      parentControl &&
                      parentControl.id ===
                        activeControlId && (
                        <FrameworkDrilldownNodeDetailPanel
                          node={
                            parentControl
                          }
                          variant="parent-control"
                        />
                      )}
                  </Stack>
                )}

                <FrameworkDrilldownNodeDetailPanel
                  node={
                    selectedNode
                  }
                />
              </Stack>

              <FrameworkObjectiveSelectionRail
                objectives={
                  objectives
                }
                selectedObjectiveId={
                  activeObjectiveId
                }
                stacked={
                  stackObjectiveRail
                }
                onSelectNode={
                  navigateToNode
                }
              />
            </Box>          ) : (
            <Alert
              severity="info"
              variant="outlined"
            >
              Select a Framework hierarchy item to continue.
            </Alert>
          )}
        </Stack>
      </Box>
    </Stack>
  )
}