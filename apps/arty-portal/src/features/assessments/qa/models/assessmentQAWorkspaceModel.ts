export type QAReviewStatus =
"pending"
|
"in-review"
|
"returned"
|
"approved"


export interface QAReviewItem {

id:string

title:string

assignee:string

status:QAReviewStatus

}


export const assessmentQAReviewPreview:

QAReviewItem[]=[

{
id:"qa-001",
title:"Evidence completeness review",
assignee:"QA Reviewer",
status:"in-review",
},

{
id:"qa-002",
title:"Preparation package validation",
assignee:"QA Reviewer",
status:"pending",
},

]


export interface QAComment {

id:string

author:string

message:string

visibility:string

}


export const qaCommentsPreview:

QAComment[]=[

{
id:"comment-001",
author:"QA Reviewer",
message:"Additional evidence requested.",
visibility:"Assessment Team",
},

{
id:"comment-002",
author:"Provider QA",
message:"Internal validation completed.",
visibility:"Provider",
},

]


export interface ClosureReadiness {

item:string

status:string

}


export const closureReadinessPreview:

ClosureReadiness[]=[

{
item:"Requirements finalized",
status:"Ready",
},

{
item:"Evidence reviewed",
status:"Ready",
},

{
item:"Final snapshot generated",
status:"Pending",
},

]
