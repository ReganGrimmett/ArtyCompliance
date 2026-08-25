import {
apiClient,
} from "./client"


export type ProviderOperationsPortfolioReadModel = {

providerOrganizationId:string

managedOrganizations:number

activeAssessments:number

completedAssessments:number

openFindings:number

averageDeliveryProgress:number

generatedAtUtc:string

}



export type ProviderResourceOperationsReadModel = {

providerOrganizationId:string

totalResources:number

assignedAssessments:number

availableCapacity:number

generatedAtUtc:string

}



export type ProviderCustomerOperationsReadModel = {

providerOrganizationId:string

customerCount:number

assessmentsInProgress:number

assessmentsCompleted:number

generatedAtUtc:string

}



export async function getProviderOperationsPortfolio(
providerOrganizationId:string,
){

const response =
await apiClient.get<ProviderOperationsPortfolioReadModel>(
`/api/providers/${providerOrganizationId}/operations/portfolio`,
)

return response.data

}



export async function getProviderResources(
providerOrganizationId:string,
){

const response =
await apiClient.get<ProviderResourceOperationsReadModel>(
`/api/providers/${providerOrganizationId}/operations/resources`,
)

return response.data

}



export async function getProviderCustomers(
providerOrganizationId:string,
){

const response =
await apiClient.get<ProviderCustomerOperationsReadModel>(
`/api/providers/${providerOrganizationId}/operations/customers`,
)

return response.data

}
