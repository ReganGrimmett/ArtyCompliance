export interface DashboardWidget {

id:string

title:string

roles:string[]

}


export const dashboardWidgets:DashboardWidget[]=[

{
id:"assessment-progress",
title:"Assessment Progress",
roles:["Provider","Organization"]
},

{
id:"evidence-health",
title:"Evidence Health",
roles:["Provider","Organization"]
},

{
id:"finding-risk",
title:"Finding Risk",
roles:["Provider","Organization"]
},

{
id:"compliance-posture",
title:"Compliance Posture",
roles:["Organization"]
}

]
