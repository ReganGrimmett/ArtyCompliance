export type TaskPriority =

"low"
|
"medium"
|
"high"
|
"critical"


export type TaskStatus =

"assigned"
|
"in-progress"
|
"blocked"
|
"completed"


export type TaskSource =

"assessment"
|
"evidence"
|
"finding"
|
"document"


export interface TaskWorkspaceItem {

id:string

title:string

source:TaskSource

priority:TaskPriority

status:TaskStatus

assignedTo:string

dueDate:string

workspace:string

}


export const taskWorkspacePreview:

TaskWorkspaceItem[]=[

{
id:"task-001",
title:"Review AC-2 evidence request",
source:"evidence",
priority:"high",
status:"assigned",
assignedTo:"Security Officer",
dueDate:"2026-09-10",
workspace:"Organization",
},

{
id:"task-002",
title:"Validate remediation milestone",
source:"finding",
priority:"medium",
status:"in-progress",
assignedTo:"Compliance Manager",
dueDate:"2026-09-15",
workspace:"Organization",
},

{
id:"task-003",
title:"Complete SSP section review",
source:"document",
priority:"high",
status:"blocked",
assignedTo:"Assessment Team",
dueDate:"2026-09-20",
workspace:"Provider",
},

]


export interface TaskFilter {

status:string

priority:string

source:string

}


export const taskSummaryPreview=[

{
label:"My Open Tasks",
value:"12",
},

{
label:"Due This Week",
value:"5",
},

{
label:"Blocked",
value:"2",
},

]
