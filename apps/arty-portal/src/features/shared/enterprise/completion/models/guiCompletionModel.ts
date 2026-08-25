export interface GUICompletionArea {

id:string

name:string

status:"complete"|"review"|"pending"

}



export const guiCompletionAreas:

GUICompletionArea[]=[

{
id:"area-001",
name:"Enterprise Shell",
status:"complete",
},

{
id:"area-002",
name:"Assessment Experience",
status:"review",
},

{
id:"area-003",
name:"Provider Experience",
status:"review",
},

{
id:"area-004",
name:"Organization Experience",
status:"review",
},

{
id:"area-005",
name:"Reporting and Analytics",
status:"complete",
},

{
id:"area-006",
name:"Notifications and Automation",
status:"complete",
},

{
id:"area-007",
name:"Security Integration",
status:"review",
},

]



export function getGUICompletionPercentage(){

const completed=

guiCompletionAreas.filter(

area=>area.status==="complete"

).length


return Math.round(

(completed/guiCompletionAreas.length)*100

)

}
