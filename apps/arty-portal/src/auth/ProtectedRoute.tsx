import {
  Box,
  CircularProgress,
} from '@mui/material'
import {
  Navigate,
  useLocation,
} from 'react-router-dom'
import type { ReactNode } from 'react'

import { useArtySession } from './ArtySessionContext'

export default function ProtectedRoute({
  children,
}: {
  children: ReactNode
}) {
  const {
    context,
    initializing,
  } = useArtySession()

  const location = useLocation()

  if (initializing) {
    return (
      <Box
        sx={{
          minHeight: '100vh',
          display: 'grid',
          placeItems: 'center',
        }}
      >
        <CircularProgress size={30} />
      </Box>
    )
  }

  if (!context) {
    return (
      <Navigate
        to="/login"
        replace
        state={{
          from:
            `${location.pathname}${location.search}${location.hash}`,
        }}
      />
    )
  }

  return children
}

