export type SecurityReviewCategory =

"tenant-boundary"
|
"permission"
|
"workspace-isolation"
|
"navigation"
|
"data-exposure"



export interface SecurityReviewCheck {

id:string

category:SecurityReviewCategory

description:string

status:"pass"|"pending"|"fail"

}



export const guiSecurityReviewChecks:

SecurityReviewCheck[]=[

{
id:"security-001",
category:"tenant-boundary",
description:"Workspace context validation required before rendering protected views.",
status:"pending",
},

{
id:"security-002",
category:"permission",
description:"Protected actions require explicit permission checks.",
status:"pending",
},

{
id:"security-003",
category:"workspace-isolation",
description:"Workspace transitions invalidate stale UI state.",
status:"pending",
},

{
id:"security-004",
category:"navigation",
description:"Navigation items are filtered by authorized workspace scope.",
status:"pending",
},

{
id:"security-005",
category:"data-exposure",
description:"Error and empty states do not reveal unauthorized information.",
status:"pending",
},

]
