export type RequirementStatus =

"trending-met"
|
"needs-evidence"
|
"trending-not-met"
|
"met"
|
"not-met"
|
"not-applicable"



export interface AssessmentObjective {

id:string

domain:string

control:string

requirement:string

objective:string

status:RequirementStatus

evidence:number

findings:number

}



export const assessmentObjectivePreview:

AssessmentObjective[]=[

{
id:"obj-001",
domain:"Access Control",
control:"AC.L2-3.1",
requirement:"Authorized Access",
objective:"Users are uniquely identified before access is granted.",
status:"trending-met",
evidence:4,
findings:0,
},

{
id:"obj-002",
domain:"Audit Accountability",
control:"AU.L2-3.3",
requirement:"Audit Events",
objective:"Audit records capture required security events.",
status:"needs-evidence",
evidence:2,
findings:1,
},

{
id:"obj-003",
domain:"Configuration Management",
control:"CM.L2-3.4",
requirement:"System Baselines",
objective:"Baseline configurations are maintained.",
status:"trending-not-met",
evidence:1,
findings:2,
},

]



export interface RequirementAnalytics {

total:number

ready:number

attention:number

}



export function calculateRequirementAnalytics(

items:AssessmentObjective[]

):RequirementAnalytics{

return {

total:items.length,

ready:
items.filter(
item=>
item.status==="met"
||
item.status==="trending-met"
).length,

attention:
items.filter(
item=>
item.status==="needs-evidence"
||
item.status==="trending-not-met"
||
item.status==="not-met"
).length,

}

}
