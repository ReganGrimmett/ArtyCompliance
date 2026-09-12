import {
  describe,
  expect,
  it,
} from 'vitest'

import landingSource from './FrameworkLibraryLanding.tsx?raw'
import workspaceSource from './FrameworkWorkspacePage.tsx?raw'
import importDialogSource from './FrameworkLibraryImportDialog.tsx?raw'
import viewModelSource from './FrameworkLibraryViewModel.ts?raw'
import apiSource from '../../../../services/api/frameworks.ts?raw'

describe(
  'Framework Library completion',
  () => {
    it(
      'provides Saved Views and Columns controls',
      () => {
        expect(
          landingSource,
        ).toContain(
          'Saved Views',
        )

        expect(
          landingSource,
        ).toContain(
          'Columns',
        )

        expect(
          landingSource,
        ).toContain(
          'framework-library-columns',
        )
      },
    )

    it(
      'renders table columns from visibility state',
      () => {
        for (
          const column
          of [
            'framework',
            'code',
            'source',
            'lifecycle',
            'updated',
          ]
        ) {
          expect(
            landingSource,
          ).toContain(
            `shows(\n                      '${column}',`,
          )
        }
      },
    )

    it(
      'integrates governed Import Framework from the canonical landing',
      () => {
        expect(
          landingSource,
        ).toContain(
          'Import Framework',
        )

        expect(
          workspaceSource,
        ).toContain(
          '<FrameworkLibraryImportDialog',
        )

        expect(
          workspaceSource,
        ).toContain(
          'setImportFrameworkOpen',
        )
      },
    )

    it(
      'uses JSON-only draft import with a downloadable template',
      () => {
        expect(
          importDialogSource,
        ).toContain(
          'accept=".json,application/json"',
        )

        expect(
          importDialogSource,
        ).toContain(
          'Download JSON Template',
        )

        expect(
          importDialogSource,
        ).toContain(
          'Publishing remains a separate',
        )
      },
    )

    it(
      'uses the atomic Framework import API and named saved-view model',
      () => {
        expect(
          apiSource,
        ).toContain(
          'export async function importFramework(',
        )

        expect(
          apiSource,
        ).toContain(
          '/import`',
        )

        expect(
          viewModelSource,
        ).toContain(
          'frameworkLibrarySavedViews',
        )
      },
    )
  },
)