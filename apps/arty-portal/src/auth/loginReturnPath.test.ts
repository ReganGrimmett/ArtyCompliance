import {
  describe,
  expect,
  test,
} from 'vitest'

import {
  loginPathFor,
  readLoginReturnPath,
  safeLoginReturnPath,
} from './loginReturnPath'

describe('login return paths', () => {
  test('preserves a same-origin evidence deep link', () => {
    const route =
      '/artifacts/artifact-1?tab=versions&versionId=version-7#evidence'

    const login =
      loginPathFor(route)

    expect(login)
      .toBe(`/login?returnTo=${encodeURIComponent(route)}`)

    expect(
      readLoginReturnPath(
        login.slice('/login'.length),
      ),
    ).toBe(route)
  })

  test.each([
    null,
    '',
    'https://example.com/evidence',
    '//example.com/evidence',
    '/login',
    '/login?returnTo=%2Fdashboard',
  ])('rejects unsafe or recursive destinations: %s', value => {
    expect(safeLoginReturnPath(value))
      .toBeNull()
  })
})
