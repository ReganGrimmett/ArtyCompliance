import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './AssessmentRequirementsWorkspace.tsx?raw'

describe(
  'Assessment Requirements canonical card headers',
  () => {
    it(
      'uses the canonical Control code as the Control card heading',
      () => {
        expect(
          source,
        ).toMatch(
          /return node\.code\.trim\(\)/,
        )
      },
    )

    it(
      'suppresses duplicate secondary titles for Controls and Objectives',
      () => {
        expect(
          source,
        ).toMatch(
          /level\s*===\s*'controls'[\s\S]*?level\s*===\s*'objectives'[\s\S]*?return\s+''/,
        )
      },
    )

    it(
      'removes Assessment and Objective generic prefixes from Objective cards',
      () => {
        expect(
          source,
        ).toContain(
          '/^(?:assessment\\s+)?objective\\s+/i',
        )
      },
    )

    it(
      'does not use a standalone Objective letter as the primary heading',
      () => {
        expect(
          source,
        ).not.toMatch(
          /level\s*===\s*'objectives'\s*\?\s*conciseObjectiveIdentifier/,
        )
      },
    )

    it(
      'does not add Objective back into the fallback card label',
      () => {
        expect(
          source,
        ).not.toContain(
          '`Objective ${conciseObjectiveIdentifier(',
        )

        expect(
          source,
        ).toMatch(
          /return objectiveIdentifier \|\|[\s\S]*?node\.code\.trim\(\)/,
        )
      },
    )

    it(
      'keeps the card accessibility label normalized',
      () => {
        expect(
          source,
        ).toContain(
          '? `Open ${identifier} ${title}`',
        )

        expect(
          source,
        ).not.toMatch(
          /`Open \$\{identifier\}\s*\n\s*\$\{title\}`/,
        )
      },
    )
  },
)