export type ComplianceWorkspaceType =
"Documents"
|
"Artifacts"
|
"Evidence"
|
"SSP"
|
"Findings"
|
"POAM"
|
"Frameworks"


export interface ComplianceWorkspaceQuery {

tenantId:string

workspace:ComplianceWorkspaceType

search?:string

objectId?:string

}


export interface ComplianceWorkspaceQueryResult {

workspace:ComplianceWorkspaceType

records:number

}


export function hasQueryResult(
result:ComplianceWorkspaceQueryResult
){

return result.records >= 0

}
