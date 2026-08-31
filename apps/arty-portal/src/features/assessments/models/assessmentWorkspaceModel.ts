import type { AssessmentWorkspaceSection } from "../components/workspace/AssessmentWorkspaceSection"



export interface AssessmentWorkspaceItem {

id:string

name:string

organization:string

framework:string

status:string

progress:string

dueDate:string

}


export const assessmentWorkspacePreview:

AssessmentWorkspaceItem[]=[

{
id:"assessment-001",
name:"CMMC Level 2 Assessment",
organization:"Acme Defense",
framework:"CMMC",
status:"Preparation",
progress:"42%",
dueDate:"2026-12-01",
},

{
id:"assessment-002",
name:"Security Assessment",
organization:"Beta Aerospace",
framework:"NIST 800-171",
status:"QA Review",
progress:"86%",
dueDate:"2026-11-15",
},

]
export interface AssessmentWorkspaceSectionMetadata {

id:AssessmentWorkspaceSection

label:string

description:string

operational:boolean

}


export const assessmentWorkspaceSectionMetadata:

AssessmentWorkspaceSectionMetadata[] = [

{
id:"overview",
label:"Overview",
description:"Assessment summary and workspace status",
operational:true,
},

{
id:"requirements",
label:"Requirements",
description:"Controls and objectives",
operational:true,
},

{
id:"evidence",
label:"Artifacts / Evidence",
description:"Canonical Artifact relationships, Evidence Requests, collection readiness, and package state",
operational:true,
},

{
id:"documents",
label:"Documents",
description:"Governed documents",
operational:true,
},

{
id:"ssp",
label:"SSP",
description:"System Security Plan",
operational:true,
},

{
id:"findings",
label:"Findings",
description:"Findings and remediation",
operational:true,
},

{
id:"tasks",
label:"Tasks",
description:"Quality review workflow",
operational:true,
},

{
id:"closure",
label:"Closure",
description:"Assessment closure",
operational:true,
},

]
