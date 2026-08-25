export type DocumentStatus =

"draft"
|
"review"
|
"approved"
|
"locked"



export interface AssessmentDocument {

id:string

name:string

type:string

version:string

status:DocumentStatus

requirements:string[]

owner:string

}



export const assessmentDocumentPreview:

AssessmentDocument[]=[

{
id:"doc-001",
name:"System Security Plan",
type:"SSP",
version:"v3.2",
status:"review",
requirements:[
"AC.L2-3.1.1",
"CM.L2-3.4.1",
],
owner:"Organization",
},

{
id:"doc-002",
name:"Assessment Procedures",
type:"Provider Document",
version:"v1.4",
status:"approved",
requirements:[
"All Requirements",
],
owner:"Provider",
},

{
id:"doc-003",
name:"Security Policies",
type:"Policy",
version:"v2.0",
status:"locked",
requirements:[
"PL.L2-3.15.1",
],
owner:"Organization",
},

]



export interface SSPSection {

id:string

title:string

requirementCount:number

completion:string

}



export const sspSectionPreview:

SSPSection[]=[

{
id:"ssp-001",
title:"System Description",
requirementCount:4,
completion:"100%",
},

{
id:"ssp-002",
title:"Security Requirements Implementation",
requirementCount:32,
completion:"78%",
},

{
id:"ssp-003",
title:"Roles and Responsibilities",
requirementCount:6,
completion:"90%",
},

]



export interface DocumentReadiness {

total:number

approved:number

attention:number

}



export function calculateDocumentReadiness(

documents:AssessmentDocument[]

):DocumentReadiness{

return {

total:documents.length,

approved:
documents.filter(
document=>
document.status==="approved"
||
document.status==="locked"
).length,

attention:
documents.filter(
document=>
document.status==="draft"
||
document.status==="review"
).length,

}

}
