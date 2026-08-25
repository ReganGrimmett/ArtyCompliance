export interface AutomationActivity {

id:string

name:string

type:string

status:string

scope:string

}


export const automationActivityPreview:

AutomationActivity[]=[

{
id:"automation-001",
name:"Assessment Reminder Workflow",
type:"Notification",
status:"Active",
scope:"Organization",
},

{
id:"automation-002",
name:"Evidence Health Check",
type:"Automation",
status:"Running",
scope:"Provider",
},

]
