import {
  listOrganizationArtifacts,
  type OrganizationArtifactLibraryQuery,
} from "../../../services/api/organizationArtifacts"

import {
  retireArtifactDefinition,
} from "../../../services/api/artifactDefinitions"

export type ArtifactWorkspaceRepository = {
  listDefinitions(
    organizationId:string,
  ):Promise<unknown[]>

  deleteDefinition(
    organizationId:string,
    id:string,
    concurrencyToken:string,
  ):Promise<void>

  retireDefinition(
    organizationId:string,
    id:string,
    concurrencyToken:string,
  ):Promise<void>
}


export class ArtifactWorkspaceService {

  async loadInventory(
    organizationId:string,
    query:OrganizationArtifactLibraryQuery = {},
  ){

    return await listOrganizationArtifacts(
      organizationId,
      query,
    )

  }


  async deleteDefinition(
    organizationId:string,
    id:string,
    concurrencyToken:string,
  ){

    void organizationId
    void id
    void concurrencyToken

    throw new Error(
      "Artifact definition deletion requires backend lifecycle contract."
    )
  }


  async retireDefinition(
    organizationId:string,
    id:string,
    concurrencyToken:string,
  ){

    await retireArtifactDefinition(
      organizationId,
      id,
      concurrencyToken,
    )

  }

}

