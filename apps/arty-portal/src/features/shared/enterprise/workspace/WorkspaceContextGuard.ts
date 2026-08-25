import type {
WorkspaceContext,
} from "../models/workspaceContextModel"


export function validateWorkspaceContext(
context:WorkspaceContext | null
){

if(!context){

return false

}


return Boolean(
context.workspaceId &&
context.tenantId
)

}


export function sameWorkspace(
current:WorkspaceContext | null,
target:WorkspaceContext
){

if(!current){

return false

}


return (

current.workspaceId === target.workspaceId
&&
current.tenantId === target.tenantId

)

}
