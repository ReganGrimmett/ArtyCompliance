export type OrganizationWorkspaceLinkContext = {

    organizationId:
        string

}


export function buildOrganizationWorkspacePath(
    context: OrganizationWorkspaceLinkContext,
){

return `/organizations/${context.organizationId}/workspace`

}
