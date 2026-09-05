import type {
 ArtifactDefinitionRegistryState,
} from "../../../../services/api/artifactDefinitions"

import type {
 OrganizationArtifactLibraryItem,
} from "../../../../services/api/organizationArtifacts"


export type ArtifactInventoryItem =
 | {
    kind:"organizationArtifact"
    id:string
    artifact:OrganizationArtifactLibraryItem
    definition?:ArtifactDefinitionRegistryState
   }
 | {
    /*
     * Retained only as a compatibility type for definition
     * administration surfaces. Definition-only records are
     * never promoted into the Organization Artifact inventory.
     */
    kind:"definition"
    id:string
    definition:ArtifactDefinitionRegistryState
   }


export function createArtifactInventoryItems(
 artifacts:OrganizationArtifactLibraryItem[],
 definitions:ArtifactDefinitionRegistryState[],
):ArtifactInventoryItem[] {

 const definitionById =
  new Map(
   definitions.map(
    definition => [
     definition.id,
     definition,
    ],
   ),
  )


 return artifacts.map(
  artifact => {

   const definition =
    artifact.artifactDefinitionId
     ? definitionById.get(
        artifact.artifactDefinitionId,
       )
     : undefined


   return {
    kind:"organizationArtifact",
    id:`artifact:${artifact.artifactId}`,
    artifact,
    definition,
   }

  },
 )

}