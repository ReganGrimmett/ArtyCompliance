import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  buildReplaceAssessmentPointsOfContactRequest,
  createArtyUserContactOption,
  createStoredContactOption,
  mergeAssessmentContactOptions,
  replaceDraftSelection,
  setPrimaryAssessmentContact,
} from './assessmentPointOfContactModel'

describe(
  'assessment point of contact model',
  () => {
    it(
      'keeps Arty users and stored contacts as separate sources',
      () => {
        const user =
          createArtyUserContactOption({
            userId:
              'user-1',
            displayName:
              'Jane User',
            email:
              'jane@example.com',
          })

        const contact =
          createStoredContactOption({
            id:
              'contact-1',
            organizationId:
              'organization-1',
            displayName:
              'John Contact',
            email:
              null,
            phone:
              null,
            title:
              'Security Lead',
            isActive:
              true,
            concurrencyToken:
              'token',
          })

        expect(
          user,
        ).toMatchObject({
          source:
            'ArtyUser',
          artyUserId:
            'user-1',
          organizationContactId:
            null,
        })

        expect(
          contact,
        ).toMatchObject({
          source:
            'StoredContact',
          artyUserId:
            null,
          organizationContactId:
            'contact-1',
        })
      },
    )

    it(
      'deduplicates contact options',
      () => {
        const option =
          createArtyUserContactOption({
            userId:
              'user-1',
            displayName:
              'Jane User',
            email:
              null,
          })

        expect(
          mergeAssessmentContactOptions([
            option,
            option,
          ]),
        ).toHaveLength(
          1,
        )
      },
    )

    it(
      'makes a single selected contact primary',
      () => {
        const option =
          createArtyUserContactOption({
            userId:
              'user-1',
            displayName:
              'Jane User',
            email:
              null,
          })

        const result =
          replaceDraftSelection(
            [],
            [
              option,
            ],
          )

        expect(
          result[0].isPrimary,
        ).toBe(
          true,
        )
      },
    )

    it(
      'moves primary designation between contacts',
      () => {
        const result =
          setPrimaryAssessmentContact(
            [
              {
                key:
                  'user:user-1',
                source:
                  'ArtyUser',
                artyUserId:
                  'user-1',
                organizationContactId:
                  null,
                displayName:
                  'Jane User',
                email:
                  null,
                phone:
                  null,
                title:
                  null,
                isPrimary:
                  true,
              },
              {
                key:
                  'contact:contact-1',
                source:
                  'StoredContact',
                artyUserId:
                  null,
                organizationContactId:
                  'contact-1',
                displayName:
                  'John Contact',
                email:
                  null,
                phone:
                  null,
                title:
                  null,
                isPrimary:
                  false,
              },
            ],
            'contact:contact-1',
          )

        expect(
          result.filter(
            item =>
              item.isPrimary,
          ),
        ).toHaveLength(
          1,
        )

        expect(
          result[1].isPrimary,
        ).toBe(
          true,
        )
      },
    )

    it(
      'preserves assessment concurrency when saving',
      () => {
        const request =
          buildReplaceAssessmentPointsOfContactRequest(
            {
              assessmentId:
                'assessment-1',
              pointsOfContact:
                [],
              versionNumber:
                4,
              concurrencyToken:
                'assessment-token',
            },
            [
              {
                key:
                  'user:user-1',
                source:
                  'ArtyUser',
                artyUserId:
                  'user-1',
                organizationContactId:
                  null,
                displayName:
                  'Jane User',
                email:
                  null,
                phone:
                  null,
                title:
                  null,
                isPrimary:
                  true,
              },
            ],
          )

        expect(
          request.expectedConcurrencyToken,
        ).toBe(
          'assessment-token',
        )
      },
    )
  },
)