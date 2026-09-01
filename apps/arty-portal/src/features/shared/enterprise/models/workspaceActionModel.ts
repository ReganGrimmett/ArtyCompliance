import type {
WorkspacePermission,
} from "./workspacePermissionModel"


export type WorkspaceAction = {

id:string

label:string

requiredPermission:WorkspacePermission

providerOnly?:boolean

requiredCapability?:string

}

export type WorkspaceActionState = {

visible:boolean

enabled:boolean

}


export function evaluateWorkspaceAction(
action:WorkspaceAction,
context:{
permissions:WorkspacePermission[]
actorType:string
capabilities?:Record<string,boolean>
}
):WorkspaceActionState {


if(
action.providerOnly &&
context.actorType !== "Provider"
){

return {
visible:false,
enabled:false,
}

}


if(
action.requiredCapability &&
context.capabilities?.[action.requiredCapability] !== true
){

return {
visible:false,
enabled:false,
}

}


return {

visible:
context.permissions.includes(
action.requiredPermission
),

enabled:
context.permissions.includes(
action.requiredPermission
),

}

}
