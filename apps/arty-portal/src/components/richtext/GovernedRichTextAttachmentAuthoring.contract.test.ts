import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  governedRichTextToolbarProfiles,
} from './GovernedRichTextToolbarProfiles'

import toolbarSource
  from './GovernedRichTextToolbar.tsx?raw'

import editorSource
  from './GovernedRichTextEditor.tsx?raw'

import viewerSource
  from './GovernedRichTextViewer.tsx?raw'

import extensionSource
  from './GovernedRichTextAttachmentExtension.ts?raw'

import pickerSource
  from './GovernedRichTextAttachmentPicker.tsx?raw'

import authoringSource
  from './useGovernedRichTextAttachmentAuthoring.tsx?raw'

import apiSource
  from '../../services/api/organizationArtifacts.ts?raw'

import uploadSource
  from '../../features/artifacts/services/organizationArtifactRichTextAttachmentUpload.ts?raw'

import downloadSource
  from '../../features/artifacts/services/organizationArtifactRichTextAttachmentDownload.ts?raw'

import detailsSource
  from '../../features/artifacts/components/workspace/ArtifactDetailsRichTextWorkspace.tsx?raw'

import overviewSource
  from '../../features/artifacts/components/workspace/ArtifactWorkspaceOverview.tsx?raw'

import objectiveSource
  from '../../features/assessments/components/workspace/AssessmentObjectiveRichTextEditor.tsx?raw'

describe(
  'Governed rich-text attachment authoring',
  () => {
    it('enables attachments for Full Document', () => {
      expect(
        governedRichTextToolbarProfiles
          .fullDocument
          .commands,
      ).toContain('attachment')
    })

    it('enables attachments for Enterprise Narrative', () => {
      expect(
        governedRichTextToolbarProfiles
          .enterpriseNarrative
          .commands,
      ).toContain('attachment')
    })

    it('keeps Compact Narrative attachment free', () => {
      expect(
        governedRichTextToolbarProfiles
          .compactNarrative
          .commands,
      ).not.toContain('attachment')
    })

    it('exposes explicit attachment toolbar capability', () => {
      for (
        const marker
        of [
          'attachmentEnabled',
          'attachmentBusy',
          'onRequestAttachment',
          'attachmentCommand.execute',
          'AttachFileRoundedIcon',
        ]
      ) {
        expect(toolbarSource).toContain(marker)
      }
    })

    it('uses Artifact scoped attachment API routes', () => {
      expect(apiSource).toContain(
        'organizationArtifactRichTextAttachmentBase',
      )
      expect(apiSource).toContain(
        '/rich-text-attachments',
      )
    })

    it('exposes released attachment catalog APIs', () => {
      expect(apiSource).toContain(
        'OrganizationArtifactRichTextAttachmentCatalogItem',
      )
      expect(apiSource).toContain(
        'listOrganizationArtifactRichTextAttachments',
      )
    })

    it('uses browser SHA-256 during governed upload', () => {
      expect(uploadSource).toContain(
        'crypto.subtle.digest',
      )
      expect(uploadSource).toContain(
        "'SHA-256'",
      )
    })

    it('keeps signed download material out of upload document state', () => {
      expect(uploadSource).not.toContain(
        'contentJson:',
      )
      expect(uploadSource).not.toContain(
        'downloadUri',
      )
    })

    it('defines an identity-only governedAttachment node', () => {
      expect(extensionSource).toContain(
        "'governedAttachment'",
      )
      expect(extensionSource).toContain(
        'attachmentId: {',
      )
    })

    it('keeps storage secrets out of the attachment node', () => {
      expect(extensionSource).not.toContain(
        'downloadUri',
      )
      expect(extensionSource).not.toContain(
        'storageObjectKey',
      )
      expect(extensionSource).not.toContain(
        'providerSessionId',
      )
    })

    it('reloads runtime metadata from exact Artifact scope', () => {
      expect(extensionSource).toContain(
        'getOrganizationArtifactRichTextAttachment',
      )
      expect(extensionSource).toContain(
        'context.organizationId',
      )
      expect(extensionSource).toContain(
        'context.artifactId',
      )
    })

    it('provides keyboard attachment interaction', () => {
      expect(extensionSource).toContain(
        "'keydown'",
      )
      expect(extensionSource).toContain(
        "'Enter'",
      )
      expect(extensionSource).toContain(
        'event.shiftKey',
      )
    })

    it('reauthorizes every attachment download', () => {
      expect(downloadSource).toContain(
        'authorizeOrganizationArtifactRichTextAttachmentView',
      )
      expect(editorSource).not.toContain(
        'downloadUri',
      )
    })

    it('uses credential-free fail-closed download transport', () => {
      expect(downloadSource).toContain(
        "credentials:\n          'omit'",
      )
      expect(downloadSource).toContain(
        "redirect:\n          'error'",
      )
      expect(downloadSource).toContain(
        "cache:\n          'no-store'",
      )
    })

    it('verifies size content type and SHA-256 before delivery', () => {
      expect(downloadSource).toContain(
        'metadata.fileSizeBytes',
      )
      expect(downloadSource).toContain(
        'actualSha256',
      )
      expect(downloadSource).toContain(
        'metadata.sha256',
      )
    })

    it('picker exposes only exact Artifact released attachments', () => {
      expect(pickerSource).toContain(
        'Only released, malware-clean attachments owned by this exact Organization Artifact are selectable.',
      )
    })

    it('preflights format and 25 attachment limit', () => {
      expect(authoringSource).toContain(
        'Only PDF, DOCX, XLSX, and PPTX attachments can be inserted.',
      )
      expect(authoringSource).toContain(
        'countAttachments() +',
      )
      expect(authoringSource).toContain(
        '25',
      )
    })

    it('inserts attachments only by stable attachmentId', () => {
      expect(authoringSource).toContain(
        "'governedAttachment'",
      )
      expect(authoringSource).toContain(
        'attachmentId:',
      )
      expect(authoringSource).not.toContain(
        'downloadUri',
      )
    })

    it('registers attachment rendering in editor and viewer', () => {
      expect(editorSource).toContain(
        'createGovernedRichTextAttachmentExtension',
      )
      expect(editorSource).toContain(
        'useGovernedRichTextAttachmentAuthoring',
      )
      expect(viewerSource).toContain(
        'createGovernedRichTextAttachmentExtension',
      )
    })

    it('wires Artifact ownership while Objective remains fail closed', () => {
      expect(
        (
          detailsSource.match(
            /attachmentAssets=\{\{/g,
          ) ??
          []
        ).length,
      ).toBe(6)

      expect(detailsSource).toContain(
        'artifact.artifactId',
      )

      expect(overviewSource).toContain(
        'attachmentAssets={{',
      )

      expect(overviewSource).toContain(
        'artifact.ownerOrganizationId',
      )

      expect(objectiveSource).not.toContain(
        'attachmentAssets=',
      )
    })
  },
)
