import {
  describe,
  expect,
  it,
} from 'vitest'

import savedViewsSource
  from './ArtifactInventorySavedViews.ts?raw'

import landingSource
  from './ArtifactInventoryLandingSummary.tsx?raw'

import {
  resolveArtifactLifecyclePresentation,
} from './ArtifactInventoryLifecyclePresentation'

describe(
  'Organization Artifact publication lifecycle presentation',
  () => {
    it(
      'presents the governed publication states distinctly',
      () => {
        expect(
          resolveArtifactLifecyclePresentation(
            'Draft',
          ).color,
        ).toBe(
          'warning',
        )

        expect(
          resolveArtifactLifecyclePresentation(
            'Pending Approval',
          ).color,
        ).toBe(
          'info',
        )

        expect(
          resolveArtifactLifecyclePresentation(
            'Approved',
          ).color,
        ).toBe(
          'success',
        )

        expect(
          resolveArtifactLifecyclePresentation(
            'Changes Requested',
          ).color,
        ).toBe(
          'warning',
        )

        expect(
          resolveArtifactLifecyclePresentation(
            'Declined',
          ).color,
        ).toBe(
          'error',
        )
      },
    )

    it(
      'preserves Deleted and Archived as governance overrides',
      () => {
        expect(
          resolveArtifactLifecyclePresentation(
            'Approved',
            true,
            false,
          ).label,
        ).toBe(
          'Archived',
        )

        expect(
          resolveArtifactLifecyclePresentation(
            'Approved',
            true,
            true,
          ).label,
        ).toBe(
          'Deleted',
        )
      },
    )

    it(
      'uses Approved rather than obsolete Published saved-view semantics',
      () => {
        expect(
          savedViewsSource,
        ).toContain(
          'name:"Approved Artifacts"',
        )

        expect(
          savedViewsSource,
        ).toContain(
          'status:"Approved"',
        )

        expect(
          savedViewsSource,
        ).not.toContain(
          'status:"Published"',
        )
      },
    )

    it(
      'describes Draft as the unpublished publication working state',
      () => {
        expect(
          landingSource,
        ).toContain(
          'Draft publication state',
        )

        expect(
          landingSource,
        ).not.toContain(
          'canonical Pending working state',
        )
      },
    )
  },
)
