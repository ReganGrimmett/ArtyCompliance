import { useMemo, useState } from 'react'
import {
  Accordion, AccordionDetails, AccordionSummary, Alert, Box, Breadcrumbs,
  Chip, Link, MenuItem, Paper, Stack, Table, TableBody, TableCell,
  TableContainer, TableHead, TablePagination, TableRow, TextField, Typography,
} from '@mui/material'
import ExpandMoreRoundedIcon from '@mui/icons-material/ExpandMoreRounded'
import { Link as RouterLink, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import ArtyActionButton from '../../../components/actions/ArtyActionButton'
import { artyPermissions as P } from '../../../auth/permissions'
import ApplicationPrincipalPicker from './ApplicationPrincipalPicker'
import ApplicationUserSynchronizationPanel from './ApplicationUserSynchronizationPanel'
import {
  applicationUsersBasePath, applicationUserDetailPath, applicationUserQueryParams,
  applicationAccessPathLabel, parseApplicationUserQuery, type ApplicationUserQuery,
} from './applicationUsersModel'
import { useApplicationUsers } from './useApplicationUsers'
import type { ApplicationPrincipalOption, ApplicationUserDetail } from '../../../services/api/applicationUsers'

function date(value: string | null) {
  return value ? new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' })
    .format(new Date(value)) : 'Not recorded'
}

function AccessDetails({ detail }: Readonly<{ detail: ApplicationUserDetail }>) {
  return (
    <Stack spacing={2}>
      <Paper variant="outlined" sx={{ p: { xs: 2, md: 3 } }}>
        <Typography variant="h5" component="h2">Application access</Typography>
        <Stack direction="row" spacing={1} useFlexGap sx={{ mt: 2, flexWrap: 'wrap' }}>
          <Chip label={detail.hasActiveAccess ? 'Active access' : 'No active access'}
            color={detail.hasActiveAccess ? 'success' : 'warning'} />
          <Chip variant="outlined" label={detail.accountActive ? 'Account enabled' : 'Account disabled'}
            color={detail.accountActive ? 'success' : 'error'} />
          <Chip variant="outlined" label={detail.targetName} />
        </Stack>
        <Typography sx={{ mt: 2 }}>Email: {detail.email || 'Not available'}</Typography>
        <Typography color="text.secondary" sx={{ mt: 1 }}>Application principal created: {date(detail.createdAtUtc)}</Typography>
      </Paper>

      <Paper variant="outlined" sx={{ p: { xs: 2, md: 3 } }}>
        <Typography variant="h5" component="h2">Arty role assignments</Typography>
        <Typography color="text.secondary" sx={{ mt: 1, mb: 2 }}>
          Each assignment is a separate access path for this target. Permission grants are not combined
          across memberships or grants. Resource authorization can further restrict an operation.
        </Typography>
        {detail.assignmentsTruncated && <Alert severity="info" sx={{ mb: 2 }}>
          Showing the first {detail.assignments.length} of {detail.assignmentCount} assignments, with active access first.
        </Alert>}
        {detail.assignments.map(assignment => (
          <Accordion key={assignment.assignmentId} disableGutters
            slotProps={{ transition: { unmountOnExit: true } }} variant="outlined">
            <AccordionSummary expandIcon={<ExpandMoreRoundedIcon />}
              aria-label={`${assignment.roleName}, ${applicationAccessPathLabel(assignment.accessPath)}, ${assignment.isActive ? 'active' : 'inactive'}`}>
              <Stack direction="row" spacing={1} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
                <Typography sx={{ fontWeight: 700 }}>{assignment.roleName}</Typography>
                <Chip size="small" variant="outlined" label={applicationAccessPathLabel(assignment.accessPath)} />
                <Chip size="small" label={assignment.isActive ? 'Active' : 'Inactive'}
                  color={assignment.isActive ? 'success' : 'default'} />
                {assignment.assessmentId && <Chip size="small" label="Assessment scoped" variant="outlined" />}
              </Stack>
            </AccordionSummary>
            <AccordionDetails>
              <Stack spacing={1.5}>
                {assignment.actorOrganizationName && <Typography>Access through: {assignment.actorOrganizationName}</Typography>}
                {assignment.designation && <Typography>Designation: {assignment.designation}</Typography>}
                <Typography>Assigned: {date(assignment.createdAtUtc)}</Typography>
                {assignment.effectiveFromUtc && <Typography>Effective from: {date(assignment.effectiveFromUtc)}</Typography>}
                {assignment.expiresAtUtc && <Typography>Expires: {date(assignment.expiresAtUtc)}</Typography>}
                {assignment.revokedAtUtc && <Typography>Revoked: {date(assignment.revokedAtUtc)}</Typography>}
                <Typography variant="h6" component="h3">Permission grants for this access path</Typography>
                {!assignment.rolePermissions.length
                  ? <Typography color="text.secondary">No effective role permissions are granted by this inactive or restricted assignment.</Typography>
                  : <Stack direction="row" useFlexGap spacing={1} sx={{ flexWrap: 'wrap' }}>
                    {assignment.rolePermissions.map(permission => <Chip
                      key={permission.key} label={permission.displayName} title={permission.key}
                      variant="outlined" sx={{ height: 'auto', '& .MuiChip-label': { py: 1, whiteSpace: 'normal' } }} />)}
                  </Stack>}
              </Stack>
            </AccordionDetails>
          </Accordion>
        ))}
      </Paper>

      <Paper variant="outlined" sx={{ p: { xs: 2, md: 3 } }}>
        <Typography variant="h5" component="h2">Authentication</Typography>
        <Typography color="text.secondary" sx={{ mt: 1, mb: 2 }}>
          Sign-in identities linked through an identity authority associated with this target's access.
          Link dates are not sign-in or synchronization dates.
        </Typography>
        {!detail.authenticationLinks.length
          ? <Typography>No linked authentication authority is available for this target.</Typography>
          : <Stack spacing={2}>{detail.authenticationLinks.map((link, index) => (
            <Box key={`${link.provider}:${link.authorityOrganizationName}:${index}`}>
              <Stack direction="row" spacing={1} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
                <Typography sx={{ fontWeight: 700 }}>{link.provider}</Typography>
                <Chip size="small" label={link.authorityEnabled ? 'Authority enabled' : 'Authority disabled'}
                  color={link.authorityEnabled ? 'success' : 'warning'} variant="outlined" />
              </Stack>
              <Typography>{link.authorityOrganizationName}</Typography>
              <Typography color="text.secondary">Linked: {date(link.linkedAtUtc)}</Typography>
            </Box>
          ))}</Stack>}
      </Paper>
    </Stack>
  )
}

export default function ApplicationUsersPage() {
  const { userId } = useParams()
  const [params, setParams] = useSearchParams()
  const navigate = useNavigate()
  const queryText = params.toString()
  const query = useMemo(() => parseApplicationUserQuery(new URLSearchParams(queryText)), [queryText])
  const directory = useApplicationUsers(query, userId)
  const [synchronizationRefreshRevision, setSynchronizationRefreshRevision] = useState(0)
  const [selectedRole, setSelectedRole] = useState<{
    scopeKey: string; value: ApplicationPrincipalOption | null
  } | null>(null)

  const updateQuery = (change: Partial<ApplicationUserQuery>) =>
    setParams(applicationUserQueryParams({ ...query, page: 1, ...change }), { replace: true })
  const backPath = `${applicationUsersBasePath}?${applicationUserQueryParams(query)}`
  const roleValue = selectedRole?.scopeKey === directory.scopeKey &&
      selectedRole.value?.id === query.roleId ? selectedRole.value :
      query.roleId ? { kind: 'Role' as const, id: query.roleId, displayName: 'Selected Arty role', detail: null } : null
  const canManageUsers = directory.scope?.context.permissions.includes(P.usersManage) ?? false
  const refreshAll = () => {
    directory.refresh()
    setSynchronizationRefreshRevision(value => value + 1)
  }

  if (!directory.scope) return <Alert severity="warning">Application user access is not available in the active workspace.</Alert>

  return (
    <Box component="main" aria-label="Admin Users" aria-busy={directory.loading}
      sx={{ width: '100%', minWidth: 0, maxWidth: 1920, mx: 'auto', py: 2 }}>
      <Stack spacing={2.5}>
        <Breadcrumbs aria-label="Application users breadcrumb">
          <Typography color="text.secondary">Admin</Typography>
          {userId ? <Link component={RouterLink} to={backPath}>Users</Link> :
            <Typography color="text.primary">Users</Typography>}
          {userId && <Typography color="text.primary">{directory.detail?.displayName ?? 'User details'}</Typography>}
        </Breadcrumbs>
        <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}
          sx={{ justifyContent: 'space-between', alignItems: { xs: 'stretch', md: 'center' } }}>
          <Box>
            <Typography variant="h4" component="h1">{directory.detail?.displayName ?? (userId ? 'User details' : 'Users')}</Typography>
            <Typography color="text.secondary" sx={{ mt: 1 }}>
              People with access to the Arty application, not discovered Asset Inventory users.
            </Typography>
          </Box>
          <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
            {userId && <ArtyActionButton intent="back" onClick={() => navigate(backPath)}>Back to Users</ArtyActionButton>}
            <ArtyActionButton intent="refresh" onClick={refreshAll} loading={directory.loading}
              tooltip="Reload application access and synchronization state already stored in Arty. This does not synchronize Microsoft assignments or contact Microsoft.">
              Refresh
            </ArtyActionButton>
          </Stack>
        </Stack>
        <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
          <Chip label={directory.scope.context.targetOrganizationName} variant="outlined" />
          <Chip label={directory.scope.target.kind === 'ProviderSelf' ? 'Provider self' :
            directory.scope.context.accessPath === 'ProviderDelegated' ? 'Delegated organization' : 'Organization'}
            variant="outlined" />
          {(directory.list || directory.detail) &&
            <Typography color="text.secondary" sx={{ alignSelf: 'center' }}>
              Directory loaded: {date(directory.list?.readAtUtc ?? directory.detail?.readAtUtc ?? null)}
            </Typography>}
        </Stack>
        {!userId && canManageUsers && directory.scopeKey && (
          <ApplicationUserSynchronizationPanel
            scope={directory.scope}
            scopeKey={directory.scopeKey}
            readScope={directory.readScope}
            refreshRevision={synchronizationRefreshRevision}
            onDirectoryRefresh={directory.refresh}
          />
        )}
        {directory.error && <Alert severity="error">{directory.error}</Alert>}
        {directory.loading && <Typography role="status">Loading application access...</Typography>}

        {!userId && (
          <Paper variant="outlined" sx={{ p: { xs: 2, md: 3 } }}>
            <Stack spacing={2}>
              <Box component="form" aria-label="Application user filters" onSubmit={event => {
                event.preventDefault()
                const data = new FormData(event.currentTarget)
                updateQuery({ search: String(data.get('search') ?? '').slice(0, 200) })
              }}>
                <Stack direction={{ xs: 'column', md: 'row' }} spacing={2} sx={{ alignItems: 'flex-start' }}>
                  <TextField key={query.search} name="search" label="Search application users"
                    defaultValue={query.search} placeholder="Name or email" fullWidth
                    slotProps={{ htmlInput: { maxLength: 200 } }} sx={{ flex: 2 }} />
                  <TextField select label="Access status" value={query.status}
                    onChange={event => updateQuery({ status: event.target.value as ApplicationUserQuery['status'] })}
                    sx={{ minWidth: { xs: '100%', md: 160 } }}>
                    <MenuItem value="All">All access</MenuItem>
                    <MenuItem value="Active">Active access</MenuItem>
                    <MenuItem value="Inactive">No active access</MenuItem>
                  </TextField>
                  <ArtyActionButton intent="view" type="submit">Apply search</ArtyActionButton>
                </Stack>
              </Box>
              <Stack direction={{ xs: 'column', md: 'row' }} spacing={2} sx={{ alignItems: 'flex-start' }}>
                <ApplicationPrincipalPicker key={directory.scopeKey} kind="Role" label="Arty role assignment"
                  scopeKey={directory.scopeKey!} readScope={directory.readScope} value={roleValue}
                  onChange={value => {
                    setSelectedRole({ scopeKey: directory.scopeKey!, value })
                    updateQuery({ roleId: value?.id ?? null })
                  }} />
                <TextField select label="Sort by" value={`${query.sort}:${query.direction}`}
                  onChange={event => {
                    const [sort, direction] = event.target.value.split(':')
                    updateQuery({ sort: sort as ApplicationUserQuery['sort'],
                      direction: direction as ApplicationUserQuery['direction'] })
                  }} sx={{ minWidth: { xs: '100%', md: 230 } }}>
                  <MenuItem value="name:asc">Name, A to Z</MenuItem>
                  <MenuItem value="name:desc">Name, Z to A</MenuItem>
                  <MenuItem value="email:asc">Email, A to Z</MenuItem>
                  <MenuItem value="email:desc">Email, Z to A</MenuItem>
                </TextField>
                <ArtyActionButton intent="cancel" onClick={() => setParams(new URLSearchParams(), { replace: true })}>
                  Clear filters
                </ArtyActionButton>
              </Stack>
              {(query.search || query.status !== 'All' || query.roleId) && <Typography variant="body2">
                Active filters: {[query.search && `Search: ${query.search}`,
                  query.status !== 'All' && query.status, query.roleId && 'Arty role assignment'].filter(Boolean).join('; ')}
              </Typography>}

              {directory.list && <>
                <TableContainer tabIndex={0} role="region" aria-label="Application users table"
                  sx={{ maxHeight: '65vh', overflowX: 'auto' }}>
                  <Table stickyHeader sx={{ minWidth: 950 }}>
                    <TableHead><TableRow>
                      <TableCell>Name</TableCell><TableCell>Email</TableCell><TableCell>Access</TableCell>
                      <TableCell>Arty role assignments</TableCell><TableCell>Access source</TableCell>
                      <TableCell align="right">Actions</TableCell>
                    </TableRow></TableHead>
                    <TableBody>
                      {directory.list.items.map(user => (
                        <TableRow key={user.userId} hover sx={{ '& td, & th': { py: 1.75 }, '&:nth-of-type(even)': { bgcolor: 'action.hover' } }}>
                          <TableCell component="th" scope="row">
                            <Link component={RouterLink} to={applicationUserDetailPath(user.userId, query)} sx={{ fontWeight: 700 }}>
                              {user.displayName}
                            </Link>
                          </TableCell>
                          <TableCell>{user.email || 'Not available'}</TableCell>
                          <TableCell><Chip size="small" label={user.hasActiveAccess ? 'Active' : 'No active access'}
                            color={user.hasActiveAccess ? 'success' : 'warning'} variant="outlined" /></TableCell>
                          <TableCell>
                            <Typography>{user.primaryRoleName || 'No active role'}</Typography>
                            <Typography variant="body2" color="text.secondary">{user.activeAssignmentCount} active access assignment(s)</Typography>
                          </TableCell>
                          <TableCell>{user.hasDirectMembership ? 'Organization member' : 'Access grant'}</TableCell>
                          <TableCell align="right"><ArtyActionButton intent="open" variant="text"
                            aria-label={`Open ${user.displayName}`}
                            onClick={() => navigate(applicationUserDetailPath(user.userId, query))}>Open</ArtyActionButton></TableCell>
                        </TableRow>
                      ))}
                      {!directory.list.items.length && <TableRow><TableCell colSpan={6}>
                        No application users match the current filters.
                      </TableCell></TableRow>}
                    </TableBody>
                  </Table>
                </TableContainer>
                <TablePagination component="div" count={directory.list.totalCount}
                  page={query.page - 1} rowsPerPage={query.pageSize} rowsPerPageOptions={[10, 25, 50, 100]}
                  onPageChange={(_, page) => updateQuery({ page: page + 1 })}
                  onRowsPerPageChange={event => updateQuery({ pageSize: Number(event.target.value) })} />
              </>}
            </Stack>
          </Paper>
        )}
        {directory.detail && <AccessDetails detail={directory.detail} />}
      </Stack>
    </Box>
  )
}
