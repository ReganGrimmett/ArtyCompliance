import {
 describe,
 expect,
 it,
} from "vitest"

import type {
 ArtifactDefinitionRegistryState,
} from "../../../../services/api/artifactDefinitions"

import type {
 OrganizationArtifactLibraryItem,
} from "../../../../services/api/organizationArtifacts"

import {
 createArtifactInventoryItems,
} from "./ArtifactInventoryItemModel"

function createArtifact(
 overrides:
  Partial<OrganizationArtifactLibraryItem> = {},
):OrganizationArtifactLibraryItem {

 return {
  artifactId:"artifact-1",
  ownerOrganizationId:"org-1",
  ownershipKind:"Organization",
  accessClassification:"Standard",
  name:"System Security Plan",
  description:"Current SSP",
  artifactType:"Policy",
  status:"Active",
  collectionMethod:"Manual",
  sourceType:"Customer",
  sourceSystem:null,
  artifactDefinitionId:null,
  artifactDefinitionVersionId:null,
  currentVersionId:null,
  currentFinalizedVersionId:null,
  versionCount:0,
  assessmentUseCount:0,
  createdAtUtc:"2026-09-05T00:00:00Z",
  updatedAtUtc:null,
  concurrencyToken:"token-1",
  frameworkId:null,
  frameworkName:null,
  frameworkVersionId:null,
  objectiveMappingCount:0,
  ...overrides,

   isArchived:
     overrides.isArchived ?? false,

   isDeleted:
     overrides.isDeleted ?? false,

   deletedAtUtc:
     overrides.deletedAtUtc ?? null,

   archivedFromStatus:
     overrides.archivedFromStatus ?? null,

   archiveReason:
     overrides.archiveReason ?? null,

   restoredAtUtc:
     overrides.restoredAtUtc ?? null,
 }

}

function createDefinition(
 id:string,
):ArtifactDefinitionRegistryState {

 return {
  id,
  key:`definition-${id}`,
  sourceType:"Customer",
  sourceOrganizationId:"org-1",
  status:"Draft",
  currentPublishedVersionNumber:null,
  draftBaseVersionNumber:null,
  concurrencyToken:`token-${id}`,
 }

}

describe(
 "Artifact Inventory canonical identity",
 () => {

  it(
   "creates rows only from Organization Artifacts",
   () => {

    const result =
     createArtifactInventoryItems(
      [
       createArtifact(),
      ],
      [],
     )

    expect(result).toHaveLength(1)
    expect(result[0].kind).toBe("organizationArtifact")

   },
  )

  it(
   "attaches matching Definition without changing Artifact identity",
   () => {

    const definition =
     createDefinition(
      "definition-1",
     )

    const result =
     createArtifactInventoryItems(
      [
       createArtifact({
        artifactDefinitionId:
         definition.id,
       }),
      ],
      [
       definition,
      ],
     )

    expect(result[0].id).toBe("artifact:artifact-1")
    expect(result[0].definition?.id).toBe(definition.id)

   },
  )

  it(
   "does not promote unmatched Definitions into Artifact inventory",
   () => {

    expect(
     createArtifactInventoryItems(
      [],
      [
       createDefinition(
        "definition-only",
       ),
      ],
     ),
    ).toEqual([])

   },
  )

 },
)
