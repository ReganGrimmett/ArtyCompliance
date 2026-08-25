import type {
ComplianceRelationshipGraph
} from "./complianceRelationshipGraphModel"


export interface ComplianceImpactResult {

affectedObjects:number

}


export function calculateImpact(
graph:ComplianceRelationshipGraph,
objectId:string
):ComplianceImpactResult {


const affected =
graph.edges.filter(
edge =>
edge.sourceId===objectId ||
edge.targetId===objectId
)
.length


return {

affectedObjects:affected

}

}
