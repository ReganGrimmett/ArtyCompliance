import {
useWorkspaceContext,
} from "../context/useWorkspaceContext"


export function useWorkspaceBoundary(){

const {
context,
}=useWorkspaceContext()


return {

permissions:[
"ProviderDashboard.View",
"OrganizationDashboard.View",
],

hasWorkspace:Boolean(context),

tenantId:context?.tenantId,

workspaceId:context?.workspaceId,

workspaceType:context?.workspaceType,

relationshipId:context?.relationshipId,

}

}
