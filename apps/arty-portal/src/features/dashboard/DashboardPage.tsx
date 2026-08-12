import {
  Alert,
  Box,
  Card,
  CardContent,
  Chip,
  CircularProgress,
  LinearProgress,
  Stack,
  Typography,
} from '@mui/material'

import AssignmentRoundedIcon from '@mui/icons-material/AssignmentRounded'
import Inventory2RoundedIcon from '@mui/icons-material/Inventory2Rounded'
import FactCheckRoundedIcon from '@mui/icons-material/FactCheckRounded'
import TrendingUpRoundedIcon from '@mui/icons-material/TrendingUpRounded'
import AutoAwesomeRoundedIcon from '@mui/icons-material/AutoAwesomeRounded'
import CheckCircleRoundedIcon from '@mui/icons-material/CheckCircleRounded'

import { useEffect, useState } from 'react'

import {
  getHealth,
  type HealthResponse,
} from '../../services/api/health'
import { useArtySession } from '../../auth/ArtySessionContext'

const metrics = [
  {
    label: 'Assessments',
    value: '0',
    helper: 'Active assessments',
    icon: <AssignmentRoundedIcon />,
  },
  {
    label: 'Artifacts',
    value: '0',
    helper: 'Evidence items',
    icon: <Inventory2RoundedIcon />,
  },
  {
    label: 'Readiness',
    value: '\u2014',
    helper: 'Assessment readiness',
    icon: <TrendingUpRoundedIcon />,
  },
  {
    label: 'Open findings',
    value: '0',
    helper: 'Require attention',
    icon: <FactCheckRoundedIcon />,
  },
]

