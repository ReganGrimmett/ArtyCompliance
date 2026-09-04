import {
  listOrganizationArtifacts,
} from "../../../services/api/organizationArtifacts"

import {
  artifactWorkspaceObjects,
} from "./artifactWorkspaceAdapter"


export async function loadArtifactWorkspaceObjects(
  organizationId:string,
){

  const result =
    await listOrganizationArtifacts(
      organizationId,
    )

  return artifactWorkspaceObjects(
    result.items.map(
      artifact => ({
        id: artifact.artifactId,
        name: artifact.name,
        status: artifact.status,
        owner: artifact.ownershipKind,
        evidenceCount:
          artifact.versionCount,
        artifactType:
          artifact.artifactType,
        lifecycleState:
          artifact.status,
        applicability:
          "Organization Managed",
        version:
          String(artifact.versionCount),
        frameworkMappings:[],
        uploadReady:true,
        reviewState:
          artifact.status,
        lastUpdated:
          artifact.updatedAtUtc ?? "",

        concurrencyToken:
          artifact.concurrencyToken ?? undefined,
      }),
    ),
  )

}

