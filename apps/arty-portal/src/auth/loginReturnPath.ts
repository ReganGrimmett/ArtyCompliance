const loginPath = '/login'

export function safeLoginReturnPath(
  value: string | null | undefined,
): string | null {
  if (
    !value ||
    !value.startsWith('/') ||
    value.startsWith('//')
  ) {
    return null
  }

  try {
    const origin =
      'https://arty.invalid'

    const parsed =
      new URL(value, origin)

    if (
      parsed.origin !== origin ||
      parsed.pathname === loginPath
    ) {
      return null
    }

    return `${parsed.pathname}${parsed.search}${parsed.hash}`
  } catch {
    return null
  }
}

export function loginPathFor(
  returnTo: string,
): string {
  const safe =
    safeLoginReturnPath(returnTo)

  return safe
    ? `${loginPath}?returnTo=${encodeURIComponent(safe)}`
    : loginPath
}

export function readLoginReturnPath(
  search: string,
): string | null {
  return safeLoginReturnPath(
    new URLSearchParams(search)
      .get('returnTo'),
  )
}
