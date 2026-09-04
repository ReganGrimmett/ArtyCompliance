import {
  type WorkspaceObject,
} from "../../shared/enterprise/models/domainWorkspaceAdapters"


import {
  type ArtifactDefinitionRegistryState,
} from "../../../services/api/artifactDefinitions"


export function artifactDefinitionToWorkspaceObject(
  definition: ArtifactDefinitionRegistryState,
): WorkspaceObject {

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
  item: any,
): WorkspaceObject {

  return {
    id:
      String(
        item.artifactId ??
        item.id ??
        item.key ??
        "artifact",
      ),

    name:
      item.name ??
      item.artifactName ??
      item.key ??
      "Artifact",

    status:
      item.status ??
      "Unknown",
  }

}

