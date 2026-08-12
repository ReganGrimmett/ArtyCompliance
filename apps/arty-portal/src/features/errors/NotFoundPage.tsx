import {
  Box,
  Button,
  Card,
  CardContent,
  Stack,
  Typography,
} from '@mui/material'

import SearchOffRoundedIcon from '@mui/icons-material/SearchOffRounded'

import {
  useNavigate,
} from 'react-router-dom'

export default function NotFoundPage() {
  const navigate =
    useNavigate()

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
              <SearchOffRoundedIcon />
            </Box>

            <Box>
              <Typography
                variant="h4"
                sx={{ mb: 1 }}
              >
                Page not found
              </Typography>

              <Typography
                color="text.secondary"
              >
                The requested workspace
                page does not exist or is
                no longer available.
              </Typography>
            </Box>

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