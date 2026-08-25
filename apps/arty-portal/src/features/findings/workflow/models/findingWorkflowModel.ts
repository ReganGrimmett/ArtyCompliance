export type FindingTransition =

"open"
|
"remediation"
|
"verification"
|
"closed"


export interface FindingTransitionRule {

from:FindingTransition

to:FindingTransition

permission:string

}


export const findingTransitionRules:

FindingTransitionRule[]=[

{
from:"open",
to:"remediation",
permission:"Finding.Manage",
},

{
from:"remediation",
to:"verification",
permission:"Finding.Verify",
},

{
from:"verification",
to:"closed",
permission:"Finding.Close",
},

]


export interface FindingHistoryEntry {

id:string

action:string

actor:string

timestamp:string

}


export const findingHistoryPreview:

FindingHistoryEntry[]=[

{
id:"history-001",
action:"Finding created",
actor:"Assessor",
timestamp:"2026-08-25",
},

{
id:"history-002",
action:"Remediation assigned",
actor:"Security Manager",
timestamp:"2026-08-26",
},

]


export interface FindingAssignment {

findingId:string

assignedTo:string

role:string

}


export const findingAssignmentPreview:

FindingAssignment[]=[

{
findingId:"finding-001",
assignedTo:"Security Team",
role:"Remediation Owner",
},

]
