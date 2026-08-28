import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  buildStartCleanAssessmentRequest,
  createDefaultAssessmentForm,
} from './assessmentCreateModel'

describe(
  'assessment create model',
  () => {
    it(
      'provides the approved start clean defaults',
      () => {
        expect(
          createDefaultAssessmentForm(),
        ).toEqual({
          name: '',
          description: '',
          frameworkId: '',
          assessmentType: 'Gap',
          status: 'Scheduled',
          assessmentDate: '',
        })
      },
    )

    it(
      'builds a deterministic start clean request',
      () => {
        const request =
          buildStartCleanAssessmentRequest(
            {
              name:
                '  2026 CMMC Assessment  ',
              description:
                '  Certification scope  ',
              frameworkId:
                'framework-1',
              assessmentType:
                ' Official ',
              status:
                ' Scheduled ',
              assessmentDate:
                '2026-09-15',
            },
            {
              frameworkId:
                'framework-1',
              frameworkVersionId:
                'framework-version-1',
              frameworkName:
                ' CMMC ',
              level:
                ' 2 ',
              revision:
                ' Rev 2 ',
            },
          )

        expect(
          request,
        ).toMatchObject({
          name:
            '2026 CMMC Assessment',
          description:
            'Certification scope',
          frameworkId:
            'framework-1',
          frameworkVersionId:
            'framework-version-1',
          framework:
            'CMMC',
          level:
            '2',
          revision:
            'Rev 2',
          assessmentType:
            'Official',
          status:
            'Scheduled',
          assessmentDate:
            '2026-09-15T00:00:00.000Z',
          creationMode:
            'StartClean',
          sourceTemplateId:
            null,
          sourceTemplateVersionId:
            null,
          sourceAssessmentId:
            null,
          previousAssessment:
            null,
          teamMembers:
            null,
          customFields:
            null,
        })
      },
    )

    it(
      'normalizes optional create values',
      () => {
        const request =
          buildStartCleanAssessmentRequest(
            {
              ...createDefaultAssessmentForm(),
              name:
                'Assessment',
              frameworkId:
                'framework-1',
            },
            {
              frameworkId:
                'framework-1',
              frameworkVersionId:
                'framework-version-1',
              frameworkName:
                'CMMC',
              level:
                '2',
              revision:
                'Rev 2',
            },
          )

        expect(
          request.description,
        ).toBeNull()

        expect(
          request.assessmentDate,
        ).toBeNull()
      },
    )

    it(
      'rejects an invalid calendar date',
      () => {
        expect(
          () =>
            buildStartCleanAssessmentRequest(
              {
                ...createDefaultAssessmentForm(),
                name:
                  'Assessment',
                frameworkId:
                  'framework-1',
                assessmentDate:
                  '2026-02-31',
              },
              {
                frameworkId:
                  'framework-1',
                frameworkVersionId:
                  'framework-version-1',
                frameworkName:
                  'CMMC',
                level:
                  '2',
                revision:
                  'Rev 2',
              },
            ),
        ).toThrow(
          'Assessment date must be a valid calendar date.',
        )
      },
    )

    it(
      'rejects unsupported assessment types',
      () => {
        expect(
          () =>
            buildStartCleanAssessmentRequest(
              {
                ...createDefaultAssessmentForm(),
                name:
                  'Assessment',
                frameworkId:
                  'framework-1',
                assessmentType:
                  'Certification',
              },
              {
                frameworkId:
                  'framework-1',
                frameworkVersionId:
                  'framework-version-1',
                frameworkName:
                  'CMMC',
                level:
                  '2',
                revision:
                  'Rev 2',
              },
            ),
        ).toThrow(
          'Assessment type must be Gap, Mock, Official, or Self-Assessment.',
        )
      },
    )
    it(
      'fails closed when framework selection changes before creation',
      () => {
        expect(
          () =>
            buildStartCleanAssessmentRequest(
              {
                ...createDefaultAssessmentForm(),
                name:
                  'Assessment',
                frameworkId:
                  'framework-a',
              },
              {
                frameworkId:
                  'framework-b',
                frameworkVersionId:
                  'framework-version-1',
                frameworkName:
                  'CMMC',
                level:
                  '2',
                revision:
                  'Rev 2',
              },
            ),
        ).toThrow(
          'The selected framework changed before assessment creation.',
        )
      },
    )
  },
)