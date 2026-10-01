import AdminPanelSettingsRoundedIcon
  from '@mui/icons-material/AdminPanelSettingsRounded'
import DashboardRoundedIcon
  from '@mui/icons-material/DashboardRounded'
import DevicesOtherRoundedIcon
  from '@mui/icons-material/DevicesOtherRounded'
import GroupsRoundedIcon
  from '@mui/icons-material/GroupsRounded'
import HubRoundedIcon
  from '@mui/icons-material/HubRounded'
import Inventory2RoundedIcon
  from '@mui/icons-material/Inventory2Rounded'
import ManageAccountsRoundedIcon
  from '@mui/icons-material/ManageAccountsRounded'
import PeopleAltRoundedIcon
  from '@mui/icons-material/PeopleAltRounded'
import ScheduleRoundedIcon
  from '@mui/icons-material/ScheduleRounded'
import ApartmentRoundedIcon
  from '@mui/icons-material/ApartmentRounded'
import AccountTreeRoundedIcon
  from '@mui/icons-material/AccountTreeRounded'

import {
  Box,
  Chip,
  Paper,
  Stack,
  Tab,
  Tabs,
  Typography,
} from '@mui/material'

import type {
  ComplianceInventoryArea,
} from '../../models/complianceOperationsInventoryWorkspaceModel'

type InventoryIconComponent =
  typeof DashboardRoundedIcon
type Props = {
  areaKey:
    ComplianceInventoryArea
  areaLabel:
    string
  areaDescription:
    string
  targetLabel:
    string
  scopeLabel:
    string
  sourceLabel:
    string
  latestObservationLabel:
    string
  visibleAreaKeys:
    readonly ComplianceInventoryArea[]
  onAreaChange:
    (
      area:
        ComplianceInventoryArea,
    ) => void
}

type TabDefinition = Readonly<{
  key:
    ComplianceInventoryArea
  label:
    string
  icon:
    InventoryIconComponent
}>

const tabs:
  readonly TabDefinition[] = [
    {
      key:
        'overview',
      label:
        'Overview',
      icon:
        DashboardRoundedIcon,
    },
    {
      key:
        'users',
      label:
        'Users',
      icon:
        PeopleAltRoundedIcon,
    },
    {
      key:
        'devices',
      label:
        'Devices',
      icon:
        DevicesOtherRoundedIcon,
    },
    {
      key:
        'groups',
      label:
        'Groups',
      icon:
        GroupsRoundedIcon,
    },
    {
      key:
        'privileged-access',
      label:
        'Privileged Access',
      icon:
        AdminPanelSettingsRoundedIcon,
    },
    {
      key:
        'service-accounts',
      label:
        'Service Accounts',
      icon:
        ManageAccountsRoundedIcon,
    },
    {
      key:
        'software',
      label:
        'Software',
      icon:
        Inventory2RoundedIcon,
    },
  ]

const areaIcons:
  Readonly<
    Record<
      ComplianceInventoryArea,
      InventoryIconComponent
    >
  > = {
    overview:
      DashboardRoundedIcon,
    users:
      PeopleAltRoundedIcon,
    devices:
      DevicesOtherRoundedIcon,
    groups:
      GroupsRoundedIcon,
    'privileged-access':
      AdminPanelSettingsRoundedIcon,
    'service-accounts':
      ManageAccountsRoundedIcon,
    software:
      Inventory2RoundedIcon,
  }

function ContextChip(
  props: {
    label:
      string
    value:
      string
    icon:
      InventoryIconComponent
    active?:
      boolean
  },
) {
  const Icon =
    props.icon

  return (
    <Chip
      variant="outlined"
      icon={
        <Icon
          fontSize="small"
        />
      }
      label={
        <Stack
          direction="row"
          spacing={0.5}
          sx={{
            alignItems:
              'center',
          }}
        >
          <Typography
            component="span"
            variant="caption"
            color="text.secondary"
            sx={{
              fontWeight:
                700,
            }}
          >
            {
              props.label
            }
          </Typography>

          <Typography
            component="span"
            variant="caption"
            sx={{
              color:
                'text.primary',
              fontWeight:
                800,
            }}
          >
            {
              props.value
            }
          </Typography>

          {
            props.active && (
              <Box
                aria-hidden="true"
                sx={{
                  width:
                    7,
                  height:
                    7,
                  borderRadius:
                    '50%',
                  bgcolor:
                    'success.main',
                  ml:
                    0.5,
                  flex:
                    '0 0 auto',
                }}
              />
            )
          }
        </Stack>
      }
      sx={{
        height:
          36,
        borderRadius:
          2.25,
        bgcolor:
          'background.paper',
        '& .MuiChip-icon': {
          ml:
            1,
        },
        '& .MuiChip-label': {
          px:
            1.25,
        },
      }}
    />
  )
}

