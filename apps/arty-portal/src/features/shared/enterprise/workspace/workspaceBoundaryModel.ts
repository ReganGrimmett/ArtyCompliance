export interface WorkspaceBoundary {

tenantId:string

workspaceId:string

workspaceType:string

}


export function createWorkspaceBoundary(
tenantId:string,
workspaceId:string,
workspaceType:string
):

WorkspaceBoundary {

return {

tenantId,

workspaceId,

workspaceType,

}

}
