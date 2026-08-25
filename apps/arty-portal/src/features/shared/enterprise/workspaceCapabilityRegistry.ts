export interface WorkspaceCapability {

workspace:string

capabilities:string[]

}


export const workspaceCapabilityRegistry:WorkspaceCapability[]=[

{
workspace:"documents",
capabilities:[
"versioning",
"reviews",
"relationships"
]
},

{
workspace:"evidence",
capabilities:[
"collection",
"validation",
"health"
]
},

{
workspace:"findings",
capabilities:[
"remediation",
"ownership",
"closure"
]
},

{
workspace:"ssp",
capabilities:[
"sections",
"requirements",
"history"
]
}

]
