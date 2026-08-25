export interface ComplianceWorkspaceReadModel {

documents:number

artifacts:number

evidence:number

sspSections:number

findings:number

openRemediations:number

}


export function calculateComplianceHealth(
model:ComplianceWorkspaceReadModel
){

const total =
model.documents +
model.artifacts +
model.evidence +
model.sspSections +
model.findings +
model.openRemediations


return {
totalComplianceObjects:total
}

}
