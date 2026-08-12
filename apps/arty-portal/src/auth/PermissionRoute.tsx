import type {
  ReactNode,
} from 'react'

import {
  Navigate,
  useLocation,
} from 'react-router-dom'

import {
  useArtySession,
} from './ArtySessionContext'

import {
  hasPermission,
  type ArtyPermission,
} from './permissions'

export default function PermissionRoute({
  permission,
  children,
}: {
  permission: ArtyPermission
  children: ReactNode
}) {
  const {
    context,
  } = useArtySession()

  const location =
    useLocation()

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

  if (
    !hasPermission(
      context.permissions,
      permission,
    )
  ) {
    return (
      <Navigate
        to="/access-denied"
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