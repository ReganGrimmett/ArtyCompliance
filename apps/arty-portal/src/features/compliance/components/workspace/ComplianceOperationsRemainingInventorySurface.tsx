import AdminPanelSettingsRoundedIcon
  from '@mui/icons-material/AdminPanelSettingsRounded'
import AppsRoundedIcon
  from '@mui/icons-material/AppsRounded'
import CheckCircleRoundedIcon
  from '@mui/icons-material/CheckCircleRounded'
import DevicesRoundedIcon
  from '@mui/icons-material/DevicesRounded'
import DownloadRoundedIcon
  from '@mui/icons-material/DownloadRounded'
import GridViewRoundedIcon
  from '@mui/icons-material/GridViewRounded'
import GroupsRoundedIcon
  from '@mui/icons-material/GroupsRounded'
import KeyRoundedIcon
  from '@mui/icons-material/KeyRounded'
import MoreVertRoundedIcon
  from '@mui/icons-material/MoreVertRounded'
import ScheduleRoundedIcon
  from '@mui/icons-material/ScheduleRounded'
import ViewColumnRoundedIcon
  from '@mui/icons-material/ViewColumnRounded'
import ViewListRoundedIcon
  from '@mui/icons-material/ViewListRounded'
import WarningAmberRoundedIcon
  from '@mui/icons-material/WarningAmberRounded'

import {
  Box,
  Button,
  Card,
  CardContent,
  Checkbox,
  Chip,
  IconButton,
  Menu,
  MenuItem,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TablePagination,
  TableRow,
  TableSortLabel,
  Tooltip,
  Typography,
} from '@mui/material'

import {
  Fragment,
  useMemo,
  useState,
  type MouseEvent,
  type ReactNode,
} from 'react'

import type {
  ComplianceOperationsInventoryListResponse,
} from '../../../../services/api/complianceOperationsInventory'

import {
  complianceInventoryAreaDefinition,
  type ComplianceInventoryArea,
  type ComplianceInventoryQueryState,
} from '../../models/complianceOperationsInventoryWorkspaceModel'

type RemainingArea =
  Exclude<
    ComplianceInventoryArea,
    'overview' | 'users'
  >

type Row =
  ComplianceOperationsInventoryListResponse['items'][number]

type ColumnDefinition = Readonly<{
  key: string
  label: string
  sort?: string
  align?: 'left' | 'right' | 'center'
}>

type MetricDefinition = Readonly<{
  key: string
  label: string
  field: string
  detail: string
  icon: ReactNode
  accent:
    | 'success.main'
    | 'info.main'
    | 'secondary.main'
    | 'error.main'
    | 'warning.main'
    | 'text.secondary'
}>

type AreaConfiguration = Readonly<{
  title: string
  singular: string
  plural: string
  pendingField: string
  metrics: readonly MetricDefinition[]
  columns: readonly ColumnDefinition[]
}>

type ViewMode =
  | 'list'
  | 'grid'

type StatusTone =
  | 'default'
  | 'success'
  | 'warning'
  | 'error'
  | 'info'
  | 'secondary'

type Props = {
  area:
    RemainingArea
  response:
    ComplianceOperationsInventoryListResponse
  state:
    ComplianceInventoryQueryState
  canExport:
    boolean
  onOpenRecord:
    (
      row: Row,
      tab?: string,
    ) => void
  onSort:
    (field: string) => void
  onPage:
    (page: number) => void
  onPageSize:
    (pageSize: number) => void
}


