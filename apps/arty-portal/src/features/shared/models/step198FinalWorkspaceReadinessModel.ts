export interface Step198WorkspaceReadiness {

documents:boolean

artifacts:boolean

evidence:boolean

ssp:boolean

findings:boolean

poam:boolean

frameworks:boolean

relationships:boolean

permissions:boolean

}


export function isStep198Ready(
value:Step198WorkspaceReadiness
){

return Object.values(value)
.every(Boolean)

}
