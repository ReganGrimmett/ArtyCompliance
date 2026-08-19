import {
  describe,
  expect,
  it,
  vi,
} from 'vitest'

import type {
  FrameworkDetail,
  FrameworkNodeInput,
  FrameworkVersionDetail,
} from '../../services/api/frameworks'

import {
  frameworkNodeIndent,
  frameworkNodeLabel,
  hasAssessmentObjectives,
  resolvePreferredFrameworkVersion,
  summarizeFrameworkNodes,
} from './frameworkCmmcPresentationModel'

function detail():
  FrameworkDetail {
  return {
    id: 'framework-1',
    code: 'CMMC-L2-R2',
    name: 'CMMC Level 2',
    description: null,
    layer: 'Authoritative',
    originOrganizationId: 'org-1',
    currentPublishedVersionId:
      'legacy-version',
    isArchived: false,
    concurrencyToken: 'token',
    createdByUserId: 'user-1',
    updatedByUserId: null,
    createdAtUtc:
      '2026-08-01T00:00:00Z',
    updatedAtUtc: null,
    versions: [
      {
        id: 'objective-version',
        versionLabel:
          'Objective baseline',
        revision: '2',
        level: '2',
        profile: null,
        status: 'Published',
        concurrencyToken:
          'version-token-2',
        createdAtUtc:
          '2026-08-10T00:00:00Z',
        publishedAtUtc:
          '2026-08-10T00:00:00Z',
      },
      {
        id: 'legacy-version',
        versionLabel:
          'Legacy baseline',
        revision: '2',
        level: '2',
        profile: null,
        status: 'Published',
        concurrencyToken:
          'version-token-1',
        createdAtUtc:
          '2026-08-01T00:00:00Z',
        publishedAtUtc:
          '2026-08-01T00:00:00Z',
      },
    ],
  }
}

function version(
  id: string,
  objectiveCount: number,
): FrameworkVersionDetail {
  const nodes =
    Array.from(
      {
        length:
          objectiveCount,
      },
      (_, index) => ({
        id:
          `objective-id-${index}`,
        logicalNodeId:
          `objective-logical-${index}`,
        parentNodeId:
          'requirement-id',
        key:
          `objective-${index}`,
        canonicalType:
          'Objective',
        displayType:
          'Assessment Objective',
        code:
          `3.1.1[${String.fromCharCode(
            97 + index,
          )}]`,
        title:
          `Objective ${index}`,
        description: null,
        guidance: null,
        sortOrder: index,
        isAssessable: true,
        isScoreBearing: false,
        allowNotApplicable: false,
        rollupFromChildren: false,
        inheritanceAllowed: false,
        isSupplemental: false,
      }),
    )

  return {
    id,
    frameworkId:
      'framework-1',
    versionLabel: id,
    revision: '2',
    level: '2',
    profile: null,
    status: 'Published',
    terminologyJson: null,
    concurrencyToken:
      `token-${id}`,
    createdByUserId:
      'user-1',
    updatedByUserId: null,
    publishedByUserId:
      'user-1',
    createdAtUtc:
      '2026-08-01T00:00:00Z',
    updatedAtUtc: null,
    publishedAtUtc:
      '2026-08-01T00:00:00Z',
    nodes,
    scoringProfile: null,
  }
}

function node(
  canonicalType: string,
): FrameworkNodeInput {
  return {
    key:
      canonicalType,
    parentKey: null,
    canonicalType,
    displayType:
      canonicalType,
    code:
      canonicalType,
    title:
      canonicalType,
    description: null,
    guidance: null,
    sortOrder: 0,
    isAssessable: false,
    isScoreBearing: false,
    inheritanceAllowed: false,
    isSupplemental: false,
    logicalNodeId: null,
    allowNotApplicable: false,
    rollupFromChildren: false,
  }
}

describe(
  'frameworkCmmcPresentationModel',
  () => {
    it(
      'detects objective-bearing framework versions',
      () => {
        expect(
          hasAssessmentObjectives(
            version(
              'version',
              2,
            ),
          ),
        ).toBe(true)

        expect(
          hasAssessmentObjectives(
            version(
              'version',
              0,
            ),
          ),
        ).toBe(false)
      },
    )

    it(
      'checks current CMMC version first but falls forward to an objective-bearing published version',
      async () => {
        const load =
          vi.fn(
            async (
              versionId: string,
            ) =>
              versionId ===
              'legacy-version'
                ? version(
                    versionId,
                    0,
                  )
                : version(
                    versionId,
                    3,
                  ),
          )

        const result =
          await resolvePreferredFrameworkVersion(
            detail(),
            load,
          )

        expect(
          result?.id,
        ).toBe(
          'objective-version',
        )

        expect(
          load.mock.calls.map(
            call => call[0],
          ),
        ).toEqual([
          'legacy-version',
          'objective-version',
        ])
      },
    )

    it(
      'counts domains controls and objectives independently',
      () => {
        expect(
          summarizeFrameworkNodes([
            node('Domain'),
            node('Requirement'),
            node('Requirement'),
            node('Objective'),
            node('Objective'),
            node('Objective'),
          ]),
        ).toEqual({
          domains: 1,
          controls: 2,
          objectives: 3,
          other: 0,
        })
      },
    )

    it(
      'uses progressive indentation by hierarchy depth',
      () => {
        expect(
          frameworkNodeIndent(0),
        ).toBe(0)

        expect(
          frameworkNodeIndent(1),
        ).toBe(3)

        expect(
          frameworkNodeIndent(2),
        ).toBe(6)
      },
    )

    it(
      'renders objective codes as bracket labels',
      () => {
        expect(
          frameworkNodeLabel({
            canonicalType:
              'Objective',
            code:
              '3.1.1[a]',
            title:
              'Verify authorized access.',
          }),
        ).toBe(
          '[a] - Verify authorized access.',
        )
      },
    )
  },
)