const configurations:
  Readonly<Record<RemainingArea, AreaConfiguration>> = {
    devices: {
      title:
        'Devices',
      singular:
        'device',
      plural:
        'devices',
      pendingField:
        'pendingReviewDevices',
      metrics: [
        {
          key:
            'total',
          label:
            'Total Devices',
          field:
            'totalDevices',
          detail:
            'Current canonical device inventory',
          icon:
            <DevicesRoundedIcon fontSize="small" />,
          accent:
            'info.main',
        },
        {
          key:
            'managed',
          label:
            'Managed Devices',
          field:
            'managedDevices',
          detail:
            'Devices currently observed through Intune',
          icon:
            <CheckCircleRoundedIcon fontSize="small" />,
          accent:
            'success.main',
        },
        {
          key:
            'cui',
          label:
            'CUI Devices',
          field:
            'cuiDevices',
          detail:
            'Devices classified for CUI scope',
          icon:
            <AdminPanelSettingsRoundedIcon fontSize="small" />,
          accent:
            'secondary.main',
        },
        {
          key:
            'defender',
          label:
            'Missing Defender',
          field:
            'missingDefenderDevices',
          detail:
            'Required Defender coverage not observed',
          icon:
            <WarningAmberRoundedIcon fontSize="small" />,
          accent:
            'warning.main',
        },
        {
          key:
            'intune',
          label:
            'Missing Intune',
          field:
            'missingIntuneDevices',
          detail:
            'Required Intune coverage not observed',
          icon:
            <WarningAmberRoundedIcon fontSize="small" />,
          accent:
            'warning.main',
        },
        {
          key:
            'pending',
          label:
            'Pending Review',
          field:
            'pendingReviewDevices',
          detail:
            'Devices with authorized pending Change Reviews',
          icon:
            <ScheduleRoundedIcon fontSize="small" />,
          accent:
            'warning.main',
        },
      ],
      columns: [
        {
          key:
            'device',
          label:
            'Device',
          sort:
            'name',
        },
        {
          key:
            'owner',
          label:
            'Owner / Primary User',
        },
        {
          key:
            'classification',
          label:
            'Classification',
          sort:
            'classification',
        },
        {
          key:
            'os',
          label:
            'Operating System',
          sort:
            'os',
        },
        {
          key:
            'management',
          label:
            'Management',
        },
        {
          key:
            'security',
          label:
            'Security',
        },
        {
          key:
            'compliance',
          label:
            'Compliance',
          sort:
            'compliance',
        },
        {
          key:
            'lastObserved',
          label:
            'Last Observed',
          sort:
            'lastseen',
        },
        {
          key:
            'risk',
          label:
            'Risk / Review',
        },
      ],
    },

    groups: {
      title:
        'Groups',
      singular:
        'group',
      plural:
        'groups',
      pendingField:
        'pendingReviewGroups',
      metrics: [
        {
          key:
            'total',
          label:
            'Total Groups',
          field:
            'totalGroups',
          detail:
            'Current canonical group inventory',
          icon:
            <GroupsRoundedIcon fontSize="small" />,
          accent:
            'info.main',
        },
        {
          key:
            'security',
          label:
            'Security Enabled',
          field:
            'securityEnabledGroups',
          detail:
            'Groups enabled for security authorization',
          icon:
            <CheckCircleRoundedIcon fontSize="small" />,
          accent:
            'success.main',
        },
        {
          key:
            'dynamic',
          label:
            'Dynamic',
          field:
            'dynamicGroups',
          detail:
            'Groups with dynamic membership',
          icon:
            <GroupsRoundedIcon fontSize="small" />,
          accent:
            'secondary.main',
        },
        {
          key:
            'role',
          label:
            'Role Assignable',
          field:
            'roleAssignableGroups',
          detail:
            'Groups eligible for role assignment',
          icon:
            <AdminPanelSettingsRoundedIcon fontSize="small" />,
          accent:
            'warning.main',
        },
        {
          key:
            'privileged',
          label:
            'Privileged Groups',
          field:
            'privilegedGroups',
          detail:
            'Groups participating in privileged access',
          icon:
            <AdminPanelSettingsRoundedIcon fontSize="small" />,
          accent:
            'error.main',
        },
        {
          key:
            'pending',
          label:
            'Pending Review',
          field:
            'pendingReviewGroups',
          detail:
            'Groups with authorized pending Change Reviews',
          icon:
            <ScheduleRoundedIcon fontSize="small" />,
          accent:
            'warning.main',
        },
      ],
      columns: [
        {
          key:
            'group',
          label:
            'Group',
          sort:
            'name',
        },
        {
          key:
            'type',
          label:
            'Type',
          sort:
            'type',
        },
        {
          key:
            'membership',
          label:
            'Membership',
          sort:
            'membership',
        },
        {
          key:
            'accessProfile',
          label:
            'Access Profile',
          sort:
            'roleassignable',
        },
        {
          key:
            'security',
          label:
            'Security',
          sort:
            'security',
        },
        {
          key:
            'users',
          label:
            'Users',
          align:
            'right',
        },
        {
          key:
            'privilegedAssignments',
          label:
            'Privileged Assignments',
          align:
            'right',
        },
        {
          key:
            'lastObserved',
          label:
            'Last Observed',
          sort:
            'lastseen',
        },
        {
          key:
            'risk',
          label:
            'Risk / Review',
        },
      ],
    },

    'privileged-access': {
      title:
        'Privileged Access',
      singular:
        'assignment',
      plural:
        'assignments',
      pendingField:
        'pendingReviewAssignments',
      metrics: [
        {
          key:
            'users',
          label:
            'Privileged Users',
          field:
            'distinctPrivilegedUsers',
          detail:
            'Distinct users with current privileged access',
          icon:
            <AdminPanelSettingsRoundedIcon fontSize="small" />,
          accent:
            'error.main',
        },
        {
          key:
            'assignments',
          label:
            'Assignments',
          field:
            'totalAssignments',
          detail:
            'Current privileged assignments',
          icon:
            <KeyRoundedIcon fontSize="small" />,
          accent:
            'info.main',
        },
        {
          key:
            'active',
          label:
            'Active',
          field:
            'activeAssignments',
          detail:
            'Currently active assignments',
          icon:
            <CheckCircleRoundedIcon fontSize="small" />,
          accent:
            'success.main',
        },
        {
          key:
            'eligible',
          label:
            'Eligible',
          field:
            'eligibleAssignments',
          detail:
            'Eligible privileged assignments',
          icon:
            <ScheduleRoundedIcon fontSize="small" />,
          accent:
            'warning.main',
        },
        {
          key:
            'pim',
          label:
            'PIM',
          field:
            'pimAssignments',
          detail:
            'Assignments governed through PIM',
          icon:
            <AdminPanelSettingsRoundedIcon fontSize="small" />,
          accent:
            'secondary.main',
        },
        {
          key:
            'pending',
          label:
            'Pending Review',
          field:
            'pendingReviewAssignments',
          detail:
            'Assignments with authorized pending Change Reviews',
          icon:
            <WarningAmberRoundedIcon fontSize="small" />,
          accent:
            'warning.main',
        },
      ],
      columns: [
        {
          key:
            'user',
          label:
            'User',
        },
        {
          key:
            'role',
          label:
            'Role',
          sort:
            'role',
        },
        {
          key:
            'state',
          label:
            'State',
          sort:
            'state',
        },
        {
          key:
            'path',
          label:
            'Path',
          sort:
            'path',
        },
        {
          key:
            'scope',
          label:
            'Scope',
          sort:
            'scope',
        },
        {
          key:
            'groupSource',
          label:
            'Group / Source',
        },
        {
          key:
            'pim',
          label:
            'PIM',
        },
        {
          key:
            'lastObserved',
          label:
            'Last Observed',
          sort:
            'lastseen',
        },
        {
          key:
            'risk',
          label:
            'Risk / Review',
        },
      ],
    },

    'service-accounts': {
      title:
        'Service Accounts',
      singular:
        'account',
      plural:
        'accounts',
      pendingField:
        'pendingReviewProfiles',
      metrics: [
        {
          key:
            'profiles',
          label:
            'Profiles',
          field:
            'totalProfiles',
          detail:
            'Current governed Service Account profiles',
          icon:
            <KeyRoundedIcon fontSize="small" />,
          accent:
            'info.main',
        },
        {
          key:
            'confirmed',
          label:
            'Confirmed',
          field:
            'confirmedServiceAccounts',
          detail:
            'Confirmed Service Accounts',
          icon:
            <CheckCircleRoundedIcon fontSize="small" />,
          accent:
            'success.main',
        },
        {
          key:
            'candidates',
          label:
            'Candidates',
          field:
            'candidateServiceAccounts',
          detail:
            'Possible or likely Service Account candidates',
          icon:
            <WarningAmberRoundedIcon fontSize="small" />,
          accent:
            'warning.main',
        },
        {
          key:
            'inactive',
          label:
            'Inactive',
          field:
            'inactiveProfiles',
          detail:
            'Inactive governed profiles',
          icon:
            <ScheduleRoundedIcon fontSize="small" />,
          accent:
            'text.secondary',
        },
        {
          key:
            'privileged',
          label:
            'Privileged',
          field:
            'privilegedServiceAccounts',
          detail:
            'Profiles with current privileged access',
          icon:
            <AdminPanelSettingsRoundedIcon fontSize="small" />,
          accent:
            'error.main',
        },
        {
          key:
            'pending',
          label:
            'Pending Review',
          field:
            'pendingReviewProfiles',
          detail:
            'Profiles with authorized pending Change Reviews',
          icon:
            <ScheduleRoundedIcon fontSize="small" />,
          accent:
            'warning.main',
        },
      ],
      columns: [
        {
          key:
            'account',
          label:
            'Account',
          sort:
            'name',
        },
        {
          key:
            'upn',
          label:
            'UPN',
        },
        {
          key:
            'detection',
          label:
            'Detection',
          sort:
            'status',
        },
        {
          key:
            'subtype',
          label:
            'Subtype',
          sort:
            'subtype',
        },
        {
          key:
            'privileged',
          label:
            'Privileged',
        },
        {
          key:
            'signals',
          label:
            'Signals',
          align:
            'right',
        },
        {
          key:
            'lastReviewed',
          label:
            'Last Reviewed',
          sort:
            'lastreviewed',
        },
        {
          key:
            'nextReview',
          label:
            'Next Review',
          sort:
            'nextreview',
        },
        {
          key:
            'risk',
          label:
            'Risk / Review',
        },
      ],
    },

    software: {
      title:
        'Software',
      singular:
        'product',
      plural:
        'products',
      pendingField:
        'pendingReviewProducts',
      metrics: [
        {
          key:
            'products',
          label:
            'Products',
          field:
            'totalProducts',
          detail:
            'Current canonical software products',
          icon:
            <AppsRoundedIcon fontSize="small" />,
          accent:
            'info.main',
        },
        {
          key:
            'installations',
          label:
            'Installations',
          field:
            'totalInstallations',
          detail:
            'Current software installations',
          icon:
            <DevicesRoundedIcon fontSize="small" />,
          accent:
            'secondary.main',
        },
        {
          key:
            'authorized',
          label:
            'Authorized',
          field:
            'authorizedProducts',
          detail:
            'Products authorized by governance',
          icon:
            <CheckCircleRoundedIcon fontSize="small" />,
          accent:
            'success.main',
        },
        {
          key:
            'unauthorized',
          label:
            'Unauthorized',
          field:
            'unauthorizedProducts',
          detail:
            'Products explicitly marked unauthorized',
          icon:
            <WarningAmberRoundedIcon fontSize="small" />,
          accent:
            'error.main',
        },
        {
          key:
            'pending',
          label:
            'Pending Review',
          field:
            'pendingReviewProducts',
          detail:
            'Products with authorized pending Change Reviews',
          icon:
            <ScheduleRoundedIcon fontSize="small" />,
          accent:
            'warning.main',
        },
        {
          key:
            'publishers',
          label:
            'Publishers',
          field:
            'publisherCount',
          detail:
            'Distinct normalized software publishers',
          icon:
            <AppsRoundedIcon fontSize="small" />,
          accent:
            'text.secondary',
        },
      ],
      columns: [
        {
          key:
            'software',
          label:
            'Software',
          sort:
            'name',
        },
        {
          key:
            'publisher',
          label:
            'Publisher',
          sort:
            'publisher',
        },
        {
          key:
            'governance',
          label:
            'Governance',
          sort:
            'governance',
        },
        {
          key:
            'versions',
          label:
            'Versions',
          align:
            'right',
        },
        {
          key:
            'installations',
          label:
            'Installations',
          align:
            'right',
        },
        {
          key:
            'devices',
          label:
            'Devices',
          align:
            'right',
        },
        {
          key:
            'risk',
          label:
            'Risk / Review',
        },
        {
          key:
            'lastObserved',
          label:
            'Last Observed',
          sort:
            'lastseen',
        },
      ],
    },
  }

