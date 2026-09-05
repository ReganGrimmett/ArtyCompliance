import type {
  WorkspaceObject,
} from "../../shared/enterprise/models/domainWorkspaceAdapters"

import type {
  ArtifactDefinitionRegistryState,
} from "../../../services/api/artifactDefinitions"

import type {
  OrganizationArtifactLibraryItem,
} from "../../../services/api/organizationArtifacts"


export function artifactDefinitionToWorkspaceObject(
  definition:ArtifactDefinitionRegistryState,
):WorkspaceObject {

  return {
    id:
      definition.id,

    name:
      definition.key,

    status:
      definition.status,

    metadata: {
      sourceType:
        definition.sourceType,

      publishedVersion:
        definition.currentPublishedVersionNumber !== null
          ? String(
              definition.currentPublishedVersionNumber,
            )
          : "Not published",

      draftVersion:
        definition.draftBaseVersionNumber !== null
          ? String(
              definition.draftBaseVersionNumber,
            )
          : "No draft",
    },
  }

}


export function artifactLibraryItemToWorkspaceObject(
  item:OrganizationArtifactLibraryItem,
):WorkspaceObject {

  return {
    id:
      item.artifactId,

    name:
      item.name,

    status:
      item.status,
  }

}