export default function DashboardPage() {
  const { context } = useArtySession()

  const [health, setHealth] =
    useState<HealthResponse | null>(null)

  const [healthError, setHealthError] =
    useState(false)

  const [loading, setLoading] =
    useState(true)

  useEffect(() => {
    async function loadHealth() {
      try {
        setHealth(await getHealth())
      } catch {
        setHealthError(true)
      } finally {
        setLoading(false)
      }
    }

    void loadHealth()
  }, [])

  return (
    <Stack spacing={3}>
      <Box>
        <Typography
          variant="h4"
          sx={{ mb: 0.7 }}
        >
          Good to see you.
        </Typography>

        <Typography color="text.secondary">
          Here is what is happening in{' '}
          {context
            ?.targetOrganizationName
            ?? 'your workspace'}.
        </Typography>
      </Box>

      <Card
        sx={{
          overflow: 'hidden',
          position: 'relative',
          color: '#fff',
          background:
            'linear-gradient(120deg, #202D77 0%, #4558E8 52%, #6758F5 100%)',
          border: 'none',
          '&::after': {
            content: '""',
            position: 'absolute',
            width: 320,
            height: 320,
            right: -90,
            top: -150,
            borderRadius: '50%',
            bgcolor:
              'rgba(255,255,255,0.08)',
          },
        }}
      >
        <CardContent
          sx={{
            p: {
              xs: 3,
              md: 4,
            },
            position: 'relative',
            zIndex: 1,
          }}
        >
          <Stack
            direction={{
              xs: 'column',
              md: 'row',
            }}
            style={{ justifyContent: 'space-between' }}
            spacing={3}
          >
            <Box>
              <Stack
                direction="row"
                spacing={1}
                style={{ alignItems: 'center' }}
                sx={{ mb: 2 }}
              >
                <AutoAwesomeRoundedIcon
                  fontSize="small"
                />

                <Typography
                  variant="overline"
                  sx={{
                    fontWeight: 700,
                    opacity: 0.8,
                  }}
                >
                  ARTY WORKSPACE
                </Typography>
              </Stack>

              <Typography
                variant="h5"
                sx={{
                  color: '#fff',
                  maxWidth: 590,
                }}
              >
                Your compliance workspace
                is ready.
              </Typography>

              <Typography
                sx={{
                  mt: 1.4,
                  color:
                    'rgba(255,255,255,0.72)',
                  maxWidth: 620,
                }}
              >
                Assessments, evidence,
                workflows, and automation
                will come together here as
                your environment grows.
              </Typography>
            </Box>

            <Chip
              icon={
                <CheckCircleRoundedIcon />
              }
              label="Secure context active"
              sx={{
                alignSelf: {
                  xs: 'flex-start',
                  md: 'center',
                },
                color: '#fff',
                bgcolor:
                  'rgba(255,255,255,0.13)',
                '& .MuiChip-icon': {
                  color: '#82E6D6',
                },
              }}
            />
          </Stack>
        </CardContent>
      </Card>

      <Box
        sx={{
          display: 'grid',
          gridTemplateColumns: {
            xs: '1fr',
            sm: 'repeat(2, 1fr)',
            xl: 'repeat(4, 1fr)',
          },
          gap: {
            xs: 2,
            md: 2.5,
            xl: 3,
          },
        }}
      >
        {metrics.map(metric => (
          <Card
            key={metric.label}
            sx={{
              minHeight: {
                xs: 150,
                md: 165,
                xl: 185,
              },
            }}
          >
            <CardContent
              sx={{
                p: {
                  xs: 2.5,
                  md: 3,
                  xl: 3.5,
                },
              }}
            >
              <Stack
                direction="row"
                style={{ justifyContent: 'space-between', alignItems: 'flex-start' }}
              >
                <Box>
                  <Typography
                    variant="body2"
                    color="text.secondary"
                  >
                    {metric.label}
                  </Typography>

                  <Typography
                    variant="h4"
                    sx={{
                      mt: 1,
                      mb: 0.5,
                    }}
                  >
                    {metric.value}
                  </Typography>

                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    {metric.helper}
                  </Typography>
                </Box>

                <Box
                  sx={{
                    width: 42,
                    height: 42,
                    display: 'grid',
                    placeItems: 'center',
                    borderRadius: 2.5,
                    color: 'primary.main',
                    bgcolor:
                      'action.hover',
                  }}
                >
                  {metric.icon}
                </Box>
              </Stack>
            </CardContent>
          </Card>
        ))}
      </Box>

      <Box
        sx={{
          display: 'grid',
          gridTemplateColumns: {
            xs: '1fr',
            lg: '1.35fr 0.65fr',
          },
          gap: {
            xs: 2,
            md: 2.5,
            xl: 3,
          },
        }}
      >
        <Card>
          <CardContent sx={{ p: 3 }}>
            <Typography variant="h6">
              Assessment readiness
            </Typography>

            <Typography
              color="text.secondary"
              variant="body2"
              sx={{ mt: 0.5 }}
            >
              Readiness scoring will appear
              here as controls and evidence
              are configured.
            </Typography>

            <Box sx={{ mt: 4 }}>
              <Stack
                direction="row"
                style={{ justifyContent: 'space-between' }}
                sx={{ mb: 1 }}
              >
                <Typography
                  variant="body2"
                  sx={{ fontWeight: 650 }}
                >
                  Overall readiness
                </Typography>

                <Typography
                  variant="body2"
                  color="text.secondary"
                >
                  Not calculated
                </Typography>
              </Stack>

              <LinearProgress
                variant="determinate"
                value={0}
                sx={{
                  height: 9,
                  borderRadius: 5,
                }}
              />
            </Box>
          </CardContent>
        </Card>

        <Card>
          <CardContent sx={{ p: 3 }}>
            <Typography variant="h6">
              Platform status
            </Typography>

            <Typography
              color="text.secondary"
              variant="body2"
              sx={{ mt: 0.5, mb: 3 }}
            >
              Arty service connectivity
            </Typography>

            {loading && (
              <CircularProgress size={24} />
            )}

            {!loading && health && (
              <Alert severity="success">
                {health.service} is{' '}
                {health.status}
              </Alert>
            )}

            {!loading && healthError && (
              <Alert severity="error">
                Unable to connect to Arty.Api
              </Alert>
            )}
          </CardContent>
        </Card>
      </Box>
    </Stack>
  )
}
