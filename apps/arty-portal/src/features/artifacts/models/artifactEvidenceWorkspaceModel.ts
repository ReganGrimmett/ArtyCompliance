export type ArtifactOwnership =
"organization"
|
"provider"


export type ArtifactLifecycleState =
"draft"
|
"available"
|
"linked"
|
"archived"


export interface ArtifactWorkspaceItem {

id:string

name:string

type:string

ownership:ArtifactOwnership

state:ArtifactLifecycleState

relationships:number

}


export const artifactWorkspacePreview:

ArtifactWorkspaceItem[]=[

{
id:"artifact-001",
name:"Access Control Policy",
type:"Evidence Artifact",
ownership:"organization",
state:"linked",
relationships:3,
},

{
id:"artifact-002",
name:"Security Control Template",
type:"Provider Artifact",
ownership:"provider",
state:"available",
relationships:12,
},

{
id:"artifact-003",
name:"User Access Review",
type:"Evidence Artifact",
ownership:"organization",
state:"draft",
relationships:1,
},

]


export interface EvidenceHealthIndicator {

label:string

value:string

}


export const evidenceHealthPreview:

EvidenceHealthIndicator[]=[

{
label:"Linked Evidence",
value:"86%",
},

{
label:"Missing Evidence",
value:"7",
},

{
label:"Review Required",
value:"4",
},

]
