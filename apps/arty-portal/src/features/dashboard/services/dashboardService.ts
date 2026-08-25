import {
    apiClient,
} from "../../../services/api/client"


export interface DashboardReadModel {

    organizationId:string

    activeAssessments:number

    readinessPercent:number

    evidenceHealthPercent:number

    openFindings:number

    generatedAtUtc:string

}


function dashboardBase(
    organizationId:string,
){

return `/api/organizations/${organizationId}/dashboard`

}


export async function getDashboardReadModel(
    organizationId:string,
){

const response =
    await apiClient.get<DashboardReadModel>(
        dashboardBase(
            organizationId,
        ),
    )

return response.data

}
