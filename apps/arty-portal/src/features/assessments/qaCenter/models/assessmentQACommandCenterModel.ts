export type QAIssueStatus =

"open"
|
"in-review"
|
"returned"
|
"resolved"



export interface QAIssue {

id:string

title:string

severity:string

requirement:string

status:QAIssueStatus

owner:string

}



export const qaIssuePreview:

QAIssue[]=[

{
id:"qa-issue-001",
title:"Evidence mapping requires clarification",
severity:"Medium",
requirement:"AC.L2-3.1.1",
status:"open",
owner:"Assessment Team",
},

{
id:"qa-issue-002",
title:"SSP section requires update",
severity:"High",
requirement:"CM.L2-3.4.1",
status:"returned",
owner:"Organization",
},

{
id:"qa-issue-003",
title:"Document version verified",
severity:"Low",
requirement:"PL.L2-3.15.1",
status:"resolved",
owner:"QA Reviewer",
},

]



export interface QAReviewQueueItem {

id:string

assessment:string

stage:string

priority:string

}



export const qaReviewQueuePreview:

QAReviewQueueItem[]=[

{
id:"queue-001",
assessment:"Acme Defense Assessment",
stage:"Preparation Review",
priority:"High",
},

{
id:"queue-002",
assessment:"Northwind Assessment",
stage:"Evidence Validation",
priority:"Medium",
},

]



export interface QAHistoryEvent {

id:string

action:string

actor:string

timestamp:string

}



export const qaHistoryPreview:

QAHistoryEvent[]=[

{
id:"history-001",
action:"QA review started",
actor:"QA Reviewer",
timestamp:"2026-09-10",
},

{
id:"history-002",
action:"Preparation returned",
actor:"QA Reviewer",
timestamp:"2026-09-11",
},

]



export interface QAReadinessSummary {

totalIssues:number

openIssues:number

resolvedIssues:number

}



export function calculateQAReadiness(

issues:QAIssue[]

):QAReadinessSummary{

return {

totalIssues:issues.length,

openIssues:
issues.filter(
issue=>
issue.status==="open"
||
issue.status==="in-review"
||
issue.status==="returned"
).length,

resolvedIssues:
issues.filter(
issue=>
issue.status==="resolved"
).length,

}

}
