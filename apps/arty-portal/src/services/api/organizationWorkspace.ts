import {
    apiClient,
} from "./client"


export type OrganizationWorkspaceReadModel = {

    organizationId:string

    organizationName:string

    activeAssessments:number

    readinessPercent:number

    openFindings:number

    evidenceItems:number

    generatedAtUtc:string

}


function organizationWorkspaceBase(
    organizationId:string,
){

return `/api/organizations/${organizationId}/workspace`

}


export async function getOrganizationWorkspace(
    organizationId:string,
){

const response =
    await apiClient.get<OrganizationWorkspaceReadModel>(
        organizationWorkspaceBase(
            organizationId,
        ),
    )


return response.data

}
