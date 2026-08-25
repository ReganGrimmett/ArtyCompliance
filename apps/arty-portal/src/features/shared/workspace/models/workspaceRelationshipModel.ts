export interface WorkspaceRelationship {

 type:string

 id:string

 name:string

}


export function hasWorkspaceRelationships(
 relationships:WorkspaceRelationship[],
){

 return relationships.length > 0

}
