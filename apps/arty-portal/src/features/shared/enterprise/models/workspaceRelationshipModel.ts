export type WorkspaceRelationshipType =
"Requirement"
|
"Evidence"
|
"Document"
|
"Finding"
|
"Assessment"
|
"Artifact"


export type WorkspaceRelationship = {

id:string

sourceWorkspace:string

sourceObjectId:string

targetWorkspace:string

targetObjectId:string

relationshipType:WorkspaceRelationshipType

label:string

ownership:"Provider"|"Organization"

}


export const workspaceRelationshipExamples:WorkspaceRelationship[]=[

{
id:"artifact-evidence-1",
sourceWorkspace:"artifacts",
sourceObjectId:"artifact-1",
targetWorkspace:"evidence",
targetObjectId:"evidence-1",
relationshipType:"Evidence",
label:"Supporting Evidence",
ownership:"Provider",
},

{
id:"finding-requirement-1",
sourceWorkspace:"findings",
sourceObjectId:"finding-1",
targetWorkspace:"requirements",
targetObjectId:"requirement-1",
relationshipType:"Requirement",
label:"Related Requirement",
ownership:"Organization",
},

]