function textValue(
  row: Row,
  field: string,
) {
  const value =
    row[field]

  return typeof value ===
    'string' &&
    value.trim().length >
      0
      ? value.trim()
      : null
}

function numberValue(
  row: Row,
  field: string,
) {
  const value =
    row[field]

  return typeof value ===
      'number' &&
    Number.isFinite(
      value,
    )
      ? value
      : null
}

function booleanValue(
  row: Row,
  field: string,
) {
  return typeof row[field] ===
    'boolean'
      ? row[field] as boolean
      : null
}

function summaryCount(
  summary: Row,
  field: string,
) {
  const value =
    summary[field]

  return typeof value ===
      'number' &&
    Number.isSafeInteger(
      value,
    ) &&
    value >=
      0
      ? value
      : null
}

function displayDate(
  value: unknown,
) {
  if (
    typeof value !==
      'string' ||
    !Number.isFinite(
      Date.parse(
        value,
      ),
    )
  ) {
    return 'N/A'
  }

  return new Intl.DateTimeFormat(
    undefined,
    {
      dateStyle:
        'medium',
      timeStyle:
        'short',
    },
  ).format(
    new Date(
      value,
    ),
  )
}

function statusTone(
  value: string,
): StatusTone {
  const normalized =
    value.toLowerCase()

  if (
    normalized.includes(
      'unauthorized',
    ) ||
    normalized.includes(
      'noncompliant',
    ) ||
    normalized.includes(
      'disabled',
    ) ||
    normalized.includes(
      'deleted',
    )
  ) {
    return 'error'
  }

  if (
    normalized.includes(
      'active',
    ) ||
    normalized.includes(
      'authorized',
    ) ||
    normalized.includes(
      'confirmed',
    ) ||
    normalized.includes(
      'found',
    ) ||
    normalized.includes(
      'compliant',
    ) ||
    normalized.includes(
      'security enabled',
    )
  ) {
    return 'success'
  }

  if (
    normalized.includes(
      'pending',
    ) ||
    normalized.includes(
      'review',
    ) ||
    normalized.includes(
      'candidate',
    ) ||
    normalized.includes(
      'possible',
    ) ||
    normalized.includes(
      'likely',
    ) ||
    normalized.includes(
      'inactive',
    ) ||
    normalized.includes(
      'eligible',
    ) ||
    normalized.includes(
      'missing',
    ) ||
    normalized.includes(
      'restricted',
    )
  ) {
    return 'warning'
  }

  if (
    normalized.includes(
      'pim',
    ) ||
    normalized.includes(
      'cui',
    )
  ) {
    return 'info'
  }

  return 'default'
}

