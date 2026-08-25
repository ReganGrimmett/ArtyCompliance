export interface AssessmentReadinessIndicator {

id:string

label:string

status:string

}


export const assessmentReadinessPreview:

AssessmentReadinessIndicator[]=[

{
id:"requirements",
label:"Requirements Complete",
status:"Ready",
},

{
id:"evidence",
label:"Evidence Coverage",
status:"Needs Review",
},

{
id:"documents",
label:"Preparation Package",
status:"In Progress",
},

]