export default function
  ComplianceOperationsInventoryAreaChrome(
    props:
      Props,
  ) {
  // STEP240R9A_ASSET_INVENTORY_AREA_CHROME

  const AreaIcon =
    areaIcons[
      props.areaKey
    ]

  const visibleTabs =
    tabs.filter(
      tab =>
        props
          .visibleAreaKeys
          .includes(
            tab.key,
          ),
    )

  return (
    <Stack
      spacing={2}
    >
      <Stack
        direction={{
          xs:
            'column',
          md:
            'row',
        }}
        spacing={2}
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
          sx={{
            width:
              72,
            height:
              72,
            borderRadius:
              2.5,
            display:
              'grid',
            placeItems:
              'center',
            flex:
              '0 0 auto',
            bgcolor:
              'action.hover',
            color:
              'primary.main',
            '& svg': {
              fontSize:
                38,
            },
          }}
        >
          <AreaIcon />
        </Box>

        <Stack
          spacing={0.65}
          sx={{
            minWidth:
              0,
            flex:
              1,
          }}
        >
          <Typography
            component="h1"
            variant="h4"
            sx={{
              fontWeight:
                800,
              letterSpacing:
                -0.4,
              lineHeight:
                1.15,
            }}
          >
            Asset Inventory — {
              props.areaLabel
            }
          </Typography>

          <Typography
            variant="body1"
            color="text.secondary"
            sx={{
              maxWidth:
                960,
            }}
          >
            {
              props.areaDescription
            }
          </Typography>
        </Stack>
      </Stack>

      <Stack
        direction="row"
        spacing={1}
        useFlexGap
        sx={{
          flexWrap:
            'wrap',
        }}
      >
        <ContextChip
          icon={
            ApartmentRoundedIcon
          }
          label="Target:"
          value={
            props.targetLabel
          }
        />

        <ContextChip
          icon={
            AccountTreeRoundedIcon
          }
          label="Scope:"
          value={
            props.scopeLabel
          }
        />

        <ContextChip
          icon={
            HubRoundedIcon
          }
          label="Source:"
          value={
            props.sourceLabel
          }
        />

        <ContextChip
          icon={
            ScheduleRoundedIcon
          }
          label="Latest observation:"
          value={
            props.latestObservationLabel
          }
          active={
            props.latestObservationLabel !==
            'Not available'
          }
        />
      </Stack>

      <Paper
        component="nav"
        variant="outlined"
        aria-label="Asset Inventory views"
        sx={{
          px:
            1,
          py:
            0.75,
          borderRadius:
            2.5,
          bgcolor:
            'background.paper',
          overflowX:
            'auto',
        }}
      >
        <Tabs
          value={
            props.areaKey
          }
          onChange={
            (
              _,
              value:
                ComplianceInventoryArea,
            ) =>
              props.onAreaChange(
                value,
              )
          }
          variant="scrollable"
          scrollButtons="auto"
          allowScrollButtonsMobile
          sx={{
            minHeight:
              44,
            '& .MuiTabs-indicator': {
              display:
                'none',
            },
            '& .MuiTabs-flexContainer': {
              gap:
                0.75,
            },
          }}
        >
          {
            visibleTabs.map(
              tab => {
                const Icon =
                  tab.icon

                const selected =
                  tab.key ===
                  props.areaKey

                return (
                  <Tab
                    key={
                      tab.key
                    }
                    value={
                      tab.key
                    }
                    icon={
                      <Icon
                        fontSize="small"
                      />
                    }
                    iconPosition="start"
                    label={
                      tab.label
                    }
                    disableRipple
                    sx={{
                      minHeight:
                        40,
                      minWidth:
                        0,
                      px:
                        2,
                      borderRadius:
                        1.75,
                      color:
                        selected
                          ? 'primary.contrastText'
                          : 'primary.main',
                      bgcolor:
                        selected
                          ? 'primary.main'
                          : 'transparent',
                      fontWeight:
                        800,
                      textTransform:
                        'none',
                      transition:
                        'background-color 150ms ease, color 150ms ease, box-shadow 150ms ease',
                      '&:hover': {
                        bgcolor:
                          selected
                            ? 'primary.dark'
                            : 'action.hover',
                      },
                      '&.Mui-selected': {
                        color:
                          'primary.contrastText',
                      },
                    }}
                  />
                )
              },
            )
          }
        </Tabs>
      </Paper>
    </Stack>
  )
}