import {
  resolveGovernedRichTextCommandsForProfile,
} from './GovernedRichTextToolbarCommandRegistry'

import type {
  GovernedRichTextCommandId,
  GovernedRichTextToolbarProfileId,
} from './GovernedRichTextToolbarCommandRegistry'

export type {
  GovernedRichTextCommandId,
  GovernedRichTextToolbarProfileId,
} from './GovernedRichTextToolbarCommandRegistry'

export type GovernedRichTextToolbarProfile = {
  id:
    GovernedRichTextToolbarProfileId

  commands:
    readonly GovernedRichTextCommandId[]
}

export const governedRichTextToolbarProfiles:
  Record<
    GovernedRichTextToolbarProfileId,
    GovernedRichTextToolbarProfile
  > = {
    fullDocument: {
      id:
        'fullDocument',

      commands:
        resolveGovernedRichTextCommandsForProfile(
          'fullDocument',
        ),
    },

    enterpriseNarrative: {
      id:
        'enterpriseNarrative',

      commands:
        resolveGovernedRichTextCommandsForProfile(
          'enterpriseNarrative',
        ),
    },

    compactNarrative: {
      id:
        'compactNarrative',

      commands:
        resolveGovernedRichTextCommandsForProfile(
          'compactNarrative',
        ),
    },
  }

export function resolveGovernedRichTextToolbarProfile(
  profile:
    GovernedRichTextToolbarProfileId |
    undefined,
) {
  return governedRichTextToolbarProfiles[
    profile ??
    'enterpriseNarrative'
  ]
}
