export interface WorkspaceCoverage {

documents:boolean

artifacts:boolean

evidence:boolean

ssp:boolean

findings:boolean

poam:boolean

frameworks:boolean

}


export function allWorkspacesImplemented(
coverage:WorkspaceCoverage
){

return Object.values(coverage)
.every(Boolean)

}
