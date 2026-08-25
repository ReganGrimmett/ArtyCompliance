export interface DashboardWidget {

id:string

title:string

value:string

scope:string

}


export const organizationDashboardWidgets:

DashboardWidget[]=[

{
id:"assessment-progress",
title:"Assessment Progress",
value:"72%",
scope:"Organization",
},

{
id:"evidence-health",
title:"Evidence Health",
value:"86%",
scope:"Organization",
},

{
id:"findings",
title:"Open Findings",
value:"14",
scope:"Organization",
},

{
id:"tasks",
title:"Assigned Tasks",
value:"8",
scope:"Organization",
},

]


export const providerDashboardWidgets:

DashboardWidget[]=[

{
id:"managed-orgs",
title:"Managed Organizations",
value:"24",
scope:"Provider",
},

{
id:"assessment-volume",
title:"Active Assessments",
value:"18",
scope:"Provider",
},

{
id:"qa-workload",
title:"QA Workload",
value:"6",
scope:"Provider",
},

]
