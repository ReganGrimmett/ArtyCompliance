export type DocumentOwnership =
"organization"
|
"provider"


export type DocumentState =
"draft"
|
"review"
|
"approved"
|
"locked"


export interface AssessmentDocumentItem {

id:string

name:string

version:string

ownership:DocumentOwnership

state:DocumentState

type:string

}


export const assessmentDocumentPreview:

AssessmentDocumentItem[]=[

{
id:"doc-001",
name:"System Security Plan",
version:"1.4",
ownership:"organization",
state:"draft",
type:"SSP",
},

{
id:"doc-002",
name:"Assessment Preparation Package",
version:"1.0",
ownership:"organization",
state:"review",
type:"Preparation Package",
},

{
id:"doc-003",
name:"Provider Assessment Template",
version:"3.2",
ownership:"provider",
state:"locked",
type:"Template",
},

]


export interface SSPSection {

id:string

title:string

status:string

}


export const sspSectionPreview:

SSPSection[]=[

{
id:"system-description",
title:"System Description",
status:"Complete",
},

{
id:"security-controls",
title:"Security Controls",
status:"In Review",
},

{
id:"roles",
title:"Roles and Responsibilities",
status:"Draft",
},

]
