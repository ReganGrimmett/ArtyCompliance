import {
useWorkspaceContext,
} from "../context/useWorkspaceContext"

import type {
WorkspaceSwitchTarget,
} from "../models/workspaceSwitchModel"


export function useWorkspaceSwitch(){

const {
context,
setContext,
clearContext,
}=useWorkspaceContext()


function switchWorkspace(
target:WorkspaceSwitchTarget,
){

clearContext()


setContext({

tenantId:target.id,

workspaceId:target.id,

workspaceType:target.type,

displayName:target.name,

})

}


return {

currentWorkspace:context,

switchWorkspace,

}

}
