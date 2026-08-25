export interface WorkspaceRelationshipSummary {

relationshipType:string

count:number

}


export interface WorkspaceRelationshipPanel {

relationships:WorkspaceRelationshipSummary[]

}


export function totalRelationships(
panel:WorkspaceRelationshipPanel
){

return panel.relationships.reduce(
(total,item)=>total+item.count,
0
)

}
