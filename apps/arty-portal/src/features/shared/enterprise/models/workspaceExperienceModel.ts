export interface WorkspaceExperience {

id:string

title:string

description:string

sections:string[]

actions:string[]

}

export const workspaceExperiences:WorkspaceExperience[]=[

{
id:"documents",
title:"Documents",
description:"Governed compliance documentation workspace",
sections:[
"Library",
"Relationships",
"History"
],
actions:[
"Create",
"Review",
"Approve"
]
},

{
id:"artifacts",
title:"Artifacts",
description:"Compliance artifact management workspace",
sections:[
"Library",
"Evidence",
"Relationships"
],
actions:[
"Collect",
"Validate"
]
},

{
id:"evidence",
title:"Evidence",
description:"Evidence collection and health workspace",
sections:[
"Requests",
"Packages",
"History"
],
actions:[
"Request",
"Upload",
"Review"
]
},

{
id:"findings",
title:"Findings",
description:"Risk and remediation workspace",
sections:[
"Findings",
"POA&M",
"History"
],
actions:[
"Assign",
"Remediate"
]
}

]
