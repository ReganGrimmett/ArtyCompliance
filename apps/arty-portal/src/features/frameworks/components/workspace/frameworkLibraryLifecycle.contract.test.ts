import {
  describe,
  expect,
  it,
} from 'vitest'

import workspaceSource from './FrameworkWorkspacePage.tsx?raw'
import landingSource from './FrameworkLibraryLanding.tsx?raw'
import viewModelSource from './FrameworkLibraryViewModel.ts?raw'
import lifecycleSource from './FrameworkLifecycleSettings.tsx?raw'
import apiSource from '../../../../services/api/frameworks.ts?raw'
import routerSource from '../../../../app/router.tsx?raw'

describe(
  'Framework Library and lifecycle',
  () => {
    it(
      'uses Frameworks as a true unselected landing route',
      () => {
        expect(
          routerSource,
        ).toContain(
          "path: 'frameworks'",
        )

        expect(
          workspaceSource,
        ).toContain(
          '<FrameworkLibraryLanding',
        )

        expect(
          workspaceSource,
        ).not.toContain(
          'registry[0] ??',
        )
      },
    )

    it(
      'supports Search plus Table and Card views',
      () => {
        expect(
          landingSource,
        ).toContain(
          'Search Frameworks',
        )

        expect(
          landingSource,
        ).toContain(
          "'table'",
        )

        expect(
          landingSource,
        ).toContain(
          "'card'",
        )

        expect(
          landingSource,
        ).toContain(
          'framework-library-table',
        )

        expect(
          landingSource,
        ).toContain(
          'framework-library-card-grid',
        )
      },
    )

    it(
      'supports Small Medium and Large card sizing',
      () => {
        expect(
          viewModelSource,
        ).toContain(
          'FrameworkLibraryCardDensity',
        )

        for (
          const density
          of [
            'small',
            'medium',
            'large',
          ]
        ) {
          expect(
            viewModelSource,
          ).toContain(
            `'${density}'`,
          )

          expect(
            landingSource,
          ).toContain(
            `value="${density}"`,
          )
        }
      },
    )
    it(
      'supports lifecycle source and sort controls',
      () => {
        for (
          const value
          of [
            'active',
            'archived',
            'all',
            'managed',
            'organization',
            'name-asc',
            'updated-desc',
          ]
        ) {
          expect(
            landingSource,
          ).toContain(
            `'${value}'`,
          )
        }
      },
    )

    it(
      'uses one canonical lifecycle Settings surface with no embedded legacy builder',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          '<FrameworkLifecycleSettings',
        )

        expect(
          workspaceSource,
        ).not.toContain(
          '<FrameworksPage',
        )

        expect(
          lifecycleSource,
        ).toContain(
          'FrameworkDeletionPanel',
        )
      },
    )

    it(
      'supports governed archive and unarchive operations',
      () => {
        expect(
          apiSource,
        ).toContain(
          'unarchiveFramework',
        )

        expect(
          apiSource,
        ).toContain(
          '/unarchive',
        )

        expect(
          lifecycleSource,
        ).toContain(
          'Archive Framework',
        )

        expect(
          lifecycleSource,
        ).toContain(
          'Unarchive Framework',
        )
      },
    )
  },
)