import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './AssessmentRequirementsWorkspace.tsx?raw'

describe(
  'Assessment Requirements redundant Control context',
  () => {
    it(
      'keeps the Control code without the generic Objectives suffix',
      () => {
        expect(
          source,
        ).not.toContain(
          "`${activeControl.code} Objectives`",
        )

        expect(
          source,
        ).toMatch(
          /level\s*===\s*'objectives'[\s\S]*?\?\s*\([\s\S]*?\?\s*activeControl\.code/,
        )
      },
    )

    it(
      'does not render the duplicate Control title above Objective collections',
      () => {
        expect(
          source,
        ).not.toMatch(
          /\{activeControl\s*&&\s*level\s*!==\s*'controls'\s*\?\s*\([\s\S]*?\{activeControl\.title\}[\s\S]*?\)\s*:\s*null\}/,
        )
      },
    )

    it(
      'does not render the Objective-selection instructional copy',
      () => {
        expect(
          source,
        ).not.toContain(
          'Select an Objective to open its focused assessment content. Domain and Control context remain available.',
        )

        expect(
          source,
        ).toMatch(
          /level\s*===\s*'objectives'\s*\?\s*''/,
        )

        expect(
          source,
        ).toMatch(
          /\{description\s*\?\s*\(/,
        )
      },
    )
  },
)