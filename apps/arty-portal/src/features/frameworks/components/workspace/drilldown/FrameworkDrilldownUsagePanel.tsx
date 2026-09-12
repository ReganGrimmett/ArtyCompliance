import {
  useEffect,
  useState,
} from 'react'

import {
  Alert,
  Box,
  Card,
  CircularProgress,
  MenuItem,
  Pagination,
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

import {
  getFrameworkDrilldownUsage,
  type FrameworkDrilldownUsageResponse,
  type FrameworkDrilldownUsageSort,
} from '../../../../../services/api/frameworks'

type Props = {
  organizationId: string
  frameworkId: string
  versionId: string
  logicalNodeId: string | null
  nodeLabel: string | null
}

export default function FrameworkDrilldownUsagePanel(
  props: Props,
) {
  const [
    search,
    setSearch,
  ] =
    useState('')

  const [
    status,
    setStatus,
  ] =
    useState('')

  const [
    assessmentType,
    setAssessmentType,
  ] =
    useState('')

  const [
    sortBy,
    setSortBy,
  ] =
    useState<
      FrameworkDrilldownUsageSort
    >('created')

  const [
    direction,
    setDirection,
  ] =
    useState<
      'asc' |
      'desc'
    >('desc')

  const [
    page,
    setPage,
  ] =
    useState(1)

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
      FrameworkDrilldownUsageResponse |
      null
    >(null)

  const [
    loading,
    setLoading,
  ] =
    useState(true)

  const [
    error,
    setError,
  ] =
    useState<string | null>(
      null,
    )

  useEffect(
    () => {
      let cancelled =
        false

      const timer =
        window.setTimeout(
          () => {
            const load =
              async () => {
                setLoading(
                  true,
                )
                setError(
                  null,
                )

                try {
                  const next =
                    await getFrameworkDrilldownUsage(
                      props.organizationId,
                      props.frameworkId,
                      props.versionId,
                      {
                        logicalNodeId:
                          props.logicalNodeId,
                        search,
                        status,
                        assessmentType,
                        sortBy,
                        sortDirection:
                          direction,
                        page,
                        pageSize,
                      },
                    )

                  if (!cancelled) {
                    setResult(
                      next,
                    )
                  }
                }
                catch (caught) {
                  if (!cancelled) {
                    setError(
                      caught instanceof
                        Error
                        ? caught.message
                        : 'Unable to load Framework usage.',
                    )
                  }
                }
                finally {
                  if (!cancelled) {
                    setLoading(
                      false,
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
      assessmentType,
      direction,
      page,
      pageSize,
      props.frameworkId,
      props.logicalNodeId,
      props.organizationId,
      props.versionId,
      search,
      sortBy,
      status,
    ],
  )

  return (
    <Stack spacing={2}>
      <Box>
        <Typography
          variant="h6"
          sx={{
            fontWeight: 800,
          }}
        >
          Assessment Usage
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
          sx={{
            mt:
              0.5,
          }}
        >
          {props.logicalNodeId
            ? `Assessments using ${props.nodeLabel ?? 'the selected Framework node'} in this exact version.`
            : 'Assessments pinned to the exact selected Framework Version.'}
        </Typography>
      </Box>

      <Card variant="outlined">
        <Box
          sx={{
            p:
              2,
            display:
              'grid',
            gridTemplateColumns: {
              xs:
                '1fr',
              md:
                'minmax(220px,1.4fr) repeat(4,minmax(140px,.6fr))',
            },
            gap:
              1.25,
          }}
        >
          <TextField
            size="small"
            label="Search assessments"
            value={search}
            onChange={
              event => {
                setSearch(
                  event.target.value,
                )
                setPage(
                  1,
                )
              }
            }
          />

          <TextField
            size="small"
            label="Status"
            value={status}
            onChange={
              event => {
                setStatus(
                  event.target.value,
                )
                setPage(
                  1,
                )
              }
            }
            placeholder="All"
          />

          <TextField
            size="small"
            label="Assessment type"
            value={assessmentType}
            onChange={
              event => {
                setAssessmentType(
                  event.target.value,
                )
                setPage(
                  1,
                )
              }
            }
            placeholder="All"
          />

          <TextField
            select
            size="small"
            label="Sort"
            value={sortBy}
            onChange={
              event => {
                setSortBy(
                  event.target.value as
                    FrameworkDrilldownUsageSort,
                )
                setPage(
                  1,
                )
              }
            }
          >
            <MenuItem value="name">
              Name
            </MenuItem>
            <MenuItem value="status">
              Status
            </MenuItem>
            <MenuItem value="type">
              Type
            </MenuItem>
            <MenuItem value="progress">
              Progress
            </MenuItem>
            <MenuItem value="created">
              Created
            </MenuItem>
            <MenuItem value="updated">
              Updated
            </MenuItem>
          </TextField>

          <TextField
            select
            size="small"
            label="Direction"
            value={direction}
            onChange={
              event => {
                setDirection(
                  event.target.value as
                    'asc' |
                    'desc',
                )
                setPage(
                  1,
                )
              }
            }
          >
            <MenuItem value="asc">
              Ascending
            </MenuItem>
            <MenuItem value="desc">
              Descending
            </MenuItem>
          </TextField>
        </Box>
      </Card>

      {error && (
        <Alert severity="error">
          {error}
        </Alert>
      )}

      {loading &&
        !result && (
        <Box
          sx={{
            minHeight:
              220,
            display:
              'grid',
            placeItems:
              'center',
          }}
        >
          <CircularProgress />
        </Box>
      )}

      {result && (
        <>
          <TableContainer
            component={Card}
            variant="outlined"
          >
            <Table size="small">
              <TableHead>
                <TableRow>
                  <TableCell>
                    Assessment
                  </TableCell>

                  <TableCell>
                    Type
                  </TableCell>

                  <TableCell>
                    Status
                  </TableCell>

                  <TableCell align="right">
                    Progress
                  </TableCell>

                  <TableCell>
                    Finalized
                  </TableCell>
                </TableRow>
              </TableHead>

              <TableBody>
                {result.items.map(
                  item => (
                    <TableRow
                      key={
                        item.assessmentId
                      }
                      hover
                    >
                      <TableCell>
                        <Typography
                          variant="body2"
                          sx={{
                            fontWeight:
                              700,
                          }}
                        >
                          {item.name}
                        </Typography>
                      </TableCell>

                      <TableCell>
                        {item.assessmentType}
                      </TableCell>

                      <TableCell>
                        {item.status}
                      </TableCell>

                      <TableCell align="right">
                        {Math.round(
                          item.progressPercent,
                        )}
                        %
                      </TableCell>

                      <TableCell>
                        {item.isFinalized
                          ? 'Yes'
                          : 'No'}
                      </TableCell>
                    </TableRow>
                  ),
                )}

                {result.items.length ===
                  0 && (
                  <TableRow>
                    <TableCell
                      colSpan={5}
                    >
                      <Typography
                        color="text.secondary"
                        variant="body2"
                        sx={{
                          py:
                            2,
                          textAlign:
                            'center',
                        }}
                      >
                        No Assessments match the current filters.
                      </Typography>
                    </TableCell>
                  </TableRow>
                )}
              </TableBody>
            </Table>
          </TableContainer>

          <Stack
            direction={{
              xs:
                'column',
              sm:
                'row',
            }}
            spacing={1.5}
            sx={{
              alignItems: {
                sm:
                  'center',
              },
              justifyContent:
                'space-between',
            }}
          >
            <Typography
              variant="caption"
              color="text.secondary"
            >
              {result.totalCount} Assessment
              {result.totalCount ===
                1
                ? ''
                : 's'}
            </Typography>

            <Stack
              direction="row"
              spacing={1}
              sx={{
                alignItems:
                  'center',
              }}
            >
              <TextField
                select
                size="small"
                label="Rows"
                value={pageSize}
                onChange={
                  event => {
                    setPageSize(
                      Number(
                        event.target.value,
                      ),
                    )
                    setPage(
                      1,
                    )
                  }
                }
                sx={{
                  width:
                    100,
                }}
              >
                {[
                  10,
                  25,
                  50,
                  100,
                ].map(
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

              <Pagination
                page={page}
                count={
                  Math.max(
                    1,
                    Math.ceil(
                      result.totalCount /
                      pageSize,
                    ),
                  )
                }
                onChange={(
                  _,
                  next,
                ) =>
                  setPage(
                    next,
                  )
                }
                showFirstButton
                showLastButton
              />
            </Stack>
          </Stack>
        </>
      )}
    </Stack>
  )
}