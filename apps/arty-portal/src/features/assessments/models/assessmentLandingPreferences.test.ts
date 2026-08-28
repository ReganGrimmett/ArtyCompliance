import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  defaultAssessmentLandingPreferences,
  readAssessmentLandingPreferences,
  writeAssessmentLandingPreferences,
} from './assessmentLandingPreferences'

function createStorage() {
  const values =
    new Map<string, string>()

  return {
    values,

    storage: {
      getItem:
        (key: string) =>
          values.get(key) ??
          null,

      setItem:
        (
          key: string,
          value: string,
        ) => {
          values.set(
            key,
            value,
          )
        },
    },
  }
}

describe(
  'assessment landing preferences',
  () => {
    it(
      'uses enterprise defaults when no preference exists',
      () => {
        const {
          storage,
        } =
          createStorage()

        expect(
          readAssessmentLandingPreferences(
            'organization-a',
            storage,
          ),
        ).toEqual(
          defaultAssessmentLandingPreferences,
        )
      },
    )

    it(
      'persists list-card mode and card density per organization',
      () => {
        const {
          storage,
        } =
          createStorage()

        writeAssessmentLandingPreferences(
          'organization-a',
          {
            viewMode:
              'card',
            cardSize:
              'large',
          },
          storage,
        )

        expect(
          readAssessmentLandingPreferences(
            'organization-a',
            storage,
          ),
        ).toEqual({
          viewMode:
            'card',
          cardSize:
            'large',
        })

        expect(
          readAssessmentLandingPreferences(
            'organization-b',
            storage,
          ),
        ).toEqual(
          defaultAssessmentLandingPreferences,
        )
      },
    )

    it(
      'fails closed to supported preference values',
      () => {
        const {
          storage,
        } =
          createStorage()

        storage.setItem(
          'arty:assessment-landing:organization-a:presentation',
          JSON.stringify({
            viewMode:
              'unsupported',
            cardSize:
              'gigantic',
          }),
        )

        expect(
          readAssessmentLandingPreferences(
            'organization-a',
            storage,
          ),
        ).toEqual(
          defaultAssessmentLandingPreferences,
        )
      },
    )
  },
)