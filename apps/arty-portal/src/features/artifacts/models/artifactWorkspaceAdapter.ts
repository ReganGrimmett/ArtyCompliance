import type {
  ArtifactWorkspaceItem,
} from "./artifactWorkspaceModel"

import {
  createWorkspaceObject,
} from "../../shared/enterprise/models/domainWorkspaceAdapters"


export function artifactWorkspaceObjects(
  items: ArtifactWorkspaceItem[],
){

  return items.map(
    item =>
      createWorkspaceObject(
        item.id,
        item.name,
        item.status,
        {
          owner: item.owner,
          evidenceCount: String(item.evidenceCount),

          artifactType:
            item.artifactType ?? "Unknown",

          lifecycleState:
            item.lifecycleState ?? "Unknown",

          applicability:
            item.applicability ?? "Unknown",

          version:
            item.version ?? "Unknown",

          frameworkMappings:
            item.frameworkMappings?.join(", ") ?? "",

          uploadReady:
            String(item.uploadReady ?? false),

          reviewState:
            item.reviewState ?? "Unknown",

          lastUpdated:
            item.lastUpdated ?? "",

          concurrencyToken:
            item.concurrencyToken ?? "",
        },
      ),
  )

}

