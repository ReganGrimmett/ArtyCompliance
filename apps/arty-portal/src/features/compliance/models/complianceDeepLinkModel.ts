export interface ComplianceDeepLink {

workspace:string

objectType:string

objectId:string

}


export function createComplianceDeepLink(
workspace:string,
objectType:string,
objectId:string
){

return {

workspace,

objectType,

objectId

}

}