function StatusChip(
  props: {
    value: string
  },
) {
  return (
    <Chip
      size="small"
      variant="outlined"
      color={
        statusTone(
          props.value,
        )
      }
      label={
        props.value
      }
      sx={{
        maxWidth:
          210,
        '& .MuiChip-label': {
          overflow:
            'hidden',
          textOverflow:
            'ellipsis',
        },
      }}
    />
  )
}

function pendingText(
  value: number | null,
) {
  if (
    value ===
    null
  ) {
    return 'Restricted'
  }

  if (
    value ===
    0
  ) {
    return 'No pending review'
  }

  return `${value.toLocaleString()} pending review`
}

function cellText(
  area: RemainingArea,
  key: string,
  row: Row,
) {
  switch (area) {
    case 'devices':
      switch (key) {
        case 'device':
          return textValue(
            row,
            'displayName',
          ) ??
            'Unnamed device'

        case 'owner':
          return textValue(
            row,
            'primaryUserDisplayName',
          ) ??
            (
              booleanValue(
                row,
                'primaryUserAssociationAvailable',
              ) ===
              false
                ? 'Not associated'
                : 'N/A'
            )

        case 'classification':
          return textValue(
            row,
            'classificationKey',
          ) ??
            'Unclassified'

        case 'os': {
          const os =
            textValue(
              row,
              'operatingSystem',
            ) ??
            'Unknown OS'

          const version =
            textValue(
              row,
              'operatingSystemVersion',
            )

          return version
            ? `${os} ${version}`
            : os
        }

        case 'management':
          return `Intune: ${
            textValue(
              row,
              'intuneCoverage',
            ) ??
            'Unknown'
          }`

        case 'security':
          return `Defender: ${
            textValue(
              row,
              'defenderCoverage',
            ) ??
            'Unknown'
          }`

        case 'compliance':
          return textValue(
            row,
            'complianceState',
          ) ??
            'Not reported'

        case 'lastObserved':
          return displayDate(
            row.lastObservedAtUtc,
          )

        case 'risk': {
          const review =
            textValue(
              row,
              'reviewStatus',
            )

          if (review) {
            return review
          }

          const inactive =
            numberValue(
              row,
              'inactiveDays',
            )

          return inactive !==
              null &&
            inactive >
              0
              ? `Inactive ${inactive.toLocaleString()} days`
              : 'No active review signal'
        }
      }

      break

    case 'groups':
      switch (key) {
        case 'group':
          return textValue(
            row,
            'displayName',
          ) ??
            'Unnamed group'

        case 'type':
          return textValue(
            row,
            'groupType',
          ) ??
            'Unknown'

        case 'membership':
          return textValue(
            row,
            'membershipType',
          ) ??
            'Unknown'

        case 'accessProfile':
          return booleanValue(
            row,
            'isRoleAssignable',
          )
            ? 'Role assignable'
            : 'Standard group'

        case 'security':
          return booleanValue(
            row,
            'isSecurityEnabled',
          )
            ? 'Security enabled'
            : 'Not security enabled'

        case 'users': {
          const count =
            numberValue(
              row,
              'userMemberCount',
            )

          return count ===
            null
              ? 'Restricted'
              : count.toLocaleString()
        }

        case 'privilegedAssignments': {
          const count =
            numberValue(
              row,
              'privilegedAssignmentCount',
            )

          return count ===
            null
              ? 'Restricted'
              : count.toLocaleString()
        }

        case 'lastObserved':
          return displayDate(
            row.lastObservedAtUtc,
          )

        case 'risk':
          return pendingText(
            numberValue(
              row,
              'pendingReviewCount',
            ),
          )
      }

      break

    case 'privileged-access':
      switch (key) {
        case 'user':
          return textValue(
            row,
            'userDisplayName',
          ) ??
            textValue(
              row,
              'userPrincipalName',
            ) ??
            'User unavailable'

        case 'role':
          return textValue(
            row,
            'roleDisplayName',
          ) ??
            'Role unavailable'

        case 'state':
          return textValue(
            row,
            'assignmentState',
          ) ??
            'Unknown'

        case 'path':
          return textValue(
            row,
            'assignmentPath',
          ) ??
            'Unknown'

        case 'scope':
          return textValue(
            row,
            'scopeDisplayName',
          ) ??
            textValue(
              row,
              'scopeType',
            ) ??
            'Tenant scope'

        case 'groupSource':
          if (
            booleanValue(
              row,
              'groupDetailsVisible',
            )
          ) {
            return textValue(
              row,
              'groupDisplayName',
            ) ??
              'Group based'
          }

          return textValue(
            row,
            'assignmentPath',
          ) ===
            'Group'
              ? 'Group details restricted'
              : 'Direct assignment'

        case 'pim':
          return booleanValue(
            row,
            'isPimAssignment',
          )
            ? 'PIM'
            : 'No'

        case 'lastObserved':
          return displayDate(
            row.lastObservedAtUtc,
          )

        case 'risk':
          return pendingText(
            numberValue(
              row,
              'pendingReviewCount',
            ),
          )
      }

      break

    case 'service-accounts':
      switch (key) {
        case 'account':
          return textValue(
            row,
            'displayName',
          ) ??
            'Unnamed account'

        case 'upn':
          return textValue(
            row,
            'userPrincipalName',
          ) ??
            'N/A'

        case 'detection':
          return textValue(
            row,
            'detectionStatus',
          ) ??
            'Unknown'

        case 'subtype':
          return textValue(
            row,
            'subtype',
          ) ??
            'Not specified'

        case 'privileged': {
          const privileged =
            booleanValue(
              row,
              'isPrivileged',
            )

          if (
            privileged ===
            null
          ) {
            return 'Restricted'
          }

          if (
            !privileged
          ) {
            return 'No'
          }

          const roles =
            numberValue(
              row,
              'privilegedRoleCount',
            )

          return roles ===
            null
              ? 'Yes'
              : `Yes · ${roles.toLocaleString()} ${
                  roles ===
                  1
                    ? 'role'
                    : 'roles'
                }`
        }

        case 'signals': {
          const count =
            numberValue(
              row,
              'candidateSignalCount',
            )

          return count ===
            null
              ? '0'
              : count.toLocaleString()
        }

        case 'lastReviewed':
          return displayDate(
            row.lastReviewedAtUtc,
          )

        case 'nextReview':
          return displayDate(
            row.nextReviewAtUtc,
          )

        case 'risk': {
          if (
            booleanValue(
              row,
              'isActive',
            ) ===
            false
          ) {
            return 'Inactive'
          }

          const detection =
            textValue(
              row,
              'detectionStatus',
            ) ??
            'Unknown'

          if (
            detection.toLowerCase()
              .includes(
                'confirmed',
              )
          ) {
            return 'Confirmed'
          }

          return `${detection} review`
        }
      }

      break

    case 'software':
      switch (key) {
        case 'software':
          return textValue(
            row,
            'displayName',
          ) ??
            'Unnamed software'

        case 'publisher':
          return textValue(
            row,
            'publisher',
          ) ??
            'Unknown publisher'

        case 'governance':
          return textValue(
            row,
            'governanceStatus',
          ) ??
            'Review Required'

        case 'versions':
          return (
            numberValue(
              row,
              'versionCount',
            ) ??
            0
          ).toLocaleString()

        case 'installations':
          return (
            numberValue(
              row,
              'installationCount',
            ) ??
            0
          ).toLocaleString()

        case 'devices':
          return (
            numberValue(
              row,
              'deviceCount',
            ) ??
            0
          ).toLocaleString()

        case 'risk':
          return pendingText(
            numberValue(
              row,
              'pendingReviewCount',
            ),
          )

        case 'lastObserved':
          return displayDate(
            row.lastObservedAtUtc,
          )
      }

      break
  }

  return 'N/A'
}

