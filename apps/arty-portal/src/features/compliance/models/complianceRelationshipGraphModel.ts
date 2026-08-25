export type ComplianceObjectType =
"Framework"
|
"Requirement"
|
"Objective"
|
"Artifact"
|
"Evidence"
|
"Document"
|
"SSP"
|
"Assessment"
|
"Finding"
|
"POAM"


export interface ComplianceRelationshipNode {

id:string

type:ComplianceObjectType

}


export interface ComplianceRelationshipEdge {

sourceId:string

sourceType:ComplianceObjectType

targetId:string

targetType:ComplianceObjectType

relationship:string

}


export interface ComplianceRelationshipGraph {

nodes:ComplianceRelationshipNode[]

edges:ComplianceRelationshipEdge[]

}


export function hasRelationshipPath(
graph:ComplianceRelationshipGraph
){

return (
graph.edges.length > 0
)

}

export function hasComplianceChain(
value:{
frameworks:string[],
requirements:string[],
artifacts:string[],
evidence:string[],
assessments:string[],
findings:string[],
objectives?:string[],
poam?:string[]
}
){

return (
value.frameworks.length > 0 &&
value.requirements.length > 0 &&
value.artifacts.length > 0 &&
value.evidence.length > 0 &&
value.assessments.length > 0 &&
value.findings.length > 0 &&
(!value.poam || value.poam.length > 0)
)

}
