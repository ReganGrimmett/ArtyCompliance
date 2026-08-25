import {
apiClient,
} from "./client"



export type AutomationRuleReadModel = {

ruleId:string

organizationId:string

triggerType:string

actionType:string

enabled:boolean

}



export async function getAutomationRules(
organizationId:string,
){

const response =
await apiClient.get<AutomationRuleReadModel[]>(
`/api/organizations/${organizationId}/automation-rules`,
)

return response.data

}
