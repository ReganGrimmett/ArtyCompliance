export type TaskTriggerSource =

"assessment"

|

"evidence"

|

"finding"

|

"document"



export interface TaskAutomationRule {

id:string

trigger:TaskTriggerSource

taskTitle:string

assignedRole:string

priority:string

}



export const taskAutomationRulesPreview:

TaskAutomationRule[]=[

{
id:"rule-001",
trigger:"evidence",
taskTitle:"Review submitted evidence",
assignedRole:"Evidence Reviewer",
priority:"high",
},

{
id:"rule-002",
trigger:"finding",
taskTitle:"Update remediation milestone",
assignedRole:"Finding Owner",
priority:"medium",
},

{
id:"rule-003",
trigger:"assessment",
taskTitle:"Complete assessment preparation step",
assignedRole:"Assessment Team",
priority:"high",
},

]



export interface TaskHistoryEvent {

id:string

action:string

actor:string

timestamp:string

}



export const taskHistoryPreview:

TaskHistoryEvent[]=[

{
id:"event-001",
action:"Task created automatically",
actor:"Automation Engine",
timestamp:"2026-08-25",
},

{
id:"event-002",
action:"Task assigned",
actor:"Workflow Service",
timestamp:"2026-08-26",
},

]


export interface TaskQueueRule {

role:string

queue:string

}



export const taskQueueRulesPreview:

TaskQueueRule[]=[

{
role:"Assessment Team",
queue:"Assessment Work",
},

{
role:"Security Officer",
queue:"Evidence Reviews",
},

{
role:"Compliance Manager",
queue:"Remediation",
},

]
