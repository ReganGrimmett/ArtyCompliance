export interface AssessmentDetailCard {

id:string

label:string

value:string

}


export const assessmentDetailCards:

AssessmentDetailCard[]=[

{
id:"progress",
label:"Progress",
value:"72%",
},

{
id:"score",
label:"Preliminary Score",
value:"Pending",
},

{
id:"date",
label:"Assessment Date",
value:"30 days",
},

{
id:"resources",
label:"Assigned Resources",
value:"5",
},

]


export interface AssessmentTimelineItem {

id:string

label:string

status:string

}


export const assessmentTimelinePreview:

AssessmentTimelineItem[]=[

{
id:"preparation",
label:"Preparation",
status:"Active",
},

{
id:"qa",
label:"QA Review",
status:"Pending",
},

{
id:"execution",
label:"Assessment Execution",
status:"Locked",
},

{
id:"closure",
label:"Closure",
status:"Locked",
},

]
