export type NotificationScope =

"provider"
|
"organization"
|
"assessment"



export type NotificationSeverity =

"info"
|
"warning"
|
"critical"



export interface NotificationWorkspaceItem {

id:string

title:string

message:string

scope:NotificationScope

severity:NotificationSeverity

status:string

}



export const notificationWorkspacePreview:

NotificationWorkspaceItem[]=[

{
id:"notification-001",
title:"Evidence Review Required",
message:"New evidence submission requires review.",
scope:"organization",
severity:"warning",
status:"Unread",
},

{
id:"notification-002",
title:"Assessment Milestone Approaching",
message:"Preparation milestone deadline is approaching.",
scope:"assessment",
severity:"info",
status:"Unread",
},

{
id:"notification-003",
title:"QA Review Completed",
message:"Provider QA review has completed.",
scope:"provider",
severity:"info",
status:"Read",
},

]



export interface NotificationPreference {

event:string

channel:string

enabled:boolean

}



export const notificationPreferencePreview:

NotificationPreference[]=[

{
event:"Assessment Reminders",
channel:"Email",
enabled:true,
},

{
event:"Task Escalations",
channel:"Portal",
enabled:true,
},

{
event:"Evidence Updates",
channel:"Email",
enabled:false,
},

]



export interface AutomationEvent {

id:string

name:string

source:string

}



export const automationEventPreview:

AutomationEvent[]=[

{
id:"event-001",
name:"Evidence Submitted",
source:"Evidence Workflow",
},

{
id:"event-002",
name:"Finding Status Changed",
source:"Finding Workflow",
},

]
