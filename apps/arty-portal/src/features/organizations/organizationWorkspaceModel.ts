export type OrganizationWorkspaceAccess = {

    actorOrganizationId:
        string

    targetOrganizationId:
        string

    isProviderAccess:
        boolean

}


export function canOpenOrganizationWorkspace(
    access: OrganizationWorkspaceAccess,
){

if(
    access.targetOrganizationId.length === 0
){
    return false
}


return true

}
