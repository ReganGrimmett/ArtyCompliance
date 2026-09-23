import type { ReactNode } from 'react'

import {
  Box,
  Card,
  CardActionArea,
  CardContent,
  Stack,
  Typography,
} from '@mui/material'

import {
  useNavigate,
} from 'react-router-dom'

import SettingHelp, {
  type SettingHelpMetadata,
} from '../../../../components/settings/SettingHelp'

type Props = {
  label: string
  value: number | null
  path: string | null
  help: SettingHelpMetadata
  children?: ReactNode
}

export default function ComplianceOperationsMetricCard({
  label,
  value,
  path,
  help,
  children,
}: Props) {
  const navigate =
    useNavigate()

  const available =
    value !== null &&
    path !== null

  return (
    <Card
      variant="outlined"
      sx={{
        minWidth: 0,
        height: '100%',
      }}
    >
      <CardContent
        sx={{
          height: '100%',
          display: 'flex',
          flexDirection: 'column',
          gap: 1,
        }}
      >
        <Stack
          direction="row"
          spacing={1}
          sx={{
            alignItems: 'center',
            justifyContent: 'space-between',
            minWidth: 0,
          }}
        >
          <Typography
            component="h3"
            variant="overline"
            color="text.secondary"
            sx={{
              fontWeight: 700,
            }}
          >
            {label}
          </Typography>

          <SettingHelp
            metadata={help}
          />
        </Stack>

        <CardActionArea
          disabled={!available}
          aria-label={
            available
              ? `Open ${label} inventory`
              : `${label} unavailable`
          }
          onClick={() => {
            if (path) {
              navigate(path)
            }
          }}
          sx={{
            borderRadius: 1,
            flex: 1,
            minHeight: 56,
            px: 0,
            py: 0.5,
            display: 'flex',
            alignItems: 'flex-start',
            justifyContent: 'flex-start',
          }}
        >
          {value === null ? (
            <Typography
              component="p"
              variant="body2"
              color="text.secondary"
              sx={{
                fontWeight: 650,
              }}
            >
              Restricted
            </Typography>
          ) : (
            <Typography
              component="p"
              variant="h4"
              sx={{
                fontWeight: 800,
                lineHeight: 1.15,
              }}
            >
              {value.toLocaleString()}
            </Typography>
          )}
        </CardActionArea>

        {children && (
          <Box
            sx={{
              mt: 'auto',
            }}
          >
            {children}
          </Box>
        )}
      </CardContent>
    </Card>
  )
}