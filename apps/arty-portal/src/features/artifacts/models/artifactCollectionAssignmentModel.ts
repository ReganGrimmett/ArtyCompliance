export type ArtifactCollectionStatus =
"Unassigned"
|
"Assigned"
|
"InProgress"
|
"Submitted"
|
"Validated"


export interface ArtifactCollectionAssignment {

artifactId:string

assessmentId:string

assignedUserId?:string

status:ArtifactCollectionStatus

dueDate?:string

}


export function canStartCollection(
assignment:ArtifactCollectionAssignment
){

return (
assignment.status==="Assigned"
||
assignment.status==="InProgress"
)

}
