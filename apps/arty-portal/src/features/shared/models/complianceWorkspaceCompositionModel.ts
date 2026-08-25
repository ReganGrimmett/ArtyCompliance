export interface WorkspaceComposition {

workspace:string

surfaces:string[]

}


export const workspaceCompositions:WorkspaceComposition[]=[

{
workspace:"documents",
surfaces:[
"library",
"overview",
"editor",
"relationships",
"governance",
"history"
]
},

{
workspace:"artifacts",
surfaces:[
"library",
"definitions",
"collections",
"packages",
"automation"
]
},

{
workspace:"evidence",
surfaces:[
"requests",
"uploads",
"validation",
"health",
"history"
]
},

{
workspace:"ssp",
surfaces:[
"dashboard",
"editor",
"traceability",
"versions"
]
},

{
workspace:"findings",
surfaces:[
"dashboard",
"risk",
"evidence",
"remediation"
]
},

{
workspace:"poam",
surfaces:[
"board",
"milestones",
"closure"
]
},

{
workspace:"frameworks",
surfaces:[
"library",
"hierarchy",
"relationships",
"versions"
]
}

]
