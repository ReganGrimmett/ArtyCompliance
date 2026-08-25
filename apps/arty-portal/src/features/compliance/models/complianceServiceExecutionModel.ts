export interface ComplianceServiceContext {

tenantId:string

actorId:string

workspace:string

}


export interface ComplianceServiceOperation {

objectId:string

action:string

}


export interface ComplianceServiceResult {

allowed:boolean

reason?:string

}


export function executeComplianceOperation(
_context:ComplianceServiceContext,
_operation:ComplianceServiceOperation,
authorized:boolean
):ComplianceServiceResult {


if(!authorized){

return {

allowed:false,

reason:"Permission denied"

}

}


return {

allowed:true

}

}
