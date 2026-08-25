import type {
ArtifactWorkspaceItem,
} from "./artifactWorkspaceModel"

import {
createWorkspaceObject,
} from "../../shared/enterprise/models/domainWorkspaceAdapters"


export function artifactWorkspaceObjects(
items:ArtifactWorkspaceItem[],
){

return items.map(
item =>
createWorkspaceObject(
item.id,
item.name,
item.status,
{
owner:item.owner,
evidenceCount:String(item.evidenceCount),
},
),
)

}
