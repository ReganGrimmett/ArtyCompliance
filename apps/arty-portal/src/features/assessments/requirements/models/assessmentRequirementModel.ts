export type RequirementStatus =
"ready"
|
"needs-evidence"
|
"not-ready"


export interface AssessmentObjective {

id:string

name:string

status:RequirementStatus

evidenceCount:number

}


export interface AssessmentControl {

id:string

name:string

objectives:AssessmentObjective[]

}


export interface AssessmentDomain {

id:string

name:string

controls:AssessmentControl[]

}


export const assessmentRequirementPreview:

AssessmentDomain[]=[

{
id:"domain-ac",
name:"Access Control",

controls:[

{
id:"ac-1",
name:"Policy and Procedures",

objectives:[

{
id:"ac-1-a",
name:"Document access control policy",
status:"ready",
evidenceCount:3,
},

{
id:"ac-1-b",
name:"Review access permissions",
status:"needs-evidence",
evidenceCount:1,
},

],

},

],

},

]



export interface RequirementFilter {

search:string

status:RequirementStatus | "all"

}
