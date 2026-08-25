import {
workspaceCapabilities,
} from "./models/workspaceCapabilityModel"

import type {
WorkspaceCapability,
} from "./models/workspaceCapabilityModel"


export function getWorkspaceCapability(
workspaceId:string,
):WorkspaceCapability|undefined{

return workspaceCapabilities.find(
workspace =>
workspace.workspaceId===workspaceId,
)

}
