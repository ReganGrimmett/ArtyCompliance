export type WorkspaceOwnershipModel =
"Provider"
|
"Organization"


export type WorkspaceCapability = {

workspaceId:string

displayName:string

ownership:WorkspaceOwnershipModel

permissions:string[]

features:string[]

relationships:string[]

views:string[]

}


export const workspaceCapabilities:WorkspaceCapability[]=[

{
workspaceId:"artifacts",
displayName:"Artifacts",
ownership:"Provider",
permissions:[
"View",
"Manage",
],
features:[
"definitions",
"versions",
"evidence-links",
],
relationships:[
"requirements",
"evidence",
"documents",
],
views:[
"table",
"card",
],
},

{
workspaceId:"evidence",
displayName:"Evidence",
ownership:"Organization",
permissions:[
"View",
"Edit",
],
features:[
"collection",
"validation",
"relationships",
],
relationships:[
"requirements",
"artifacts",
"findings",
],
views:[
"table",
"card",
],
},

{
workspaceId:"findings",
displayName:"Findings",
ownership:"Organization",
permissions:[
"View",
"Edit",
],
features:[
"tracking",
"remediation",
],
relationships:[
"requirements",
"poam",
],
views:[
"table",
"card",
],
},

]
