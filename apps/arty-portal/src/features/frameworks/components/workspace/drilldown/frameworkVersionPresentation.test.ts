import {
  describe,
  expect,
  it,
} from 'vitest'

import type {
  FrameworkDetail,
  FrameworkVersionSummary,
} from '../../../../../services/api/frameworks'

import {
  frameworkVersionPresentation,
  frameworkVersionSelectorLabel,
  orderedFrameworkVersionPresentations,
} from './frameworkVersionPresentation'

function version(
  id: string,
  status: string,
  publishedAtUtc: string,
): FrameworkVersionSummary {
  return {
    id,
    versionLabel:
      id,
    revision:
      'Rev 2',
    level:
      'Level 2',
    profile:
      null,
    status,
    concurrencyToken:
      `${id}-token`,
    createdAtUtc:
      publishedAtUtc,
    publishedAtUtc:
      status ===
        'Draft'
        ? null
        : publishedAtUtc,
  }
}

function framework():
  FrameworkDetail {
  return {
    id:
      'framework',
    code:
      'CMMC-L2-R2',
    name:
      'CMMC Level 2 - Rev. 2',
    description:
      null,
    layer:
      'Authoritative',
    originOrganizationId:
      'organization',
    currentPublishedVersionId:
      'current',
    isArchived:
      false,
    concurrencyToken:
      'framework-token',
    createdByUserId:
      'system',
    updatedByUserId:
      null,
    createdAtUtc:
      '2026-08-01T00:00:00Z',
    updatedAtUtc:
      null,
    versions: [
      version(
        'historical',
        'Published',
        '2026-07-01T00:00:00Z',
      ),
      version(
        'superseded',
        'Published',
        '2026-08-01T00:00:00Z',
      ),
      version(
        'current',
        'Published',
        '2026-09-01T00:00:00Z',
      ),
    ],
  }
}

describe(
  'Framework Version presentation',
  () => {
    it(
      'marks the current published pointer as Current',
      () => {
        const subject =
          framework()

        expect(
          frameworkVersionPresentation(
            subject,
            subject.versions[2],
          ).state,
        ).toBe(
          'Current',
        )
      },
    )

    it(
      'marks the newest prior published version as Superseded',
      () => {
        const subject =
          framework()

        expect(
          frameworkVersionPresentation(
            subject,
            subject.versions[1],
          ).state,
        ).toBe(
          'Superseded',
        )
      },
    )

    it(
      'marks older published predecessors as Historical',
      () => {
        const subject =
          framework()

        expect(
          frameworkVersionPresentation(
            subject,
            subject.versions[0],
          ).state,
        ).toBe(
          'Historical',
        )
      },
    )

    it(
      'preserves Draft and Archived lifecycle presentation',
      () => {
        const subject =
          framework()

        expect(
          frameworkVersionPresentation(
            subject,
            version(
              'draft',
              'Draft',
              '2026-10-01T00:00:00Z',
            ),
          ).state,
        ).toBe(
          'Draft',
        )

        expect(
          frameworkVersionPresentation(
            subject,
            version(
              'archived',
              'Archived',
              '2026-06-01T00:00:00Z',
            ),
          ).state,
        ).toBe(
          'Archived',
        )
      },
    )

    it(
      'orders the current version first and predecessors newest first',
      () => {
        const subject =
          framework()

        expect(
          orderedFrameworkVersionPresentations(
            subject,
          ).map(
            item =>
              item.presentation.state,
          ),
        ).toEqual([
          'Current',
          'Superseded',
          'Historical',
        ])
      },
    )

    it(
      'uses derived lifecycle labels in the Framework Version selector',
      () => {
        const subject =
          framework()

        expect(
          frameworkVersionSelectorLabel(
            subject,
            subject.versions[1],
          ),
        ).toBe(
          'superseded (Superseded)',
        )

        expect(
          frameworkVersionSelectorLabel(
            subject,
            subject.versions[0],
          ),
        ).toBe(
          'historical (Historical)',
        )
      },
    )
  },
)