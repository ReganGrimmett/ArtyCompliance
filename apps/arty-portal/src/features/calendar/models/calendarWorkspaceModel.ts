export type CalendarEventScope =

"provider"
|
"organization"
|
"assessment"



export interface CalendarWorkspaceEvent {

id:string

title:string

date:string

scope:CalendarEventScope

owner:string

status:string

}



export const calendarWorkspacePreview:

CalendarWorkspaceEvent[]=[

{
id:"calendar-001",
title:"CMMC Assessment Kickoff",
date:"2026-09-05",
scope:"assessment",
owner:"Assessment Team",
status:"Scheduled",
},

{
id:"calendar-002",
title:"Provider QA Review",
date:"2026-09-10",
scope:"provider",
owner:"QA Team",
status:"Scheduled",
},

{
id:"calendar-003",
title:"Evidence Review Meeting",
date:"2026-09-15",
scope:"organization",
owner:"Security Team",
status:"Scheduled",
},

]



export interface AssessmentMilestone {

id:string

name:string

date:string

status:string

}



export const assessmentMilestonePreview:

AssessmentMilestone[]=[

{
id:"milestone-001",
name:"Preparation Complete",
date:"2026-09-20",
status:"Pending",
},

{
id:"milestone-002",
name:"Assessment Execution",
date:"2026-10-01",
status:"Scheduled",
},

]



export interface CalendarPermission {

action:string

permission:string

}



export const calendarPermissionPreview:

CalendarPermission[]=[

{
action:"Create Assessment Event",
permission:"Calendar.Assessment.Create",
},

{
action:"View Provider Calendar",
permission:"Calendar.Provider.View",
},

{
action:"View Organization Calendar",
permission:"Calendar.Organization.View",
},

]
