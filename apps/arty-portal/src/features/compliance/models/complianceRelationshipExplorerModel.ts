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
"Assessment"
|
"Finding"
|
"POAM"


export interface ComplianceRelationshipNode {

id:string

type:ComplianceObjectType

name:string

}


export interface ComplianceRelationshipEdge {

sourceId:string

targetId:string

relationship:
"contains"
|
"supports"
|
"implements"
|
"evidences"
|
"assessedBy"
|
"identifiedBy"
|
"remediatedBy"

}


export interface ComplianceRelationshipGraph {

nodes:ComplianceRelationshipNode[]

edges:ComplianceRelationshipEdge[]

}


export function getRelatedObjects(
graph:ComplianceRelationshipGraph,
id:string
){

const connectedIds =
graph.edges
.filter(
edge =>
edge.sourceId===id ||
edge.targetId===id
)
.map(
edge =>
edge.sourceId===id
? edge.targetId
: edge.sourceId
)


return graph.nodes.filter(
node =>
connectedIds.includes(node.id)
)

}
