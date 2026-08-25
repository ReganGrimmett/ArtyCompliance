export type ComplianceWorkspaceRoute =
| "documents"
| "artifacts"
| "evidence"
| "ssp"
| "findings"
| "poam"
| "frameworks"


export interface WorkspaceRouteDefinition {

route:string

label:string

}


export const complianceWorkspaceRoutes:
WorkspaceRouteDefinition[] = [

{
route:"documents",
label:"Documents"
},

{
route:"artifacts",
label:"Artifacts"
},

{
route:"evidence",
label:"Evidence"
},

{
route:"ssp",
label:"SSP"
},

{
route:"findings",
label:"Findings"
},

{
route:"poam",
label:"POA&M"
},

{
route:"frameworks",
label:"Frameworks"
}

]
