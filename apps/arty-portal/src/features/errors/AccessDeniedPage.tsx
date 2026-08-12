import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  Stack,
  Typography,
} from '@mui/material'

import LockOutlinedIcon from '@mui/icons-material/LockOutlined'

import {
  useLocation,
  useNavigate,
} from 'react-router-dom'

import {
  useArtySession,
} from '../../auth/ArtySessionContext'

type AccessDeniedState = {
  from?: string
}

export default function AccessDeniedPage() {
  const navigate =
    useNavigate()

  const location =
    useLocation()

  const {
    context,
  } = useArtySession()

  const state =
    location.state as
      AccessDeniedState | null

  return (
    <Box
      sx={{
        maxWidth: 760,
        mx: 'auto',
        py: {
          xs: 3,
          md: 7,
        },
      }}
    >
      <Card>
        <CardContent
          sx={{
            p: {
              xs: 3,
              md: 4,
            },
          }}
        >
          <Stack spacing={3}>
            <Box
              sx={{
                width: 52,
                height: 52,
                display: 'grid',
                placeItems: 'center',
                borderRadius: 3,
                color: 'primary.main',
                bgcolor: 'action.hover',
              }}
            >
              <LockOutlinedIcon />
            </Box>

            <Box>
              <Typography
                variant="h4"
                sx={{ mb: 1 }}
              >
                Access restricted
              </Typography>

              <Typography
                color="text.secondary"
              >
                Your current workspace
                permissions do not allow
                access to this page.
              </Typography>
            </Box>

            {context && (
              <Alert severity="info">
                Active workspace:{' '}
                {
                  context
                    .targetOrganizationName
                }.
                {' '}
                Current role:{' '}
                {context.role}.
              </Alert>
            )}

            {state?.from && (
              <Typography
                variant="body2"
                color="text.secondary"
              >
                Requested location:{' '}
                {state.from}
              </Typography>
            )}

            <Button
              variant="contained"
              onClick={() =>
                navigate(
                  '/dashboard',
                  {
                    replace: true,
                  },
                )
              }
              sx={{
                alignSelf: 'flex-start',
              }}
            >
              Return to dashboard
            </Button>
          </Stack>
        </CardContent>
      </Card>
    </Box>
  )
}