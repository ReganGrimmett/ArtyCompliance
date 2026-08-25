export interface WorkspaceViewDefinition {

id:string

label:string

description:string

}


export const defaultWorkspaceViews:

WorkspaceViewDefinition[]=[

{
id:"default",
label:"All Items",
description:
"All authorized workspace records",
},

{
id:"assigned",
label:"Assigned To Me",
description:
"Items requiring user action",
},

{
id:"recent",
label:"Recently Updated",
description:
"Recently modified records",
},

]
