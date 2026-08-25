export interface SSPSection {

id:string

title:string

status:string

}


export const sspSections:

SSPSection[]=[

{
id:"system-description",
title:"System Description",
status:"Complete",
},

{
id:"security-controls",
title:"Security Controls",
status:"In Progress",
},

{
id:"implementation",
title:"Control Implementation",
status:"Draft",
},

{
id:"history",
title:"Change History",
status:"Available",
},

]
