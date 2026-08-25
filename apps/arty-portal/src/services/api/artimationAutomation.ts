import {
apiClient,
} from "./client"



export type ArtimationAutomationDefinitionReadModel = {

automationId:string

organizationId:string

name:string

triggerType:string

runnerType:string

enabled:boolean

}



export async function getArtimationAutomations(
organizationId:string,
){

const response =
await apiClient.get<ArtimationAutomationDefinitionReadModel[]>(
`/api/organizations/${organizationId}/artimation/automations`,
)

return response.data

}
