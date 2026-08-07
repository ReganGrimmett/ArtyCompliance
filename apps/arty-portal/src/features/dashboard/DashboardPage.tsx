import { useEffect, useState } from 'react'
import {
  Alert,
  Box,
  CircularProgress,
  Typography,
} from '@mui/material'

import { getHealth, type HealthResponse } from '../../services/api/health'

export default function DashboardPage() {
  const [health, setHealth] = useState<HealthResponse | null>(null)
  const [error, setError] = useState(false)
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    async function checkApiHealth() {
      try {
        const result = await getHealth()
        setHealth(result)
      } catch {
        setError(true)
      } finally {
        setLoading(false)
      }
    }

    checkApiHealth()
  }, [])

  return (
    <>
      <Typography variant="h4" gutterBottom>
        Dashboard
      </Typography>

      <Typography color="text.secondary" sx={{ mb: 3 }}>
        Welcome to your ArtyCompliance workspace.
      </Typography>

      <Box>
        <Typography variant="h6" gutterBottom>
          System Status
        </Typography>

        {loading && <CircularProgress size={24} />}

        {!loading && health && (
          <Alert severity="success">
            {health.service} is {health.status}
          </Alert>
        )}

        {!loading && error && (
          <Alert severity="error">
            Unable to connect to Arty.Api
          </Alert>
        )}
      </Box>
    </>
  )
}