function primarySubtitle(
  area: RemainingArea,
  row: Row,
) {
  switch (area) {
    case 'devices':
      return textValue(
        row,
        'deviceType',
      )

    case 'groups':
      return textValue(
        row,
        'email',
      )

    case 'privileged-access':
      return textValue(
        row,
        'userPrincipalName',
      )

    case 'service-accounts':
      return textValue(
        row,
        'email',
      )

    case 'software':
      return null
  }
}

function isPrimaryColumn(
  area: RemainingArea,
  key: string,
) {
  return (
    (
      area ===
        'devices' &&
      key ===
        'device'
    ) ||
    (
      area ===
        'groups' &&
      key ===
        'group'
    ) ||
    (
      area ===
        'privileged-access' &&
      key ===
        'user'
    ) ||
    (
      area ===
        'service-accounts' &&
      key ===
        'account'
    ) ||
    (
      area ===
        'software' &&
      key ===
        'software'
    )
  )
}

function isStatusColumn(
  area: RemainingArea,
  key: string,
) {
  return [
    'classification',
    'management',
    'compliance',
    'risk',
    'type',
    'membership',
    'accessProfile',
    'security',
    'state',
    'path',
    'pim',
    'detection',
    'privileged',
    'governance',
  ].includes(
    key,
  ) &&
    !(
      area ===
        'groups' &&
      key ===
        'type' &&
      false
    )
}

function renderCell(
  area: RemainingArea,
  key: string,
  row: Row,
) {
  const value =
    cellText(
      area,
      key,
      row,
    )

  if (
    isPrimaryColumn(
      area,
      key,
    )
  ) {
    const subtitle =
      primarySubtitle(
        area,
        row,
      )

    return (
      <Stack spacing={0.25}>
        <Typography
          variant="body2"
          sx={{
            fontWeight:
              750,
          }}
        >
          {value}
        </Typography>

        {subtitle && (
          <Typography
            variant="caption"
            color="text.secondary"
          >
            {subtitle}
          </Typography>
        )}
      </Stack>
    )
  }

  if (
    area ===
      'devices' &&
    key ===
      'security'
  ) {
    const defender =
      textValue(
        row,
        'defenderCoverage',
      ) ??
      'Unknown'

    const encryption =
      textValue(
        row,
        'encryptionState',
      )

    return (
      <Stack
        spacing={0.5}
        sx={{
          alignItems:
            'flex-start',
        }}
      >
        <StatusChip
          value={`Defender: ${defender}`}
        />

        {encryption && (
          <StatusChip
            value={`Encryption: ${encryption}`}
          />
        )}
      </Stack>
    )
  }

  if (
    isStatusColumn(
      area,
      key,
    )
  ) {
    return (
      <StatusChip
        value={
          value
        }
      />
    )
  }

  return (
    <Typography
      variant="body2"
      sx={{
        whiteSpace:
          'nowrap',
      }}
    >
      {value}
    </Typography>
  )
}

function rowKey(
  area: RemainingArea,
  row: Row,
  index: number,
) {
  const field =
    area ===
      'devices'
      ? 'id'
      : area ===
          'groups'
        ? 'id'
        : area ===
            'privileged-access'
          ? 'assignmentId'
          : area ===
              'service-accounts'
            ? 'profileId'
            : 'productId'

  return textValue(
    row,
    field,
  ) ??
    `${area}-${index}`
}

function groupLabel(
  row: Row,
  field: string,
) {
  const value =
    row[field]

  if (
    value ===
      null ||
    value ===
      undefined ||
    value ===
      ''
  ) {
    return 'Not specified'
  }

  if (
    typeof value ===
    'boolean'
  ) {
    return value
      ? 'Yes'
      : 'No'
  }

  return String(
    value,
  )
}

function csvCell(
  value: string,
) {
  return `"${value.replace(
    /"/g,
    '""',
  )}"`
}

