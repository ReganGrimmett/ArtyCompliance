export interface ComplianceLifecycleNode {

id:string

type:
"Requirement"
|
"Document"
|
"Artifact"
|
"Evidence"
|
"Assessment"
|
"Finding"
|
"Remediation"

name:string

}


export interface ComplianceLifecycleRelationship {

sourceId:string

targetId:string

relationship:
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


export interface ComplianceLifecycleGraph {

nodes:ComplianceLifecycleNode[]

relationships:ComplianceLifecycleRelationship[]

}


export function getConnectedNodes(
graph:ComplianceLifecycleGraph,
sourceId:string
){

return graph.relationships
.filter(
relationship =>
relationship.sourceId===sourceId
)
.map(
relationship =>
graph.nodes.find(
node=>node.id===relationship.targetId
)
)
.filter(Boolean)

}
