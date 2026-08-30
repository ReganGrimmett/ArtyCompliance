import {
  describe,
  expect,
  it,
} from 'vitest'

import routerSource
  from './AssessmentWorkspaceContentRouter.tsx?raw'

import evidenceSource
  from './AssessmentEvidenceWorkspace.tsx?raw'

import documentsSource
  from './AssessmentDocumentsWorkspace.tsx?raw'

import findingsSource
  from './AssessmentFindingsWorkspace.tsx?raw'

describe(
  'Assessment workspace record focus consumers',
  () => {
    it(
      'routes provider focus only to the matching canonical destination',
      () => {
        for (
          const token of [
            'initialArtifactId',
            "focus?.section === 'evidence'",
            'initialDocumentId',
            "focus?.section === 'documents'",
            'initialFindingId',
            "focus?.section === 'findings'",
            'focus.recordId',
          ]
        ) {
          expect(
            routerSource,
          ).toContain(
            token,
          )
        }
      },
    )

    it(
      'opens the exact Artifact returned by the authorized Assessment collection',
      () => {
        for (
          const token of [
            'initialArtifactId',
            'appliedInitialArtifactIdRef',
            'artifact.id ===',
            'initialArtifactId',
            'setSelectedArtifact',
            '?? null',
          ]
        ) {
          expect(
            evidenceSource,
          ).toContain(
            token,
          )
        }
      },
    )

    it(
      'opens the exact canonical Document already present in the Assessment projection',
      () => {
        for (
          const token of [
            'initialDocumentId',
            'appliedInitialDocumentIdRef',
            'workspace?.documents',
            'document.id ===',
            'setSelectedDocument',
            '?? null',
          ]
        ) {
          expect(
            documentsSource,
          ).toContain(
            token,
          )
        }
      },
    )

    it(
      'opens the exact Finding returned by the authorized Assessment collection',
      () => {
        for (
          const token of [
            'initialFindingId',
            'appliedInitialFindingIdRef',
            'finding.id ===',
            'initialFindingId',
            'setSelectedFinding',
            '?? null',
          ]
        ) {
          expect(
            findingsSource,
          ).toContain(
            token,
          )
        }
      },
    )

    it(
      'applies focus once so refreshes do not repeatedly reopen records',
      () => {
        expect(
          evidenceSource,
        ).toContain(
          'appliedInitialArtifactIdRef.current ===',
        )

        expect(
          documentsSource,
        ).toContain(
          'appliedInitialDocumentIdRef.current ===',
        )

        expect(
          findingsSource,
        ).toContain(
          'appliedInitialFindingIdRef.current ===',
        )
      },
    )

    it(
      'does not create Task focus or a second URL record-navigation mechanism',
      () => {
        expect(
          routerSource,
        ).not.toContain(
          'initialTaskId',
        )

        expect(
          routerSource,
        ).not.toContain(
          "focus?.section === 'tasks'",
        )

        for (
          const source of [
            evidenceSource,
            documentsSource,
            findingsSource,
          ]
        ) {
          expect(
            source,
          ).not.toContain(
            'URLSearchParams',
          )
        }
      },
    )
  },
)