function MetricCard(
  props: {
    metric:
      MetricDefinition
    summary:
      Row
  },
) {
  const value =
    summaryCount(
      props.summary,
      props.metric.field,
    )

  return (
    <Card
      variant="outlined"
      sx={{
        minWidth:
          0,
        height:
          '100%',
        borderRadius:
          2.5,
        borderTop:
          3,
        borderTopColor:
          props.metric
            .accent,
      }}
    >
      <CardContent
        sx={{
          p:
            1.75,
          '&:last-child': {
            pb:
              1.75,
          },
        }}
      >
        <Stack
          direction="row"
          spacing={1}
          sx={{
            alignItems:
              'flex-start',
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
              variant="caption"
              color="text.secondary"
              sx={{
                fontWeight:
                  750,
                textTransform:
                  'uppercase',
                letterSpacing:
                  0.45,
              }}
            >
              {
                props.metric
                  .label
              }
            </Typography>

            <Typography
              variant="h4"
              component="div"
              sx={{
                mt:
                  0.4,
                fontWeight:
                  800,
                lineHeight:
                  1.1,
              }}
            >
              {
                value ===
                  null
                  ? '—'
                  : value.toLocaleString()
              }
            </Typography>
          </Box>

          <Box
            sx={{
              color:
                props.metric
                  .accent,
              display:
                'flex',
            }}
          >
            {
              props.metric
                .icon
            }
          </Box>
        </Stack>

        <Typography
          variant="caption"
          color="text.secondary"
          sx={{
            display:
              'block',
            mt:
              1,
          }}
        >
          {
            value ===
              null
              ? 'Restricted by current permissions'
              : props.metric
                  .detail
          }
        </Typography>
      </CardContent>
    </Card>
  )
}

export default function
  ComplianceOperationsRemainingInventorySurface(
    props: Props,
  ) {
  // STEP240_REMAINING_INVENTORY_MOCKUP_ALIGNMENT

  const configuration =
    configurations[
      props.area
    ]

  const [
    viewMode,
    setViewMode,
  ] =
    useState<ViewMode>(
      'list',
    )

  const [
    visibleColumns,
    setVisibleColumns,
  ] =
    useState<
      ReadonlySet<string>
    >(
      () =>
        new Set(
          configuration
            .columns
            .map(
              column =>
                column.key,
            ),
        ),
    )

  const [
    columnsAnchor,
    setColumnsAnchor,
  ] =
    useState<
      HTMLElement | null
    >(
      null,
    )

  const [
    rowMenu,
    setRowMenu,
  ] =
    useState<{
      anchor: HTMLElement
      row: Row
    } | null>(
      null,
    )

  const selectedColumns =
    useMemo(
      () =>
        configuration
          .columns
          .filter(
            column =>
              visibleColumns
                .has(
                  column.key,
                ),
          ),
      [
        configuration,
        visibleColumns,
      ],
    )

  const definition =
    complianceInventoryAreaDefinition(
      props.area,
    )

  const groupDefinition =
    definition
      .groupFields
      .find(
        value =>
          value.key ===
          props.state.groupBy,
      )

  const pending =
    summaryCount(
      props.response
        .summary,
      configuration
        .pendingField,
    )

  const pendingLabel =
    pending ===
      null
      ? ''
      : ` • ${pending.toLocaleString()} pending review`

  const toggleColumn =
    (
      key: string,
    ) => {
      const primary =
        configuration
          .columns[0]
          ?.key

      if (
        key ===
        primary
      ) {
        return
      }

      setVisibleColumns(
        current => {
          const next =
            new Set(
              current,
            )

          if (
            next.has(
              key,
            )
          ) {
            next.delete(
              key,
            )
          }
          else {
            next.add(
              key,
            )
          }

          return next
        },
      )
    }

  const exportCurrentPage =
    () => {
      if (
        !props.canExport
      ) {
        return
      }

      const header =
        selectedColumns
          .map(
            column =>
              csvCell(
                column.label,
              ),
          )
          .join(
            ',',
          )

      const rows =
        props.response
          .items
          .map(
            row =>
              selectedColumns
                .map(
                  column =>
                    csvCell(
                      cellText(
                        props.area,
                        column.key,
                        row,
                      ),
                    ),
                )
                .join(
                  ',',
                ),
          )

      const csv =
        '\uFEFF' +
        [
          header,
          ...rows,
        ].join(
          '\r\n',
        )

      const blob =
        new Blob(
          [
            csv,
          ],
          {
            type:
              'text/csv;charset=utf-8',
          },
        )

      const url =
        URL.createObjectURL(
          blob,
        )

      const anchor =
        document.createElement(
          'a',
        )

      anchor.href =
        url

      anchor.download =
        `arty-${props.area}-page-${props.response.page}-${new Date()
          .toISOString()
          .slice(
            0,
            10,
          )}.csv`

      document.body
        .appendChild(
          anchor,
        )

      anchor.click()
      anchor.remove()

      URL.revokeObjectURL(
        url,
      )
    }

  const openRowMenu =
    (
      event:
        MouseEvent<HTMLElement>,
      row: Row,
    ) => {
      event.stopPropagation()

      setRowMenu({
        anchor:
          event.currentTarget,
        row,
      })
    }

  const groupStarts =
    (
      row: Row,
      index: number,
    ) => {
      if (
        !groupDefinition
      ) {
        return null
      }

      const current =
        groupLabel(
          row,
          groupDefinition.field,
        )

      if (
        index ===
        0
      ) {
        return current
      }

      const previous =
        groupLabel(
          props.response
            .items[
              index -
              1
            ]!,
          groupDefinition.field,
        )

      return current !==
        previous
        ? current
        : null
    }

  return (
    <Stack
      spacing={1.5}
      data-testid="compliance-remaining-inventory-surface"
    >
      <Box
        aria-label={`${configuration.title} key metrics`}
        sx={{
          display:
            'grid',
          gridTemplateColumns: {
            xs:
              'repeat(2, minmax(0, 1fr))',
            md:
              'repeat(3, minmax(0, 1fr))',
            xl:
              'repeat(6, minmax(0, 1fr))',
          },
          gap:
            1.25,
        }}
      >
        {
          configuration
            .metrics
            .map(
              metric => (
                <MetricCard
                  key={
                    metric.key
                  }
                  metric={
                    metric
                  }
                  summary={
                    props.response
                      .summary
                  }
                />
              ),
            )
        }
      </Box>

      <Paper
        variant="outlined"
        sx={{
          borderRadius:
            2.5,
          overflow:
            'hidden',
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
            px:
              2,
            py:
              1.5,
            alignItems: {
              xs:
                'stretch',
              md:
                'center',
            },
            justifyContent:
              'space-between',
            borderBottom:
              1,
            borderColor:
              'divider',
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
              {
                configuration
                  .title
              }
            </Typography>

            <Typography
              variant="body2"
              color="text.secondary"
            >
              {
                props.response
                  .totalCount
                  .toLocaleString()
              } {
                props.response
                  .totalCount ===
                1
                  ? configuration
                      .singular
                  : configuration
                      .plural
              }{pendingLabel}
            </Typography>
          </Box>

          <Stack
            direction="row"
            spacing={0.75}
            useFlexGap
            sx={{
              flexWrap:
                'wrap',
              alignItems:
                'center',
            }}
          >
            <Button
              size="small"
              variant="outlined"
              startIcon={
                <ViewColumnRoundedIcon />
              }
              onClick={
                event =>
                  setColumnsAnchor(
                    event.currentTarget,
                  )
              }
              aria-haspopup="menu"
            >
              Columns
            </Button>

            <Button
              size="small"
              variant="outlined"
              startIcon={
                <DownloadRoundedIcon />
              }
              disabled={
                !props.canExport
              }
              onClick={
                exportCurrentPage
              }
              aria-label={`Export the current authorized ${configuration.title} page as CSV`}
            >
              Export
            </Button>

            <Box
              role="group"
              aria-label={`${configuration.title} display mode`}
              sx={{
                display:
                  'flex',
                border:
                  1,
                borderColor:
                  'divider',
                borderRadius:
                  1.5,
                overflow:
                  'hidden',
              }}
            >
              <Tooltip title="List view">
                <IconButton
                  size="small"
                  color={
                    viewMode ===
                      'list'
                      ? 'primary'
                      : 'default'
                  }
                  onClick={() =>
                    setViewMode(
                      'list',
                    )
                  }
                  aria-label="List view"
                >
                  <ViewListRoundedIcon />
                </IconButton>
              </Tooltip>

              <Tooltip title="Grid view">
                <IconButton
                  size="small"
                  color={
                    viewMode ===
                      'grid'
                      ? 'primary'
                      : 'default'
                  }
                  onClick={() =>
                    setViewMode(
                      'grid',
                    )
                  }
                  aria-label="Grid view"
                >
                  <GridViewRoundedIcon />
                </IconButton>
              </Tooltip>
            </Box>
          </Stack>
        </Stack>

        {
          groupDefinition && (
            <Box
              sx={{
                px:
                  2,
                py:
                  1,
                bgcolor:
                  'action.hover',
                borderBottom:
                  1,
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
                Grouped by {
                  groupDefinition
                    .label
                }. Grouping follows canonical server side sort and pagination.
              </Typography>
            </Box>
          )
        }

        {
          viewMode ===
            'list'
            ? (
              <TableContainer
                sx={{
                  overflowX:
                    'auto',
                }}
              >
                <Table
                  stickyHeader
                  size="small"
                  aria-label={`${configuration.title} inventory`}
                  sx={{
                    minWidth:
                      1180,
                  }}
                >
                  <TableHead>
                    <TableRow>
                      {
                        selectedColumns
                          .map(
                            column => (
                              <TableCell
                                key={
                                  column.key
                                }
                                align={
                                  column.align ??
                                  'left'
                                }
                                sx={{
                                  whiteSpace:
                                    'nowrap',
                                  fontWeight:
                                    800,
                                }}
                              >
                                {
                                  column.sort &&
                                  !groupDefinition
                                    ? (
                                      <TableSortLabel
                                        active={
                                          props.state
                                            .sort ===
                                          column.sort
                                        }
                                        direction={
                                          props.state
                                            .sort ===
                                          column.sort
                                            ? props.state
                                                .direction
                                            : 'asc'
                                        }
                                        onClick={() =>
                                          props.onSort(
                                            column.sort!,
                                          )
                                        }
                                      >
                                        {
                                          column.label
                                        }
                                      </TableSortLabel>
                                    )
                                    : column.label
                                }
                              </TableCell>
                            ),
                          )
                      }

                      <TableCell
                        align="right"
                        sx={{
                          whiteSpace:
                            'nowrap',
                          fontWeight:
                            800,
                          width:
                            72,
                        }}
                      >
                        Actions
                      </TableCell>
                    </TableRow>
                  </TableHead>

                  <TableBody>
                    {
                      props.response
                        .items
                        .map(
                          (
                            row,
                            index,
                          ) => {
                            const group =
                              groupStarts(
                                row,
                                index,
                              )

                            return (
                              <Fragment
                                key={
                                  rowKey(
                                    props.area,
                                    row,
                                    index,
                                  )
                                }
                              >
                                {
                                  group && (
                                    <TableRow>
                                      <TableCell
                                        colSpan={
                                          selectedColumns
                                            .length +
                                          1
                                        }
                                        sx={{
                                          py:
                                            0.75,
                                          bgcolor:
                                            'action.hover',
                                          borderBottom:
                                            1,
                                          borderColor:
                                            'divider',
                                        }}
                                      >
                                        <Typography
                                          variant="caption"
                                          sx={{
                                            fontWeight:
                                              800,
                                          }}
                                        >
                                          {
                                            groupDefinition
                                              ?.label
                                          }: {
                                            group
                                          }
                                        </Typography>
                                      </TableCell>
                                    </TableRow>
                                  )
                                }

                                <TableRow
                                  hover
                                  tabIndex={0}
                                  role="link"
                                  onClick={() =>
                                    props.onOpenRecord(
                                      row,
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

                                        props.onOpenRecord(
                                          row,
                                        )
                                      }
                                    }
                                  }
                                  sx={{
                                    cursor:
                                      'pointer',
                                  }}
                                >
                                  {
                                    selectedColumns
                                      .map(
                                        column => (
                                          <TableCell
                                            key={
                                              column.key
                                            }
                                            align={
                                              column.align ??
                                              'left'
                                            }
                                            sx={{
                                              verticalAlign:
                                                'middle',
                                            }}
                                          >
                                            {
                                              renderCell(
                                                props.area,
                                                column.key,
                                                row,
                                              )
                                            }
                                          </TableCell>
                                        ),
                                      )
                                  }

                                  <TableCell
                                    align="right"
                                    onClick={
                                      event =>
                                        event.stopPropagation()
                                    }
                                  >
                                    <Tooltip title="Actions">
                                      <IconButton
                                        size="small"
                                        aria-label={`Open ${configuration.singular} actions`}
                                        onClick={
                                          event =>
                                            openRowMenu(
                                              event,
                                              row,
                                            )
                                        }
                                      >
                                        <MoreVertRoundedIcon />
                                      </IconButton>
                                    </Tooltip>
                                  </TableCell>
                                </TableRow>
                              </Fragment>
                            )
                          },
                        )
                    }

                    {
                      props.response
                        .items
                        .length ===
                        0 && (
                        <TableRow>
                          <TableCell
                            colSpan={
                              selectedColumns
                                .length +
                              1
                            }
                            sx={{
                              py:
                                5,
                              textAlign:
                                'center',
                            }}
                          >
                            <Typography
                              variant="body2"
                              color="text.secondary"
                            >
                              No {
                                configuration
                                  .plural
                              } match the current filters.
                            </Typography>
                          </TableCell>
                        </TableRow>
                      )
                    }
                  </TableBody>
                </Table>
              </TableContainer>
            )
            : (
              <Box
                sx={{
                  p:
                    1.5,
                  display:
                    'grid',
                  gridTemplateColumns: {
                    xs:
                      '1fr',
                    md:
                      'repeat(2, minmax(0, 1fr))',
                    xl:
                      'repeat(3, minmax(0, 1fr))',
                  },
                  gap:
                    1.25,
                }}
              >
                {
                  props.response
                    .items
                    .map(
                      (
                        row,
                        index,
                      ) => {
                        const group =
                          groupStarts(
                            row,
                            index,
                          )

                        const primary =
                          selectedColumns[0]

                        return (
                          <Fragment
                            key={
                              rowKey(
                                props.area,
                                row,
                                index,
                              )
                            }
                          >
                            {
                              group && (
                                <Box
                                  sx={{
                                    gridColumn:
                                      '1 / -1',
                                  }}
                                >
                                  <Typography
                                    variant="caption"
                                    color="text.secondary"
                                    sx={{
                                      fontWeight:
                                        800,
                                    }}
                                  >
                                    {
                                      groupDefinition
                                        ?.label
                                    }: {
                                      group
                                    }
                                  </Typography>
                                </Box>
                              )
                            }

                            <Card
                              variant="outlined"
                              tabIndex={0}
                              role="link"
                              onClick={() =>
                                props.onOpenRecord(
                                  row,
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

                                    props.onOpenRecord(
                                      row,
                                    )
                                  }
                                }
                              }
                              sx={{
                                cursor:
                                  'pointer',
                                borderRadius:
                                  2,
                                '&:hover': {
                                  bgcolor:
                                    'action.hover',
                                },
                              }}
                            >
                              <CardContent
                                sx={{
                                  p:
                                    1.75,
                                  '&:last-child': {
                                    pb:
                                      1.75,
                                  },
                                }}
                              >
                                <Stack spacing={1.25}>
                                  <Stack
                                    direction="row"
                                    spacing={1}
                                    sx={{
                                      alignItems:
                                        'flex-start',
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
                                      {
                                        primary
                                          ? renderCell(
                                              props.area,
                                              primary.key,
                                              row,
                                            )
                                          : null
                                      }
                                    </Box>

                                    <IconButton
                                      size="small"
                                      aria-label={`Open ${configuration.singular} actions`}
                                      onClick={
                                        event =>
                                          openRowMenu(
                                            event,
                                            row,
                                          )
                                      }
                                    >
                                      <MoreVertRoundedIcon />
                                    </IconButton>
                                  </Stack>

                                  {
                                    selectedColumns
                                      .slice(
                                        1,
                                      )
                                      .map(
                                        column => (
                                          <Box
                                            key={
                                              column.key
                                            }
                                            sx={{
                                              display:
                                                'grid',
                                              gridTemplateColumns:
                                                'minmax(110px, 0.8fr) minmax(0, 1.2fr)',
                                              gap:
                                                1,
                                              alignItems:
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
                                              {
                                                column.label
                                              }
                                            </Typography>

                                            <Box>
                                              {
                                                renderCell(
                                                  props.area,
                                                  column.key,
                                                  row,
                                                )
                                              }
                                            </Box>
                                          </Box>
                                        ),
                                      )
                                  }
                                </Stack>
                              </CardContent>
                            </Card>
                          </Fragment>
                        )
                      },
                    )
                }

                {
                  props.response
                    .items
                    .length ===
                    0 && (
                    <Typography
                      variant="body2"
                      color="text.secondary"
                      sx={{
                        gridColumn:
                          '1 / -1',
                        py:
                          4,
                        textAlign:
                          'center',
                      }}
                    >
                      No {
                        configuration
                          .plural
                      } match the current filters.
                    </Typography>
                  )
                }
              </Box>
            )
        }

        <TablePagination
          component="div"
          count={
            props.response
              .totalCount
          }
          page={
            Math.max(
              0,
              props.response
                .page -
                1,
            )
          }
          rowsPerPage={
            props.response
              .pageSize
          }
          rowsPerPageOptions={[
            10,
            25,
            50,
            100,
          ]}
          onPageChange={
            (
              _event,
              page,
            ) =>
              props.onPage(
                page +
                  1,
              )
          }
          onRowsPerPageChange={
            event =>
              props.onPageSize(
                Number.parseInt(
                  event.target
                    .value,
                  10,
                ),
              )
          }
        />
      </Paper>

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
      >
        {
          configuration
            .columns
            .map(
              (
                column,
                index,
              ) => (
                <MenuItem
                  key={
                    column.key
                  }
                  disabled={
                    index ===
                    0
                  }
                  onClick={() =>
                    toggleColumn(
                      column.key,
                    )
                  }
                >
                  <Checkbox
                    size="small"
                    checked={
                      visibleColumns
                        .has(
                          column.key,
                        )
                    }
                    disabled={
                      index ===
                      0
                    }
                    slotProps={{
                      input: {
                        'aria-label':
                          `Show ${column.label} column`,
                      },
                    }}
                  />

                  {
                    column.label
                  }
                </MenuItem>
              ),
            )
        }
      </Menu>

      <Menu
        anchorEl={
          rowMenu
            ?.anchor ??
          null
        }
        open={
          Boolean(
            rowMenu,
          )
        }
        onClose={() =>
          setRowMenu(
            null,
          )
        }
      >
        <MenuItem
          onClick={() => {
            const selected =
              rowMenu
                ?.row

            setRowMenu(
              null,
            )

            if (selected) {
              props.onOpenRecord(
                selected,
              )
            }
          }}
        >
          Open details
        </MenuItem>

        <MenuItem
          onClick={() => {
            const selected =
              rowMenu
                ?.row

            setRowMenu(
              null,
            )

            if (selected) {
              props.onOpenRecord(
                selected,
                'changes',
              )
            }
          }}
        >
          Open changes
        </MenuItem>
      </Menu>
    </Stack>
  )
}