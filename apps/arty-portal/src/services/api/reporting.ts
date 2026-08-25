import {
apiClient,
} from "./client"



export type CompliancePortfolioReadModel = {

organizationId:string

activeAssessments:number

averageReadinessPercent:number

frameworkCoverageCount:number

evidenceHealthPercent:number

openFindings:number

generatedAtUtc:string

}



export type EvidenceHealthReadModel = {

organizationId:string

totalEvidenceItems:number

approvedEvidenceItems:number

missingEvidenceItems:number

expiringEvidenceItems:number

healthPercent:number

generatedAtUtc:string

}



export type RiskPostureReadModel = {

organizationId:string

criticalFindings:number

highFindings:number

acceptedRisks:number

overdueRemediations:number

generatedAtUtc:string

}



export async function getPortfolioReport(
organizationId:string,
){

const response =
await apiClient.get<CompliancePortfolioReadModel>(
`/api/organizations/${organizationId}/reports/portfolio`,
)

return response.data

}



export async function getEvidenceHealthReport(
organizationId:string,
){

const response =
await apiClient.get<EvidenceHealthReadModel>(
`/api/organizations/${organizationId}/reports/evidence-health`,
)

return response.data

}



export async function getRiskPostureReport(
organizationId:string,
){

const response =
await apiClient.get<RiskPostureReadModel>(
`/api/organizations/${organizationId}/reports/risk-posture`,
)

return response.data

}
