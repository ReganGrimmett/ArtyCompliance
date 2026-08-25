import {
    apiClient,
} from "./client"



export type EvidenceWorkspaceReadModel = {

    organizationId:
        string

    totalEvidenceItems:
        number

    approvedEvidenceItems:
        number

    pendingReviewItems:
        number

    missingEvidenceItems:
        number

    evidenceHealthPercent:
        number

    generatedAtUtc:
        string

}



function evidenceWorkspaceBase(
    organizationId:string,
){

return `/api/organizations/${organizationId}/evidence/workspace`

}



export async function getEvidenceWorkspace(
    organizationId:string,
){

const response =
    await apiClient.get<EvidenceWorkspaceReadModel>(
        evidenceWorkspaceBase(
            organizationId,
        ),
    )


return response.data

}
