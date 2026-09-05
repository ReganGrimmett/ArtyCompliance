import {
  describe,
  expect,
  it,
} from 'vitest'

import artifactApplicabilitySettingsSource from './ArtifactApplicabilitySettingsPanel.tsx?raw'
import artifactSettingsWorkspaceSource from './ArtifactSettingsWorkspace.tsx?raw'
import artifactTypeSettingsSource from './ArtifactTypeSettingsPanel.tsx?raw'

describe(
  'Artifact Settings configuration contracts',
  () => {
    it(
      'does not expose user-entered Stable Key or Scope fields for Artifact Type creation',
      () => {
        expect(
          artifactTypeSettingsSource,
        ).not.toContain(
          'label="Stable Key"',
        )

        expect(
          artifactTypeSettingsSource,
        ).not.toContain(
          'label="Scope"',
        )

        expect(
          artifactTypeSettingsSource,
        ).toContain(
          'Stable keys are generated automatically',
        )

        expect(
          artifactTypeSettingsSource,
        ).toContain(
          '.createArtifactType(',
        )
      },
    )

    it(
      'exposes configurable applicability with values, ordering, lifecycle, and selection behavior',
      () => {
        expect(
          artifactApplicabilitySettingsSource,
        ).toContain(
          'Selection Behavior',
        )

        expect(
          artifactApplicabilitySettingsSource,
        ).toContain(
          'Display Order',
        )

        expect(
          artifactApplicabilitySettingsSource,
        ).toContain(
          'Single value',
        )

        expect(
          artifactApplicabilitySettingsSource,
        ).toContain(
          'Multiple values',
        )

        expect(
          artifactApplicabilitySettingsSource,
        ).toContain(
          'Archived',
        )

        expect(
          artifactApplicabilitySettingsSource,
        ).toContain(
          'Add Value',
        )
      },
    )

    it(
      'keeps Artifact Type and Applicability configuration inside one settings workspace',
      () => {
        expect(
          artifactSettingsWorkspaceSource,
        ).toContain(
          'label="Artifact Types"',
        )

        expect(
          artifactSettingsWorkspaceSource,
        ).toContain(
          'label="Applicability"',
        )
      },
    )
  },
)
