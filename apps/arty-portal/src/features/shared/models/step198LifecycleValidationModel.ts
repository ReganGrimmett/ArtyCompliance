export interface ComplianceLifecycle {

framework:boolean

requirements:boolean

documents:boolean

artifacts:boolean

evidence:boolean

ssp:boolean

assessment:boolean

findings:boolean

poam:boolean

}


export function isLifecycleComplete(
value:ComplianceLifecycle
){

return Object.values(value)
.every(Boolean)

}
