import {
    apiClient,
} from "./client"


export type FindingWorkspaceReadModel = {

    organizationId:string

    totalFindings:number

    openFindings:number

    criticalFindings:number

    highRiskFindings:number

    overdueRemediations:number

    acceptedRiskItems:number

    generatedAtUtc:string

}



export async function getFindingsWorkspace(
    organizationId:string,
){

const response =
    await apiClient.get<FindingWorkspaceReadModel>(
        `/api/organizations/${organizationId}/findings/workspace`,
    )


return response.data

}
