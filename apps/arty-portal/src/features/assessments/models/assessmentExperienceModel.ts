export interface AssessmentExperienceItem {

id:string

name:string

organization:string

status:string

progress:string

score:string

}


export const assessmentExperiencePreview:

AssessmentExperienceItem[]=[

{
id:"assessment-001",
name:"CMMC Level 2 Assessment",
organization:"Active Organization",
status:"Preparation",
progress:"72%",
score:"Pending",
},

{
id:"assessment-002",
name:"Annual Compliance Review",
organization:"Active Organization",
status:"QA Review",
progress:"91%",
score:"85%",
},

]


export interface AssessmentWorkspacePermission {

section:string

permission:string

}


export const assessmentWorkspacePermissions:

AssessmentWorkspacePermission[]=[

{
section:"requirements",
permission:"Assessment.Requirements.View",
},

{
section:"evidence",
permission:"Assessment.Evidence.View",
},

{
section:"documents",
permission:"Assessment.Documents.View",
},

{
section:"ssp",
permission:"Assessment.SSP.View",
},

{
section:"qa",
permission:"Assessment.QA.View",
},

{
section:"closure",
permission:"Assessment.Closure.View",
},

]
