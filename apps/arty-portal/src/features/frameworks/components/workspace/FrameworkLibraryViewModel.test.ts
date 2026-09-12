import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  defaultFrameworkLibraryColumnIds,
  frameworkLibrarySavedViews,
  normalizeFrameworkLibraryPresentationPreference,
} from './FrameworkLibraryViewModel'

describe(
  'Framework Library view model',
  () => {
    it(
      'defines all canonical table columns',
      () => {
        expect(
          defaultFrameworkLibraryColumnIds,
        ).toEqual([
          'framework',
          'code',
          'source',
          'lifecycle',
          'updated',
        ])
      },
    )

    it(
      'normalizes valid presentation preferences',
      () => {
        expect(
          normalizeFrameworkLibraryPresentationPreference({
            viewMode:
              'card',
            density:
              'large',
            visibleColumns: [
              'framework',
              'code',
            ],
          }),
        ).toEqual({
          viewMode:
            'card',
          density:
            'large',
          visibleColumns: [
            'framework',
            'code',
          ],
        })
      },
    )

    it(
      'removes duplicate and unknown columns',
      () => {
        expect(
          normalizeFrameworkLibraryPresentationPreference({
            viewMode:
              'table',
            density:
              'medium',
            visibleColumns: [
              'framework',
              'framework',
              'bogus',
              'updated',
            ],
          }).visibleColumns,
        ).toEqual([
          'framework',
          'updated',
        ])
      },
    )

    it(
      'falls back when presentation preferences are invalid',
      () => {
        const value =
          normalizeFrameworkLibraryPresentationPreference({
            viewMode:
              'bogus',
            density:
              'bogus',
            visibleColumns:
              [],
          })

        expect(
          value.viewMode,
        ).toBe(
          'table',
        )

        expect(
          value.density,
        ).toBe(
          'medium',
        )

        expect(
          value.visibleColumns,
        ).toEqual(
          defaultFrameworkLibraryColumnIds,
        )
      },
    )

    it(
      'provides distinct organization managed archived and all saved views',
      () => {
        expect(
          frameworkLibrarySavedViews.map(
            view =>
              view.id,
          ),
        ).toEqual([
          'active',
          'organization-active',
          'arty-managed',
          'archived',
          'all',
        ])

        expect(
          frameworkLibrarySavedViews.find(
            view =>
              view.id ===
              'organization-active',
          )?.source,
        ).toBe(
          'organization',
        )

        expect(
          frameworkLibrarySavedViews.find(
            view =>
              view.id ===
              'archived',
          )?.lifecycle,
        ).toBe(
          'archived',
        )
      },
    )
  },
)