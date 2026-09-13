import {
  describe,
  expect,
  it,
} from 'vitest'

import launcherSource
  from './AssessmentControlMapLauncher.tsx?raw'

describe(
  'Assessment Control Map persistent launcher',
  () => {
    it(
      'uses the approved floating pill Control Map action',
      () => {
        expect(
          launcherSource,
        ).toContain(
          'Control Map',
        )

        expect(
          launcherSource,
        ).toContain(
          "position:",
        )

        expect(
          launcherSource,
        ).toContain(
          "'fixed'",
        )

        expect(
          launcherSource,
        ).toContain(
          'borderRadius:',
        )

        expect(
          launcherSource,
        ).toContain(
          '999',
        )
      },
    )

    it(
      'opens through a callback without route navigation',
      () => {
        expect(
          launcherSource,
        ).toContain(
          'onClick={',
        )

        expect(
          launcherSource,
        ).toContain(
          'onOpen',
        )

        expect(
          launcherSource,
        ).not.toContain(
          'useNavigate',
        )

        expect(
          launcherSource,
        ).not.toContain(
          'href=',
        )
      },
    )

    it(
      'is accessible and can fail closed when disabled',
      () => {
        expect(
          launcherSource,
        ).toContain(
          'aria-label="Open Assessment Control Map"',
        )

        expect(
          launcherSource,
        ).toContain(
          'disabled={',
        )

        expect(
          launcherSource,
        ).toContain(
          'disabled = false',
        )
      },
    )
  },
)